namespace Alyona.Lib.Cli
{
    /// <summary>
    /// Class <see cref="CommandCoordinator"/>.
    /// </summary>
    public class CommandCoordinator
    {
        private readonly CommandRegistrar m_CommandRegistrar;
        private readonly CommandContext m_CommandContext;

        /// <summary>
        /// Interface of the <see cref="CommandCoordinator"/> class.
        /// </summary>
        /// <param name="commandRegistrar">Command registrar.</param>
        /// <param name="commandContext">Command context.</param>
        public CommandCoordinator(CommandRegistrar commandRegistrar, CommandContext commandContext) 
        { 
            m_CommandRegistrar = commandRegistrar;
            m_CommandContext = commandContext;
        }

        /// <summary>
        /// Returns the passed <see cref="CommandRegistrar"/> class.
        /// </summary>
        /// <returns>Class <see cref="CommandRegistrar"/>.</returns>
        public CommandRegistrar GetCommandRegistrar() => m_CommandRegistrar;

        /// <summary>
        /// Returns the passed <see cref="CommandContext"/> class.
        /// </summary>
        /// <returns>Class <see cref="CommandContext"/>.</returns>
        public CommandContext GetCommandContext() => m_CommandContext;

        /// <summary>
        /// A function that executes the specified command from the specified <see cref="CommandRegistrar"/> class and passes the <see cref="CommandContext"/> class to the command.
        /// </summary>
        /// <returns>The result of the operation from the list of return values ​​of <see cref="CoordinatorEResult"/>.</returns>
        public CoordinatorEResult Run()
        {
            if (!m_CommandRegistrar.IsFinalized())
                return CoordinatorEResult.NotFinalized;

            if (m_CommandRegistrar.GetCommands().Count == 0)
                return CoordinatorEResult.CommandNotRegistered;

            if (!m_CommandContext.HasArguments())
                return CoordinatorEResult.NoArguments;

            string? commandName = m_CommandContext.GetCommandName();
            if (commandName is null)
                return CoordinatorEResult.CommandNotRegistered;

            CommandDefinition? command = m_CommandRegistrar.GetCommand(commandName);
            if (command is null)
                return CoordinatorEResult.CommandNotRegistered;

            return command.Function.Invoke(m_CommandContext) ? CoordinatorEResult.Success : CoordinatorEResult.Failed;
        }
    }
}
