using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Migrix.Infrastructure.ApiIntegration;

public interface IErpApiClient
{
    Task<T> PostAsync<T>(string endpoint, object body, CancellationToken ct = default);
    Task<byte[]> PostAndDownloadAsync(string endpoint, object body, CancellationToken ct = default);
    Task<bool> PostFileAsync(string endpoint, byte[] fileData, string fileName, IProgress<double>? progress = null, CancellationToken ct = default);
    Task<bool> PostFileAsync(string endpoint, Stream fileStream, string fileName, IProgress<double>? progress = null, CancellationToken ct = default);
    Task<T> GetAsync<T>(string endpoint, CancellationToken ct = default);
}
