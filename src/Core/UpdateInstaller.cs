using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

// Copyright © Charlie Howard 2025-2026 All rights reserved

namespace PlutoPrice_Updater.Core
{
    public static class UpdateInstaller
    {
        public static bool IsInstalled
        {
            get
            {
                if (!OperatingSystem.IsWindows()) return false;
                string? dir = Path.GetDirectoryName(Environment.ProcessPath);
                return dir != null && File.Exists(Path.Combine(dir, "unins000.exe"));
            }
        }

        public static async Task DownloadAndRunAsync(UpdateInfo update, Action<string> log)
        {
            string setup = Path.Combine(Path.GetTempPath(), $"PlutoPriceUpdater-Setup-{update.Version}.exe");
            string partial = setup + ".download";

            using (var http = new HttpClient { Timeout = TimeSpan.FromMinutes(10) })
            using (var response = await http.GetAsync(update.DownloadUrl, HttpCompletionOption.ResponseHeadersRead))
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

            File.Move(partial, setup, overwrite: true);

            log("Installing update - the app will close and reopen.");
            Process.Start(new ProcessStartInfo
            {
                FileName = setup,
                Arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS /RELAUNCH=1",
                UseShellExecute = true,
            });
        }
    }
}
