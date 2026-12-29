using System.Text;

namespace Alyona.Lib.Cli
{
    /// <summary>
    /// Class <see cref="CommandContext"/>.
    /// </summary>
    public class CommandContext
    {
        private readonly List<string> m_RawArguments;
        private readonly List<string> m_FixedArguments;

        private int m_CommandArgumentId;

        /// <summary>
        /// Interface of the <see cref="CommandContext"/> class.
        /// </summary>
        /// <param name="arguments">Arguments.</param>
        /// <param name="commandArgumentId">Command argument id.</param>
        public CommandContext(string arguments, int commandArgumentId)
        {
            m_RawArguments = arguments.Split(" ").ToList();
            m_FixedArguments = fixArguments() ?? m_RawArguments;
            m_CommandArgumentId = commandArgumentId;
        }

        /// <summary>
        /// Interface of the <see cref="CommandContext"/> class.
        /// </summary>
        /// <param name="arguments">Arguments.</param>
        /// <param name="commandArgumentId">Command argument id.</param>
        public CommandContext(string[] arguments, int commandArgumentId)
        {
            m_RawArguments = arguments.ToList();
            m_FixedArguments = fixArguments() ?? m_RawArguments;
            m_CommandArgumentId = commandArgumentId;
        }

        /// <summary>
        /// Interface of the <see cref="CommandContext"/> class.
        /// </summary>
        /// <param name="arguments">Arguments.</param>
        /// <param name="commandArgumentId">Command argument id.</param>
        public CommandContext(List<string> arguments, int commandArgumentId)
        {
            m_RawArguments = arguments;
            m_FixedArguments = fixArguments() ?? m_RawArguments;
            m_CommandArgumentId = commandArgumentId;
        }

        /// <summary>
        /// Returns the passed arguments.
        /// </summary>
        /// <returns>The argument list <see cref="IReadOnlyList{T}"/> is read-only.</returns>
        public IReadOnlyList<string> GetRawArguments() => m_RawArguments;

        /// <summary>
        /// Returns the fixed arguments.
        /// </summary>
        /// <returns>The argument list <see cref="IReadOnlyList{T}"/> is read-only.</returns>
        public IReadOnlyList<string> GetFixedArguments() => m_FixedArguments;

        /// <summary>
        /// Returns the given command index in the list.
        /// </summary>
        /// <remarks>A fixed array of data is used to process indices. Use the <see cref="GetFixedArguments"/> method to obtain this array.</remarks>
        /// <returns>Index.</returns>
        public int GetCommandArgumentId() => m_CommandArgumentId;

        /// <summary>
        /// Sets the index of the argument containing the command.
        /// </summary>
        /// <remarks>A fixed array of data is used to process indices. Use the <see cref="GetFixedArguments"/> method to obtain this array.</remarks>
        /// <param name="index">Index.</param>
        public void SetCommandArgmentId(int index) => m_CommandArgumentId = index;

        /// <summary>
        /// Checks if the passed list contains arguments.
        /// </summary>
        /// <returns><see langword="true"/> - if the list contains an argument, otherwise <see langword="false"/>.</returns>
        public bool HasArguments() => m_RawArguments.Count > 0;

        /// <summary>
        /// Gets the command name from the argument. The index is passed in the constructor or set using the <see cref="SetCommandArgmentId(int)"/> method.
        /// </summary>
        /// <remarks>A fixed array of data is used to process indices. Use the <see cref="GetFixedArguments"/> method to obtain this array.</remarks>
        /// <returns>Any string value. <see langword="null"/> - if an error occurred during retrieval.</returns>
        public string? GetCommandName() 
        {
            if (isOutOfRange(m_CommandArgumentId, m_FixedArguments.Count))
                return null;
            return m_FixedArguments[m_CommandArgumentId];
        }

