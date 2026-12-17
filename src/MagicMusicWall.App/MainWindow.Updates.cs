using System.Diagnostics;
using System.IO;
using System.Windows;
using MagicMusicWall.Core;

namespace MagicMusicWall.App;

public partial class MainWindow
{
    private static readonly Version InstalledVersion = new(typeof(App).Assembly.GetName().Version!.ToString(3));
    private static string UpdateFolder => Path.Combine(App.DataDirectory, "Updates");
    private static bool InstalledCopy => !App.IsPortable && !App.Arguments.Contains("--data-dir") &&
        !File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag")) &&
        File.Exists(Path.Combine(AppContext.BaseDirectory, "unins000.exe"));
    private CancellationTokenSource? _updateOperation;
    private AppUpdate? _offer;

    private void StartUpdateChecks()
    {
        if (_closing) return;
        if (InstalledCopy && Directory.Exists(UpdateFolder))
        {
            try
            {
                foreach (var file in Directory.EnumerateFiles(UpdateFolder, "Setup-*.exe"))
                    if (Guid.TryParseExact(Path.GetFileNameWithoutExtension(file)[6..], "N", out _)) File.Delete(file);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { LogCleanup(ex); }
        }
        if (_settings.CheckForUpdates && (InstalledCopy || App.IsPortable))
            _ = CheckForUpdatesAsync(false);
    }

    private void ShowUpdateButton()
    {
        UpdateButton.Content = _offer is null ? "Check for updates" : $"Update to {_offer.Version}";
        UpdateButton.ToolTip = $"Current version {InstalledVersion}";
        UpdateButton.IsEnabled = true;
    }

    private async Task CheckForUpdatesAsync(bool manual)
    {
        if (_updateOperation is not null || _closing) return;
        using var operation = new CancellationTokenSource();
        _updateOperation = operation;
        UpdateButton.IsEnabled = false;
        UpdateButton.Content = "Checking for updates…";
        try
        {
            _offer = await AppUpdate.CheckAsync(InstalledVersion, operation.Token);
            if (!_closing && manual && _offer is null)
                MessageBox.Show(this, $"Magic Music Wall {InstalledVersion} is up to date.", "Updates");
        }
        catch (Exception)
        {
            if (!_closing && manual)
                MessageBox.Show(this, "Could not check the latest GitHub release. Check your connection and try again.", "Updates");
        }
        finally { _updateOperation = null; ShowUpdateButton(); }
    }

    private async void Update_Click(object sender, RoutedEventArgs e)
    {
        if (_updateOperation is not null) { _updateOperation.Cancel(); return; }
        if (_offer is null) await CheckForUpdatesAsync(true);
        if (_closing || _offer is not { } update) return;
        if (!InstalledCopy)
        {
            if (MessageBox.Show(this, $"Version {update.Version} is available. Open GitHub Releases to choose a download? For a portable copy, keep your Data folder and use the portable ZIP.",
                "Updates", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try { Process.Start(new ProcessStartInfo($"{AppUpdate.Releases}/tag/v{update.Version}") { UseShellExecute = true }); }
                catch (Exception ex) { Error(ex); }
            }
            return;
        }
        if (MessageBox.Show(this, $"Download Magic Music Wall {update.Version} from GitHub ({update.Size / 1048576d:N0} MB)?\n\nMusic can keep playing. You’ll be asked before the app closes to install.",
            $"Update from {InstalledVersion}", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;

        using var operation = new CancellationTokenSource(TimeSpan.FromMinutes(15));
        _updateOperation = operation;
        var path = Path.Combine(UpdateFolder, $"Setup-{Guid.NewGuid():N}.exe");
        FileStream? verified = null;
        try
        {
            Directory.CreateDirectory(UpdateFolder);
            UpdateButton.Content = "Cancel download";
            UpdateButton.ToolTip = "Cancel the update and keep playing";
            var progress = new Progress<int>(percent =>
            {
                if (_updateOperation == operation && UpdateButton.IsEnabled) UpdateButton.Content = $"Cancel · {percent}%";
            });
            await using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await update.DownloadAsync(output, progress, operation.Token);
            UpdateButton.IsEnabled = false;
            UpdateButton.Content = "Verifying installer…";
            verified = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
            await update.VerifyAsync(verified, operation.Token);
            await VerifyPublisherAsync(path, update.Version, operation.Token);
            operation.Token.ThrowIfCancellationRequested();
            if (MessageBox.Show(this, $"Install the verified update to {update.Version} now? Playback will stop, your session will be saved, and Magic Music Wall will reopen.",
                "Install update", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            if (_closing || _scanning || _metadataWriting || _queueChanging || !_sessionInitialized)
            {
                Status("Update postponed. Wait for the current operation to finish and try again.");
                return;
            }
            // Hold the file read-only from hashing until Windows opens it, after normal session shutdown.
            App.InstallerOnExit = verified;
            verified = null;
            Close();
        }
        catch (OperationCanceledException) { if (!_closing) Status("Update cancelled or timed out. Nothing was installed."); }
        catch (Exception ex)
        {
            _offer = null;
            if (!_closing) MessageBox.Show(this, $"Update failed. Nothing was installed.\n\n{ex.Message}", "Updates");
        }
        finally
        {
            verified?.Dispose();
            if (App.InstallerOnExit is null && !_closing)
                try { File.Delete(path); } catch (Exception ex) { LogCleanup(ex); }
            _updateOperation = null;
            ShowUpdateButton();
        }
    }

    internal static async Task VerifyPublisherAsync(string path, Version version, CancellationToken token)
    {
        var info = FileVersionInfo.GetVersionInfo(path);
        // Inno Setup pads version-resource strings with spaces.
        if (info.ProductName?.TrimEnd() != "Magic Music Wall" || info.FileDescription?.TrimEnd() != "Magic Music Wall Windows Installer" ||
            info.ProductVersion?.TrimEnd() != version.ToString()) throw new InvalidDataException("Wrong installer product or version.");
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"))
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = Environment.SystemDirectory
        };
        start.Environment["MMW_INSTALLER"] = path;
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-Command");
        start.ArgumentList.Add("""
            $ErrorActionPreference = 'Stop'
            Import-Module ($PSHOME + '\Modules\Microsoft.PowerShell.Security\Microsoft.PowerShell.Security.psd1')
            $s = Microsoft.PowerShell.Security\Get-AuthenticodeSignature -LiteralPath $env:MMW_INSTALLER
            if ($s.Status -ne 'Valid' -or !$s.TimeStamperCertificate) { exit 2 }
            if ($s.SignerCertificate.Subject -cne 'CN=Daniel Roberts Jr., O=Daniel Roberts Jr., L=Morganton, S=nc, C=US') { exit 3 }
            exit 0
            """);
        using var check = Process.Start(start) ?? throw new IOException("Windows could not verify the installer.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(45));
        try { await check.WaitForExitAsync(deadline.Token); }
        catch (OperationCanceledException) { if (!check.HasExited) check.Kill(); throw; }
        if (check.ExitCode != 0) throw new InvalidDataException("Windows could not verify the installer signature, timestamp or publisher.");
    }
}
