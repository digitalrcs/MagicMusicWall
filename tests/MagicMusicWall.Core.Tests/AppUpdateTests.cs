using System.Text.Json;
using MagicMusicWall.Core;
using Xunit;

public class AppUpdateTests
{
    private static readonly Version Installed = new(1, 0, 9);
    private const string Digest = "sha256:ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
    private static string Release(string version = "1.0.10", bool draft = false, bool prerelease = false)
    {
        var name = $"MagicMusicWall-{version}-Setup-x64.exe";
        return JsonSerializer.Serialize(new
        {
            tag_name = "v" + version, draft, prerelease,
            assets = new[] { new { name, size = 3, digest = Digest, state = "uploaded",
                browser_download_url = $"{AppUpdate.Releases}/download/v{version}/{name}" } }
        });
    }

    [Fact]
    public void OffersOnlyNewerStableVersions()
    {
        Assert.Equal(new Version(1, 0, 10), AppUpdate.Select(Release(), Installed)!.Version);
        Assert.Null(AppUpdate.Select(Release("1.0.9"), Installed));
        Assert.Null(AppUpdate.Select(Release("1.0.8"), Installed));
        Assert.Null(AppUpdate.Select(Release(draft: true), Installed));
        Assert.Null(AppUpdate.Select(Release(prerelease: true), Installed));
    }

    [Theory]
    [InlineData("github.com", "example.org")]
    [InlineData("uploaded", "pending")]
    [InlineData("sha256:", "sha512:")]
    [InlineData("1.0.10", "1.0.10-beta")]
    [InlineData("ba7816", "zz7816")]
    public void RejectsInvalidDetails(string from, string to) =>
        Assert.Throws<InvalidDataException>(() => AppUpdate.Select(Release().Replace(from, to), Installed));

    [Fact]
    public async Task ChecksActualFileAndHonorsCancellation()
    {
        var update = AppUpdate.Select(Release(), Installed)!;
        using var output = new MemoryStream();
        await update.CopyAsync(new MemoryStream("abc"u8.ToArray()), output, new Progress<int>(), default);
        await update.VerifyAsync(output, default);
        output.GetBuffer()[0] = 0;
        await Assert.ThrowsAsync<InvalidDataException>(() => update.VerifyAsync(output, default));
        foreach (var bytes in new[] { "ab"u8.ToArray(), "abcd"u8.ToArray() })
            await Assert.ThrowsAsync<InvalidDataException>(() => update.CopyAsync(new MemoryStream(bytes), Stream.Null, new Progress<int>(), default));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            update.CopyAsync(new MemoryStream("abc"u8.ToArray()), Stream.Null, new Progress<int>(), new CancellationToken(true)));
    }
}
