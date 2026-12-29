namespace Alyona.Server
{
    internal static class Emergency
    {
        public static void Shutdown(int code = 1)
        {
            Environment.Exit(code);
        }
    }
}
