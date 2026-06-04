namespace Migrix.Shared.Exceptions;

public sealed class ConnectionFailedException : MigrationException
{
    public ConnectionFailedException(string message, string source)
        : base(message, "CONNECTION_FAILED")
    {
        Source = source;
    }

    public ConnectionFailedException(string message, string source, Exception inner)
        : base(message, "CONNECTION_FAILED", inner)
    {
        Source = source;
    }
}
