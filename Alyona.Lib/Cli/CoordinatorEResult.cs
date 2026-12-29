namespace Alyona.Lib.Cli
{
    /// <summary>
    /// Return values ​​of the `CommandCoordinator` class.
    /// </summary>
    public enum CoordinatorEResult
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
        /// The specified command name does not exist.
        /// </summary>
        CommandNotRegistered = 2,
        /// <summary>
        /// The <see cref="CommandRegistrar"/> class is not finalized.
        /// </summary>
        NotFinalized = 3,
        /// <summary>
        /// The <see cref="CommandContext"/> class does not contain any arguments.
        /// </summary>
        NoArguments = 4
    }
}