        /// <summary>
        /// Gets the value of the argument by its index.
        /// </summary>
        /// <remarks>A fixed array of data is used to process indices. Use the <see cref="GetFixedArguments"/> method to obtain this array.</remarks>
        /// <param name="index">Index.</param>
        /// <returns>Any string value. null - if an error occurred during retrieval.</returns>
        public string? GetArgumentByIndex(int index)
        {
            if (isOutOfRange(index, m_FixedArguments.Count))
                return null;
            return m_FixedArguments[index];
        }

        /// <summary>
        /// Returns the argument flags.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Single flags are defined by the strings `--`, `-`, and `/`. For example: `--flag`, `-f`, `/flag`, &lt;...&gt;. 
        /// </para>
        /// If a flag is followed by another argument, it is considered a flag that contains a value.
        /// <para>
        /// Returns only the flag names. For example: `--flag` -&gt; `flag`, `-f` -&gt; `f`, &lt;...&gt;.
        /// </para>
        /// </remarks>
        /// <returns>A <see cref="List{T}"/> containing flags.</returns>
        public List<string> GetFlags()
        {
            var flags = new List<string>();

            for (int i = 0; i < m_FixedArguments.Count; i++)
            {
                string token = m_FixedArguments[i];
                if (token == "--")
                    break;

                if (!tryParseFlagToken(token, out string name, out bool hasInlineValue, out _))
                    continue;

                if (hasInlineValue)
                    continue;

                if (i + 1 < m_FixedArguments.Count 
                    && m_RawArguments[i + 1] != "--" 
                    && !tryParseFlagToken(m_FixedArguments[i + 1], out _, out _, out _))
                {
                    i++;
                    continue;
                }

                flags.Add(name);
            }

            return flags;
        }

