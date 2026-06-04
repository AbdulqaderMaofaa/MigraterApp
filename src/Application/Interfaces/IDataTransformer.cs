using Migrix.Application.DTOs;
using Migrix.Domain.Entities;

namespace Migrix.Application.Interfaces;

public interface IDataTransformer
{
    IReadOnlyList<Dictionary<string, object>> Transform(
        IReadOnlyList<Dictionary<string, object>> sourceData,
        MappingProfile mappingProfile);
    Dictionary<string, object> TransformRecord(
        Dictionary<string, object> sourceRecord,
        MappingProfile mappingProfile);
}
