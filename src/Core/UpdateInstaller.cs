using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater.Core
{
    public static class UpdateInstaller
    {
        public const string ReleasesPage = "https://github.com/ProfessorShroom/PlutoPriceUpdater/releases/latest";

        public static bool IsInstalled
        {
            get
            {
                if (OperatingSystem.IsWindows())
                {
                    string? dir = Path.GetDirectoryName(Environment.ProcessPath);
                    return dir != null && File.Exists(Path.Combine(dir, "unins000.exe"));
                }
                return MacBundlePath != null;
            }
        }

        public static bool CanCheck => OperatingSystem.IsWindows() || OperatingSystem.IsMacOS();

        public static bool CanInstall(UpdateInfo update) =>
            OperatingSystem.IsWindows() ? IsInstalled : OperatingSystem.IsMacOS() && IsInstalled && update.MacUrl != null;

        public static string ManualDownloadUrl(UpdateInfo update) =>
            OperatingSystem.IsMacOS() ? update.MacUrl ?? ReleasesPage : update.PortableUrl;

        public static string? MacBundlePath
        {
            get
            {
                if (!OperatingSystem.IsMacOS() || Environment.ProcessPath is not { } exe) return null;
                var macOs = Directory.GetParent(exe);
                var contents = macOs?.Parent;
                var bundle = contents?.Parent;
                if (macOs?.Name != "MacOS" || contents?.Name != "Contents" || bundle == null
                    || !bundle.Name.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                    return null;
                return bundle.FullName;
            }
        }

        public static async Task DownloadAndRunAsync(UpdateInfo update, Action<string> log)
        {
            if (OperatingSystem.IsMacOS())
            {
                await InstallMacAsync(update, log);
                return;
            }

            string setup = Path.Combine(Path.GetTempPath(), $"PlutoPriceUpdater-Setup-{update.Label}.exe");
            await DownloadAsync(update.DownloadUrl, setup, log);

            log("Installing update - the app will close and reopen.");
            Process.Start(new ProcessStartInfo
            {
                FileName = setup,
                Arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RELAUNCH=1",
                UseShellExecute = true,
            });
        }

        private static async Task InstallMacAsync(UpdateInfo update, Action<string> log)
        {
            string bundle = MacBundlePath ?? throw new InvalidOperationException("This copy isn't running from a .app, so it can't update itself.");
            string url = update.MacUrl ?? throw new InvalidOperationException("This release has no Mac download.");
            string parent = Path.GetDirectoryName(bundle)!;

            string work = Path.Combine(parent, $".PlutoPriceUpdater-update-{Guid.NewGuid():N}");
            try
            {
                Directory.CreateDirectory(work);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
                throw new InvalidOperationException($"The app can't write to {parent}, so it can't replace itself. Download the update yourself instead.", ex);
            }

            try
            {
                string zip = Path.Combine(work, "update.zip");
                await DownloadAsync(url, zip, log);

                string extracted = Path.Combine(work, "app");
                Directory.CreateDirectory(extracted);
                await RunAsync("/usr/bin/ditto", "-x", "-k", zip, extracted);
                File.Delete(zip);

                string newApp = Directory.GetDirectories(extracted, "*.app").FirstOrDefault()
                    ?? throw new InvalidDataException("The update download doesn't contain the app.");
                if (!File.Exists(Path.Combine(newApp, "Contents", "Info.plist")))
                    throw new InvalidDataException("The update download doesn't contain a complete app.");

                log("Checking the update's signature...");
                await RunAsync("/usr/bin/codesign", "--verify", "--deep", "--strict", newApp);

                string script = Path.Combine(work, "install.sh");
                await File.WriteAllTextAsync(script, MacInstallScript);

                log("Installing update - the app will close and reopen.");
                var start = new ProcessStartInfo("/bin/sh") { UseShellExecute = false };
                foreach (var arg in new[] { script, Environment.ProcessId.ToString(), bundle, newApp, work })
                    start.ArgumentList.Add(arg);
                Process.Start(start);
            }
            catch
            {
                try { Directory.Delete(work, true); } catch { }
                throw;
            }
        }

        private const string MacInstallScript = """
            pid="$1"; old="$2"; new="$3"; work="$4"
            while kill -0 "$pid" 2>/dev/null; do sleep 0.5; done
            backup="$work/previous.app"
            if mv "$old" "$backup"; then
              if mv "$new" "$old"; then
                rm -rf "$backup"
              else
                mv "$backup" "$old"
              fi
            fi
            xattr -dr com.apple.quarantine "$old" 2>/dev/null
            open "$old"
            rm -rf "$work"
            """;

        private static async Task RunAsync(string file, params string[] args)
        {
            var start = new ProcessStartInfo(file)
            {
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
            };
            foreach (var arg in args)
                start.ArgumentList.Add(arg);

            using var process = Process.Start(start) ?? throw new InvalidOperationException($"Couldn't run {file}.");
            var stderr = process.StandardError.ReadToEndAsync();
            await process.StandardOutput.ReadToEndAsync();
            await process.WaitForExitAsync();
            if (process.ExitCode != 0)
                throw new InvalidOperationException($"{Path.GetFileName(file)} failed: {(await stderr).Trim()}");
        }

        private static async Task DownloadAsync(string url, string destination, Action<string> log)
        {
            string partial = destination + ".download";

            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) })
            using (var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();
                long? total = response.Content.Headers.ContentLength;

                await using (var source = await response.Content.ReadAsStreamAsync())
                await using (var target = File.Create(partial))
                {
                    var buffer = new byte[81920];
                    long done = 0;
                    int lastReported = -1;
                    int read;
                    while ((read = await source.ReadAsync(buffer)) > 0)
                    {
                        await target.WriteAsync(buffer.AsMemory(0, read));
                        done += read;
                        if (total is > 0)
                        {
                            int percent = (int)(done * 100 / total.Value);
                            if (percent / 10 != lastReported / 10)
                            {
                                lastReported = percent;
                                log($"Downloading update: {percent}%");
                            }
                        }
                    }
                }

                if (total is > 0 && new FileInfo(partial).Length != total.Value)
                    throw new IOException("The update download was incomplete.");
            }

            File.Move(partial, destination, overwrite: true);
        }
    }
}
