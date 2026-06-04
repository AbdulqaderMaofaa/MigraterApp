namespace Migrix.Shared.Exceptions;

public sealed class TemplateValidationException(string message, IReadOnlyList<string> errors) : MigrationException(message, "TEMPLATE_INVALID")
{
    public IReadOnlyList<string> ValidationErrors { get; } = errors;
}
