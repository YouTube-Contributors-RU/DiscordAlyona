using Alyona.Lib.Cli;

namespace Alyona.Server
{
    internal class Program
    {
        internal static void Main(string[] args)
        {
            AppContext.Initialize();

            if (args.Length > 0)
                CliMode(args: args);
            NormalMode();
        }

        internal static void NormalMode()
        {
            AppContext.Logger.Debug(AppContext.Localization.GetPhrase("Normal mode.") ?? "Undefined", "Entrypoint", "0");
        }

        internal static void CliMode(string[] args)
        {
            CommandContext commandContext = new CommandContext(args, 0);
            AppContext.Logger.Debug($"RAW arguments: {string.Join(", ", commandContext.GetRawArguments())}", "Tester", "1");
            AppContext.Logger.Debug($"FIXED arguments: {string.Join(", ", commandContext.GetFixedArguments())}", "Tester", "1");
            AppContext.Logger.Debug("", "Tester", "1");
            AppContext.Logger.Debug($"Command: {commandContext.GetCommandName()} ({commandContext.GetCommandArgumentId})", "Tester", "1");
            AppContext.Logger.Debug($"Flags: {string.Join(", ", commandContext.GetFlags())}", "Tester", "1");
            AppContext.Logger.Debug($"Options: {commandContext.GetOptions().Count}", "Tester", "1");
            foreach (var a in commandContext.GetOptions())
                AppContext.Logger.Debug($"{a.Key} - {a.Value}", "Tester", "1");
            AppContext.Logger.Debug($"Pos. arg.: {string.Join(", ", commandContext.GetPositionalArguments())}", "Tester", "1");
        }
    }
}
