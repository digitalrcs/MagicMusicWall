using System.Security.Cryptography;
using System.Text.Json;

namespace MagicMusicWall.Core;

public sealed record AppUpdate(Version Version, Uri Download, long Size, string Sha256)
{
    public const string Releases = "https://github.com/digitalrcs/MagicMusicWall/releases";
    private static readonly HttpClient Client = new() { Timeout = Timeout.InfiniteTimeSpan };

    public static async Task<AppUpdate?> CheckAsync(Version installed, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://api.github.com/repos/digitalrcs/MagicMusicWall/releases/latest");
        request.Headers.UserAgent.ParseAdd($"MagicMusicWall/{installed}");
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(2_000_000, timeout.Token);
        return Select(await response.Content.ReadAsStringAsync(timeout.Token), installed);
    }

    public static AppUpdate? Select(string json, Version installed)
    {
        using var document = JsonDocument.Parse(json);
        var release = document.RootElement;
        if (release.GetProperty("draft").GetBoolean() || release.GetProperty("prerelease").GetBoolean()) return null;
        var tag = release.GetProperty("tag_name").GetString();
        if (tag is not ['v', ..] || !Version.TryParse(tag[1..], out var version) ||
            version.Build < 0 || version.Revision >= 0 || tag != $"v{version}")
            throw new InvalidDataException("Unexpected release version.");
        if (version <= installed) return null;
        var name = $"MagicMusicWall-{version}-Setup-x64.exe";
        var url = $"{Releases}/download/{tag}/{name}";
        var asset = release.GetProperty("assets").EnumerateArray().Single(a => a.GetProperty("name").GetString() == name);
        var digest = asset.GetProperty("digest").GetString();
        var size = asset.GetProperty("size").GetInt64();
        if (asset.GetProperty("state").GetString() != "uploaded" ||
            asset.GetProperty("browser_download_url").GetString() != url || size is <= 0 or > 1_073_741_824 ||
            digest is not { Length: 71 } || !digest.StartsWith("sha256:", StringComparison.Ordinal) || !digest[7..].All(Uri.IsHexDigit))
            throw new InvalidDataException("Invalid installer details.");
        return new(version, new Uri(url), size, digest[7..]);
    }

    public async Task DownloadAsync(Stream destination, IProgress<int> progress, CancellationToken token)
    {
        using var response = await Client.GetAsync(Download, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        if (response.RequestMessage?.RequestUri?.Scheme != Uri.UriSchemeHttps ||
            response.Content.Headers.ContentLength is long length && length != Size)
            throw new InvalidDataException("Unexpected installer response.");
        await using var source = await response.Content.ReadAsStreamAsync(token);
        await CopyAsync(source, destination, progress, token);
    }

    public async Task CopyAsync(Stream source, Stream destination, IProgress<int> progress, CancellationToken token)
    {
        var buffer = new byte[81920];
        long total = 0;
        var last = -1;
        int count;
        while ((count = await source.ReadAsync(buffer, token)) > 0)
        {
            total += count;
            if (total > Size) throw new InvalidDataException("Installer exceeds release size.");
            await destination.WriteAsync(buffer.AsMemory(0, count), token);
            var percent = (int)(total * 100 / Size);
            if (percent != last) progress.Report(last = percent);
        }
        if (total != Size) throw new InvalidDataException("Incomplete installer.");
    }

    public async Task VerifyAsync(Stream file, CancellationToken token)
    {
        file.Position = 0;
        if (file.Length != Size || !Convert.ToHexString(await SHA256.HashDataAsync(file, token)).Equals(Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Installer verification failed.");
    }
}
