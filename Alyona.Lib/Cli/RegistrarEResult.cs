namespace Alyona.Lib.Cli
{
    /// <summary>
    /// Return values ​​of the `CommandRegistrar` class.
    /// </summary>
    public enum RegistrarEResult
    {
        /// <summary>
        /// Successful execution of the function.
        /// </summary>
        Success = 0,
        /// <summary>
        /// The function did not complete successfully.
        /// </summary>
        Failed = 1,

        /// <summary>
        /// The specified command name already exists.
        /// </summary>
        CommandAlreadyExists = 2,
        /// <summary>
        /// The specified command name does not exist.
        /// </summary>
        CommandNotRegistered = 3,
        /// <summary>
        /// The default command is protected. Please modify the default command or delete it.
        /// </summary>
        DefaultCommandProtected = 4,
        /// <summary>
        /// The <see cref="CommandRegistrar"/> class is in read-only mode and may have been finalized.
        /// </summary>
        ReadOnlyMode = 5,
        /// <summary>
        /// The <see cref="CommandRegistrar"/> class is already finalized.
        /// </summary>
        AlreadyFinalized = 6,
        /// <summary>
        /// The <see cref="CommandRegistrar"/> class is not finalized.
        /// </summary>
        NotFinalized = 7,
    }
}
