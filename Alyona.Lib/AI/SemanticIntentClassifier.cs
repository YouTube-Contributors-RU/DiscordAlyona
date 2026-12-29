using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using Microsoft.ML.Tokenizers;
using System.Collections.Concurrent;
using System.Numerics.Tensors;

namespace Alyona.Lib.AI
{
    public sealed record IntentDefinition(
        string Intent,
        string Answer,
        IReadOnlyList<string> Examples,
        float Weight = 1.0f,
        bool IsFallbackPriority = false
    );

    public sealed record IntentMatchResult(
        bool IsConfident,
        bool IsAmbiguous,
        string? Intent,
        string? Answer,
        float Score,
        string? SecondBestIntent = null,
        float SecondBestScore = 0f
    );

    public sealed class SemanticIntentClassifier : IDisposable
    {
        private readonly BertTokenizer _tokenizer;
        private readonly InferenceSession _session;
        private readonly List<IndexedExample> _index = [];
        private readonly ConcurrentDictionary<string, IntentMatchResult> _cache = new(StringComparer.OrdinalIgnoreCase);

        private readonly float _confidenceThreshold;
        private readonly float _ambiguityMargin;
        private readonly bool _normalizeToLowerCase;
        private readonly int _maxCacheSize;

        private sealed record IndexedExample(
            string Intent,
            string Answer,
            float Weight,
            bool IsFallbackPriority,
            float[] Vector);

        public SemanticIntentClassifier( string modelPath, string vocabPath, float confidenceThreshold = 0.62f, float ambiguityMargin = 0.05f, bool normalizeToLowerCase = true, int maxCacheSize = 2048)
        {
            _confidenceThreshold = confidenceThreshold;
            _ambiguityMargin = ambiguityMargin;
            _normalizeToLowerCase = normalizeToLowerCase;
            _maxCacheSize = maxCacheSize;

            _tokenizer = BertTokenizer.Create(vocabPath, new BertOptions { LowerCaseBeforeTokenization = false });

            var sessionOptions = new SessionOptions { GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL };
            _session = new InferenceSession(modelPath, sessionOptions);
        }

        public void BuildIndex(IEnumerable<IntentDefinition> definitions)
        {
            _index.Clear();
            _cache.Clear();

            foreach (var def in definitions)
            {
                foreach (var example in def.Examples)
                {
                    if (string.IsNullOrWhiteSpace(example)) continue;

                    string normalized = NormalizeText(example);
                    float[] vector = ComputeEmbedding(normalized);

                    _index.Add(new IndexedExample(def.Intent, def.Answer, def.Weight, def.IsFallbackPriority, vector));
                }
            }
        }

        public IntentMatchResult Classify(string userMessage)
        {
            if (string.IsNullOrWhiteSpace(userMessage) || _index.Count == 0)
                return new IntentMatchResult(false, false, null, null, 0f);

            string normalized = NormalizeText(userMessage);

            if (_cache.TryGetValue(normalized, out var cachedResult))
                return cachedResult;

            var segments = ExtractCandidateSegments(normalized);
            var bestByIntent = new Dictionary<string, (string Answer, float Score, bool IsFallback)>();

            foreach (var segment in segments)
            {
                float[] queryVector = ComputeEmbedding(segment);

                foreach (var item in _index)
                {
                    float rawSimilarity = TensorPrimitives.Dot(queryVector, item.Vector);
                    float weightedScore = rawSimilarity * item.Weight;

                    if (!bestByIntent.TryGetValue(item.Intent, out var current) || weightedScore > current.Score)
                    {
                        bestByIntent[item.Intent] = (item.Answer, weightedScore, item.IsFallbackPriority);
                    }
                }
            }

            var result = EvaluateCandidates(bestByIntent);

            if (_cache.Count < _maxCacheSize)
                _cache.TryAdd(normalized, result);

            return result;
        }