        /// <summary>
        /// Returns the flags of arguments that contain values.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Flags like these are defined like single flags, but must be followed by one of the operators: ``, `=`, `:`. 
        /// For example: `--flag value`, `-f value`, `/flag value`, `--flag=value`, `--flag:value`, `/flag:value`, &lt;...&gt;.
        /// </para>
        /// Flag arguments also support quoted values.If you need to specify quotes in the context of a value, 
        /// rather than a markup character defining a quoted value as a single argument, use `\"` for this, 
        /// but avoid endings with `\"`, which require the system delimiter character rather than the quote character.
        /// <para>
        /// Returns a <see cref="Dictionary{TKey, TValue}"/> containing flags (names only, as in single flags) and their corresponding values.
        /// </para>
        /// </remarks>
        /// <returns>A <see cref="Dictionary{TKey, TValue}"/> containing flags and options.</returns>
        public Dictionary<string, string> GetOptions(bool caseInsensitiveKeys = true)
        {
            var options = new Dictionary<string, string>(
                caseInsensitiveKeys ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

            for (int i = 0; i < m_FixedArguments.Count; i++)
            {
                string token = m_FixedArguments[i];
                if (token == "--")
                    break;

                if (!tryParseFlagToken(token, out string name, out bool hasInlineValue, out string inlineValue))
                    continue;

                if (hasInlineValue)
                {
                    options[name] = inlineValue;
                    continue;
                }

                if (i + 1 < m_FixedArguments.Count 
                    && m_FixedArguments[i + 1] != "--"
                    && !tryParseFlagToken(m_FixedArguments[i + 1], out _, out _, out _))
                    options[name] = m_FixedArguments[++i];
            }

            return options;
        }

        /// <summary>
        /// Returns arguments that are not single flags or flags containing a value.
        /// </summary>
        /// <returns><see cref="List{T}"/></returns>
        public List<string> GetPositionalArguments()
        {
            var positional = new List<string>();
            bool endOfOptions = false;

            for (int i = 0; i < m_FixedArguments.Count; i++)
            {
                if (i == m_CommandArgumentId)
                    continue;

                string token = m_FixedArguments[i];

                if (endOfOptions)
                {
                    positional.Add(token);
                    continue;
                }

                if (token == "--")
                {
                    endOfOptions = true;
                    continue;
                }

                if (tryParseFlagToken(token, out _, out bool hasInlineValue, out _))
                {
                    if (!hasInlineValue 
                        && i + 1 < m_FixedArguments.Count 
                        && i + 1 != m_CommandArgumentId 
                        && m_FixedArguments[i + 1] != "--" 
                        && !tryParseFlagToken(m_FixedArguments[i + 1], out _, out _, out _))
                        i++;

                    continue;
                }

                positional.Add(token);
            }

            return positional;
        }

        private List<string>? fixArguments()
        {
            List<string> fixedArgs = new List<string>();
            if (m_RawArguments.Count == 0)
            {
                return null;
            }

            var current = new StringBuilder();
            bool inQuotes = false;
            bool hasToken = false;

            int rollbackArgIndex = -1;
            int rollbackFixedCount = 0;

            for (int argIndex = 0; argIndex < m_RawArguments.Count; argIndex++)
            {
                string item = m_RawArguments[argIndex] ?? string.Empty;

                if (!inQuotes && item.IndexOf('"') < 0)
                {
                    fixedArgs.Add(item);
                    continue;
                }

                if (inQuotes && hasToken)
                    current.Append(' ');

                for (int i = 0; i < item.Length; i++)
                {
                    char c = item[i];

                    if (c == '\\' && i + 1 < item.Length && item[i + 1] == '"')
                    {
                        current.Append('"');
                        hasToken = true;
                        i++;
                        continue;
                    }

                    if (c == '"')
                    {
                        inQuotes = !inQuotes;
                        hasToken = true;

                        if (inQuotes)
                        {
                            rollbackArgIndex = argIndex;
                            rollbackFixedCount = fixedArgs.Count;
                        }
                        else
                        {
                            rollbackArgIndex = -1;
                        }
                        continue;
                    }

                    if (!inQuotes && char.IsWhiteSpace(c))
                    {
                        if (hasToken)
                        {
                            fixedArgs.Add(current.ToString());
                            current.Clear();
                            hasToken = false;
                        }
                        continue;
                    }

                    current.Append(c);
                    hasToken = true;
                }

                if (!inQuotes && hasToken)
                {
                    fixedArgs.Add(current.ToString());
                    current.Clear();
                    hasToken = false;
                }

                if (argIndex == m_RawArguments.Count - 1 && inQuotes && rollbackArgIndex >= 0)
                {
                    while (fixedArgs.Count > rollbackFixedCount)
                        fixedArgs.RemoveAt(fixedArgs.Count - 1);

                    fixedArgs.Add(m_RawArguments[rollbackArgIndex] ?? string.Empty);
                    argIndex = rollbackArgIndex;
                    inQuotes = false;
                    hasToken = false;
                    current.Clear();
                    rollbackArgIndex = -1;
                }
            }

            return fixedArgs;
        }

        private bool isOutOfRange(int index, int listCount) => index < 0 || index >= listCount;

        private static bool tryParseFlagToken(string token, out string name, out bool hasInlineValue, out string inlineValue)
        {
            name = string.Empty;
            hasInlineValue = false;
            inlineValue = string.Empty;

            if (string.IsNullOrEmpty(token))
                return false;

            string body;

            if (token.StartsWith("--"))
            {
                if (token.Length == 2)
                    return false;

                body = token[2..];
            }
            else if (token.StartsWith('-'))
            {
                if (token.Length == 1 || char.IsDigit(token[1]))
                    return false;

                body = token[1..];
            }
            else if (token.StartsWith('/'))
            {
                if (token.Length == 1)
                    return false;

                body = token[1..];

                int sepIdx = body.IndexOfAny(new[] { '=', ':' });
                string keyPart = sepIdx >= 0 ? body[..sepIdx] : body;
                if (keyPart.Contains('/'))
                    return false;
            }
            else
                return false;

            int separatorIndex = body.IndexOfAny(new[] { '=', ':' });
            if (separatorIndex >= 0)
            {
                name = body[..separatorIndex];
                if (string.IsNullOrWhiteSpace(name))
                    return false;

                hasInlineValue = true;
                inlineValue = body[(separatorIndex + 1)..];
                return true;
            }

            if (string.IsNullOrWhiteSpace(body))
                return false;

            name = body;
            return true;
        }
    }
}
