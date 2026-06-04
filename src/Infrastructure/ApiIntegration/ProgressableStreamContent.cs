using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Migrix.Infrastructure.ApiIntegration;

/// <summary>
/// HttpContent that reports upload progress while copying the provided stream to the request stream.
/// </summary>
public sealed class ProgressableStreamContent : HttpContent
{
    private readonly Stream _content;
    private readonly int _bufferSize;
    private readonly IProgress<double>? _progress;
    private readonly bool _leaveOpen;

    public ProgressableStreamContent(Stream content, IProgress<double>? progress = null, int bufferSize = 81920, bool leaveOpen = false)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        _bufferSize = bufferSize; // default used by Stream.CopyToAsync
        _progress = progress;
        _leaveOpen = leaveOpen;
    }

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        var buffer = new byte[_bufferSize];
        long size = 0;
        try
        {
            if (_content.CanSeek)
            {
                size = _content.Length - _content.Position;
            }

            long uploaded = 0;
            int read;
            while ((read = await _content.ReadAsync(buffer, 0, buffer.Length).ConfigureAwait(false)) > 0)
            {
                await stream.WriteAsync(buffer, 0, read).ConfigureAwait(false);
                uploaded += read;
                if (_progress != null && size > 0)
                {
                    double pct = (uploaded / (double)size) * 100.0;
                    _progress.Report(Math.Min(100, pct));
                }
            }

            // If size not known, report 100 at end
            if (_progress != null && size == 0)
            {
                _progress.Report(100);
            }
        }
        finally
        {
            if (!_leaveOpen)
            {
                try { _content.Dispose(); } catch { }
            }
        }
    }

    protected override bool TryComputeLength(out long length)
    {
        if (_content.CanSeek)
        {
            length = _content.Length - _content.Position;
            return true;
        }
        length = -1;
        return false;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_leaveOpen)
        {
            try { _content.Dispose(); } catch { }
        }
        base.Dispose(disposing);
    }
}
