using Migrix.Domain.ValueObjects;

namespace Migrix.Application.Interfaces;

public interface IConnectionStringFactory
{
    string Build(ConnectionConfig config);
}
