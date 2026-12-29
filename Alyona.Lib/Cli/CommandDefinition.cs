namespace Alyona.Lib.Cli
{
    /// <summary>
    /// Model for registering an argument command.
    /// </summary>
    public class CommandDefinition
    {
        /// <summary>
        /// The name of the command. It is the first argument.
        /// </summary>
        public required string Name { get; set; }

        /// <summary>
        /// Description of the command.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// The method that will be called when the registered command is invoked. 
        /// It must accept a <see cref="CommandContext"/> argument as input and a <see langword="bool"/> as output.
        /// </summary>
        public required Func<CommandContext, bool> Function { get; set; }
    }
}
