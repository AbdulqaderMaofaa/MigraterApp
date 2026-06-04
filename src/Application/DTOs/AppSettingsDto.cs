using Migrix.Domain.Enums;

namespace Migrix.Application.DTOs;

public sealed record AppSettingsDto
{
    public DatabaseProvider? LastDatabaseProvider { get; set; }
    public string? LastServer { get; set; }
    public string? LastDatabase { get; set; }
    public bool LastUseWindowsAuth { get; set; } = true;
    public string? LastUserId { get; set; }
    public string? LastPasswordEncrypted { get; set; }

    public ExportMode? LastExportMode { get; set; }
    public string? LastOutputDirectory { get; set; }
    public string? LastTemplateId { get; set; }
    public string? LastErpEntityName { get; set; }

    public string? ErpUserIdentifier { get; set; }
    public string? ErpPasswordEncrypted { get; set; }
    public string? ErpApiBaseUrl { get; set; }

    public double WindowLeft { get; set; } = double.NaN;
    public double WindowTop { get; set; } = double.NaN;
    public double WindowWidth { get; set; } = 1200;
    public double WindowHeight { get; set; } = 800;
    public bool WindowMaximized { get; set; }
}