        private IntentMatchResult EvaluateCandidates(Dictionary<string, (string Answer, float Score, bool IsFallback)> bestByIntent)
        {
            var primaryCandidates = bestByIntent
                .Where(kvp => !kvp.Value.IsFallback && kvp.Value.Score >= _confidenceThreshold)
                .Select(kvp => new { Intent = kvp.Key, kvp.Value.Answer, kvp.Value.Score })
                .OrderByDescending(x => x.Score)
                .ToList();

            if (primaryCandidates.Count > 0)
            {
                var top1 = primaryCandidates[0];
                var top2 = primaryCandidates.Count > 1 ? primaryCandidates[1] : null;
                bool isAmbiguous = top2 is not null && (top1.Score - top2.Score) < _ambiguityMargin;

                return new IntentMatchResult(IsConfident: true, IsAmbiguous: isAmbiguous, Intent: top1.Intent, Answer: top1.Answer, Score: top1.Score, SecondBestIntent: top2?.Intent, SecondBestScore: top2?.Score ?? 0f);
            }

            var fallbackBest = bestByIntent
                .Where(kvp => kvp.Value.IsFallback)
                .Select(kvp => new { Intent = kvp.Key, kvp.Value.Answer, kvp.Value.Score })
                .OrderByDescending(x => x.Score)
                .FirstOrDefault();

            if (fallbackBest is not null && fallbackBest.Score >= _confidenceThreshold)
            {
                return new IntentMatchResult(IsConfident: true, IsAmbiguous: false, Intent: fallbackBest.Intent, Answer: fallbackBest.Answer, Score: fallbackBest.Score);
            }

            var overallBest = bestByIntent
                .Select(kvp => new { Intent = kvp.Key, kvp.Value.Answer, kvp.Value.Score })
                .OrderByDescending(x => x.Score)
                .First();

            return new IntentMatchResult(IsConfident: false, IsAmbiguous: false, Intent: overallBest.Intent, Answer: overallBest.Answer, Score: overallBest.Score);
        }

        private static List<string> ExtractCandidateSegments(string text)
        {
            var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { text };

            var punctuationParts = text.Split(['.', '!', '?', ',', ';', ':', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries);

            foreach (var part in punctuationParts)
            {
                var trimmedPart = part.Trim();
                if (trimmedPart.Length >= 2)
                    candidates.Add(trimmedPart);
            }

            var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length >= 4)
            {
                int maxSkip = Math.Min(3, words.Length - 2);
                for (int skip = 1; skip <= maxSkip; skip++)
                    candidates.Add(string.Join(' ', words.Skip(skip)));
            }

            return [.. candidates];
        }

        private string NormalizeText(string text)
        {
            string trimmed = text.Trim();
            return _normalizeToLowerCase ? trimmed.ToLowerInvariant() : trimmed;
        }

        private float[] ComputeEmbedding(string text)
        {
            var ids = _tokenizer.EncodeToIds(text);
            int seqLen = Math.Min(ids.Count, 512);

            var inputIds = new DenseTensor<long>([1, seqLen]);
            var attentionMask = new DenseTensor<long>([1, seqLen]);
            var tokenTypeIds = new DenseTensor<long>([1, seqLen]);

            for (int i = 0; i < seqLen; i++)
            {
                inputIds[0, i] = ids[i];
                attentionMask[0, i] = 1;
                tokenTypeIds[0, i] = 0;
            }

            var inputs = new List<NamedOnnxValue>
            {
                NamedOnnxValue.CreateFromTensor("input_ids", inputIds),
                NamedOnnxValue.CreateFromTensor("attention_mask", attentionMask),
                NamedOnnxValue.CreateFromTensor("token_type_ids", tokenTypeIds)
            };

            using var results = _session.Run(inputs);
            var outputTensor = results[0].AsTensor<float>();
            int hiddenSize = outputTensor.Dimensions[2];

            var pooled = new float[hiddenSize];
            for (int t = 0; t < seqLen; t++)
            {
                for (int h = 0; h < hiddenSize; h++)
                    pooled[h] += outputTensor[0, t, h];
            }

            TensorPrimitives.Divide(pooled, seqLen, pooled);

            float norm = TensorPrimitives.Norm(pooled);
            if (norm > 0)
                TensorPrimitives.Divide(pooled, norm, pooled);

            return pooled;
        }

        public void Dispose() => _session.Dispose();
    }
}
