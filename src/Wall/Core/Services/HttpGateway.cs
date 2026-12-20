using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace Wall.Core.Services;

public sealed class HttpGateway : IDisposable
{
    private readonly HttpClient _http;
    private readonly LogService _log;
    private readonly Dictionary<string, DateTimeOffset> _backoffUntil = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public HttpGateway(LogService log)
    {
        _log = log;
        _http = new HttpClient(new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            MaxConnectionsPerServer = 6
        })
        {
            Timeout = TimeSpan.FromSeconds(40)
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("WallDesktop/1.0 (Windows; wallpaper manager; +https://commons.wikimedia.org)");
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("*/*"));
    }

    public bool IsOnline
    {
        get
        {
            try
            {
                return System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable();
            }
            catch
            {
                return true;
            }
        }
    }

    public async Task<string> GetStringAsync(string url, string bucket, CancellationToken ct, IDictionary<string, string>? headers = null)
    {
        using var response = await SendAsync(url, bucket, ct, headers).ConfigureAwait(false);
        return await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
    }

    public async Task<byte[]> GetBytesAsync(string url, string bucket, CancellationToken ct)
    {
        using var response = await SendAsync(url, bucket, ct, null).ConfigureAwait(false);
        return await response.Content.ReadAsByteArrayAsync(ct).ConfigureAwait(false);
    }

    public async Task DownloadFileAsync(string url, string destination, string bucket, CancellationToken ct, IProgress<long>? progress = null)
    {
        using var response = await SendAsync(url, bucket, ct, null).ConfigureAwait(false);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        var temp = destination + ".part";
        await using (var input = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false))
        await using (var output = File.Create(temp))
        {
            var buffer = new byte[81920];
            long total = 0;
            int read;
            while ((read = await input.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
            {
                await output.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                total += read;
                progress?.Report(total);
            }
        }

        if (File.Exists(destination))
            File.Delete(destination);
        File.Move(temp, destination);
    }

    private async Task<HttpResponseMessage> SendAsync(string url, string bucket, CancellationToken ct, IDictionary<string, string>? headers)
    {
        ThrowIfBackingOff(bucket);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (headers is not null)
        {
            foreach (var pair in headers)
                request.Headers.TryAddWithoutValidation(pair.Key, pair.Value);
        }

        HttpResponseMessage response;
        try
        {
            response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _log.Warn($"Network error for {bucket}: {ex.Message}");
            throw new WallpaperServiceException(Wall.Ui.Loc.Translate("NetworkError"), ex);
        }

        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            var retry = response.Headers.RetryAfter?.Delta ?? TimeSpan.FromSeconds(20);
            SetBackoff(bucket, retry);
            response.Dispose();
            throw new WallpaperServiceException(Wall.Ui.Loc.Translate("RateLimited"));
        }

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            response.Dispose();
            throw new WallpaperServiceException(Wall.Ui.Loc.Translate("AccessDenied"));
        }

        if (!response.IsSuccessStatusCode)
        {
            var code = (int)response.StatusCode;
            response.Dispose();
            throw new WallpaperServiceException($"{Wall.Ui.Loc.Translate("BadResponse")} ({code}).");
        }

        return response;
    }

    private void ThrowIfBackingOff(string bucket)
    {
        lock (_gate)
        {
            if (_backoffUntil.TryGetValue(bucket, out var until) && until > DateTimeOffset.UtcNow)
            {
                var seconds = Math.Max(1, (int)(until - DateTimeOffset.UtcNow).TotalSeconds);
                throw new WallpaperServiceException($"{Wall.Ui.Loc.Translate("TempLimited")} {seconds}s");
            }
        }
    }

    private void SetBackoff(string bucket, TimeSpan delay)
    {
        lock (_gate)
            _backoffUntil[bucket] = DateTimeOffset.UtcNow.Add(delay);
        _log.Warn($"Rate limited {bucket} for {delay.TotalSeconds:0}s");
    }

    public void Dispose() => _http.Dispose();
}

public sealed class WallpaperServiceException : Exception
{
    public WallpaperServiceException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
