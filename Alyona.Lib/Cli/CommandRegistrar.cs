namespace Alyona.Lib.Cli
{
    /// <summary>
    /// Command registration class.
    /// </summary>
    public class CommandRegistrar
    {
        private List<CommandDefinition> m_RegisteredCommands;
        private string? m_DefaultCommandName;
        private bool m_Finalized;

        private readonly bool m_IsCaseInsensitiveName;

        /// <summary>
        /// Command Registration Constructor.
        /// <param name="isCaseInsensitiveName">Is the command name case-insensitive?</param>
        /// </summary>
        public CommandRegistrar(bool isCaseInsensitiveName = false) 
        { 
            m_RegisteredCommands = new List<CommandDefinition>();
            m_DefaultCommandName = null;
            m_Finalized = false;

            m_IsCaseInsensitiveName = isCaseInsensitiveName;
        }

        /// <summary>
        /// Registers a command.
        /// </summary>
        /// <param name="commandDefinition">Command definition.</param>
        /// <returns>The result of the operation from the list of return values ​​of <see cref="RegistrarEResult"/>.</returns>
        public RegistrarEResult RegisterCommand(CommandDefinition commandDefinition)
        {
            if (m_Finalized)
                return RegistrarEResult.ReadOnlyMode;

            if (IsCommandRegistered(commandDefinition.Name))
                return RegistrarEResult.CommandAlreadyExists;

            m_RegisteredCommands.Add(commandDefinition);
            return RegistrarEResult.Success;
        }

        /// <summary>
        /// Unregisters the command.
        /// </summary>
        /// <param name="name">Command name.</param>
        /// <returns>The result of the operation from the list of return values ​​of <see cref="RegistrarEResult"/>.</returns>
        public RegistrarEResult UnregisterCommand(string name)
        {
            if (m_Finalized)
                return RegistrarEResult.ReadOnlyMode;

            if (m_RegisteredCommands.Count == 0 || !IsCommandRegistered(name))
                return RegistrarEResult.CommandNotRegistered;

            int index = m_RegisteredCommands.FindIndex(c => c.Name == name);
            if (name == m_DefaultCommandName)
                return RegistrarEResult.DefaultCommandProtected;

            m_RegisteredCommands.RemoveAt(index);
            return RegistrarEResult.Success;
        }

        /// <summary>
        /// Sets the default command.
        /// </summary>
        /// <param name="name">Command name.</param>
        /// <returns>The result of the operation from the list of return values ​​of <see cref="RegistrarEResult"/>.</returns>
        public RegistrarEResult SetDefaultCommand(string name)
        {
            if (m_Finalized)
                return RegistrarEResult.ReadOnlyMode;

            if (m_RegisteredCommands.Count == 0 || !IsCommandRegistered(name))
                return RegistrarEResult.CommandNotRegistered;

            m_DefaultCommandName = name;

            return RegistrarEResult.Success;
        }

        /// <summary>
        /// Removes the default command.
        /// </summary>
        /// <returns>The result of the operation from the list of return values ​​of <see cref="RegistrarEResult"/>.</returns>
        public RegistrarEResult UnsetDefaultCommand()
        {
            if (m_Finalized)
                return RegistrarEResult.ReadOnlyMode;

            m_DefaultCommandName = null;
            return RegistrarEResult.Success;
        }

        /// <summary>
        /// Finalizes the class.
        /// </summary>
        /// <returns>The result of the operation from the list of return values ​​of <see cref="RegistrarEResult"/>.</returns>
        public RegistrarEResult Finalize()
        {
            if (m_Finalized)
                return RegistrarEResult.AlreadyFinalized;

            m_Finalized = true;
            return RegistrarEResult.Success;
        }

        /// <summary>
        /// Returns a <see cref="List{T}"/> containing <see cref="CommandDefinition"/>.
        /// </summary>
        /// <returns><see cref="List{T}"/> containing <see cref="CommandDefinition"/></returns>
        public List<CommandDefinition> GetCommands() => m_RegisteredCommands;

        /// <summary>
        /// Gets a command by its name.
        /// </summary>
        /// <param name="name">Command name.</param>
        /// <returns><see cref="CommandDefinition"/>. If the command does not exist, then <see langword="null"/>.</returns>
        public CommandDefinition? GetCommand(string name) 
            => m_IsCaseInsensitiveName ? m_RegisteredCommands.Find(c => c.Name.ToLower() == name.ToLower()) : m_RegisteredCommands.Find(c => c.Name == name);

        /// <summary>
        /// Checks whether the specified command is registered.
        /// </summary>
        /// <param name="name">Command name.</param>
        /// <returns><see langword="true"/> - if the command is registered, otherwise <see langword="false"/>.</returns>
        public bool IsCommandRegistered(string name) => GetCommand(name) != null;

        /// <summary>
        /// Gets the default command.
        /// </summary>
        /// <returns>Default command name. Otherwise, if no default command is set, then <see langword="null"/>.</returns>
        public string? GetDefaultCommandName() => m_DefaultCommandName;

        /// <summary>
        /// Checks if the class is finalized.
        /// </summary>
        /// <returns><see langword="true"/> - if the class is finalized, otherwise <see langword="false"/>.</returns>
        public bool IsFinalized() => m_Finalized;
    }
}
