namespace Migrix.Application.Interfaces;

public interface IErpApiConfiguration
{
    string BaseUrl { get; }
    void SetBaseUrl(string baseUrl);
    Uri ResolveUri(string relativePath);
}
