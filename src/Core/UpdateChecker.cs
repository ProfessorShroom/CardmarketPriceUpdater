using System;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

// Copyright © Charlie Howard 2025-2026 All rights reserved


namespace PlutoPrice_Updater.Core
{
    // Beta is the beta number (3 for 5.2.0.0b3), or null for a full release.
    public record UpdateInfo(Version Version, int? Beta, string DownloadUrl, string PortableUrl, string ChangelogUrl, bool Mandatory,
        string? MacArm64Url = null, string? MacX64Url = null)
    {
        public string Label => Version.ToString(4) + (Beta is { } b ? $"b{b}" : "");

        public string? MacUrl =>
            System.Runtime.InteropServices.RuntimeInformation.OSArchitecture == System.Runtime.InteropServices.Architecture.Arm64
                ? MacArm64Url ?? MacX64Url
                : MacX64Url;

        public bool IsNewerThan(Version version, int? beta) => UpdateChecker.Compare(Version, Beta, version, beta) > 0;
    }

    public static class UpdateChecker
    {
        public const string ReleaseUrl = "https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/refs/heads/main/update.xml";
        public const string BetaUrl = "https://raw.githubusercontent.com/ProfessorShroom/PlutoPriceUpdater/refs/heads/main/update-beta.xml";

        private static readonly Regex VersionPattern = new(@"^(\d+\.\d+\.\d+\.\d+)(?:b(\d+))?$");

        // "5.2.0.0b3" -> (5.2.0.0, 3), "5.2.0.0" -> (5.2.0.0, null).
        public static bool TryParse(string? text, out Version version, out int? beta)
        {
            version = new Version(0, 0, 0, 0);
            beta = null;
            var match = VersionPattern.Match(text?.Split('+')[0].Trim() ?? "");
            if (!match.Success || !Version.TryParse(match.Groups[1].Value, out var parsed)) return false;
            version = parsed;
            if (match.Groups[2].Success) beta = int.Parse(match.Groups[2].Value);
            return true;
        }

        // A full release is newer than any beta of the same version: 5.2.0.0b1 < 5.2.0.0b2 < 5.2.0.0.
        public static int Compare(Version a, int? aBeta, Version b, int? bBeta)
        {
            int byVersion = a.CompareTo(b);
            if (byVersion != 0) return byVersion;
            return (aBeta ?? int.MaxValue).CompareTo(bBeta ?? int.MaxValue);
        }

        // A full release only looks at update.xml. A beta also looks at update-beta.xml and gets whichever is newer.
        public static async Task<UpdateInfo?> CheckAsync(Version currentVersion, int? currentBeta)
        {
            var release = CheckAsync(ReleaseUrl, currentVersion, currentBeta);
            if (currentBeta is null) return await release;

            var beta = CheckAsync(BetaUrl, currentVersion, currentBeta);
            var results = await Task.WhenAll(release, beta);
            var (r, b) = (results[0], results[1]);
            if (r is null) return b;
            if (b is null) return r;
            return b.IsNewerThan(r.Version, r.Beta) ? b : r;
        }

        public static async Task<UpdateInfo?> CheckAsync(string updateXmlUrl, Version currentVersion, int? currentBeta)
        {
            try
            {
                using var http = new HttpClient();
                string xml = await RetryPolicy.RunAsync(
                    () => http.GetStringAsync(updateXmlUrl),
                    maxAttempts: 2, initialDelaySeconds: 1);

                var doc = XDocument.Parse(xml);
                var item = doc.Root;
                if (item is null) return null;

                string? versionText = item.Element("version")?.Value;
                string? url = item.Element("url")?.Value;
                string? portable = item.Element("portableUrl")?.Value;
                string? changelog = item.Element("changelog")?.Value;
                bool mandatory = bool.TryParse(item.Element("mandatory")?.Value, out var m) && m;
                string? macArm64 = item.Element("macArm64Url")?.Value;
                string? macX64 = item.Element("macX64Url")?.Value;

                if (versionText is null || url is null) return null;
                if (!TryParse(versionText, out var remoteVersion, out var remoteBeta)) return null;

                var update = new UpdateInfo(remoteVersion, remoteBeta, url, string.IsNullOrWhiteSpace(portable) ? url : portable, changelog ?? string.Empty, mandatory,
                    string.IsNullOrWhiteSpace(macArm64) ? null : macArm64.Trim(), string.IsNullOrWhiteSpace(macX64) ? null : macX64.Trim());
                return update.IsNewerThan(currentVersion, currentBeta) ? update : null;
            }
            catch
            {
                return null;
            }
        }
    }
}
