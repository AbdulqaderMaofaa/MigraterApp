namespace Migrix.Shared.Exceptions;

public class MigrationException : Exception
{
    public string ErrorCode { get; }

    public MigrationException(string message, string errorCode = "MIGRATION_ERROR")
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public MigrationException(string message, string errorCode, Exception inner)
        : base(message, inner)
    {
        ErrorCode = errorCode;
    }
}
