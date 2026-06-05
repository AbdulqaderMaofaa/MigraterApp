using Migrix.Application.Interfaces;

namespace Migrix.Infrastructure.ApiIntegration;

public sealed class ErpApiConfiguration : IErpApiConfiguration
{
    private const string DefaultBaseUrl = "https://stg.api.getyusr.com";
    private string _baseUrl = DefaultBaseUrl;

    public string BaseUrl => _baseUrl;

    public void SetBaseUrl(string baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
            return;

        _baseUrl = baseUrl.TrimEnd('/');
    }

    public Uri ResolveUri(string relativePath)
    {
        var path = relativePath.StartsWith('/') ? relativePath : "/" + relativePath;
        return new Uri($"{_baseUrl}{path}");
    }
}
