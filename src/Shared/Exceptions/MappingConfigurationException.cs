namespace Migrix.Shared.Exceptions;

public sealed class MappingConfigurationException(string message, string profileName) : MigrationException(message, "MAPPING_CONFIG_ERROR")
{
    public string ProfileName { get; } = profileName;
}
