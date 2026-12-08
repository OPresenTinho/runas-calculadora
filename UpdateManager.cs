using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Security.Cryptography;
using System.Text;

namespace Calculadora
{
    internal sealed class UpdateCheckResult
    {
        public bool IsUpdateAvailable;
        public string CurrentVersion;
        public string LatestVersion;
        public string InstallerUrl;
        public string InstallerSha256;
        public string Error;
    }

    [DataContract]
    internal sealed class GitHubReleaseInfo
    {
        [DataMember(Name = "tag_name")] public string TagName { get; set; }
        [DataMember(Name = "draft")] public bool Draft { get; set; }
        [DataMember(Name = "prerelease")] public bool Prerelease { get; set; }
        [DataMember(Name = "assets")] public List<GitHubReleaseAsset> Assets { get; set; }
    }

    [DataContract]
    internal sealed class GitHubReleaseAsset
    {
        [DataMember(Name = "name")] public string Name { get; set; }
        [DataMember(Name = "browser_download_url")] public string DownloadUrl { get; set; }
    }

    [DataContract]
    internal sealed class UpdateManifest
    {
        [DataMember(Name = "version")] public string Version { get; set; }
        [DataMember(Name = "installer_url")] public string InstallerUrl { get; set; }
        [DataMember(Name = "installer_sha256")] public string InstallerSha256 { get; set; }
    }

    internal static class UpdateManager
    {
        private const string InstallerAssetName = "Instalador_Runas.exe";
        private const string ManifestAssetName = "latest.json";

        public static bool ShouldCheckOnStartup()
        {
            if (String.IsNullOrWhiteSpace(AppBuildInfo.GitHubRepository)) return false;
            try
            {
                string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RunasCalculator");
                string marker = Path.Combine(folder, "last-update-check.txt");
                DateTime last;
                if (File.Exists(marker) && DateTime.TryParse(File.ReadAllText(marker), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out last) &&
                    DateTime.UtcNow - last.ToUniversalTime() < TimeSpan.FromHours(6)) return false;
                Directory.CreateDirectory(folder);
                File.WriteAllText(marker, DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
            }
            catch { }
            return true;
        }

        public static UpdateCheckResult CheckLatest()
        {
            UpdateCheckResult result = new UpdateCheckResult { CurrentVersion = AppBuildInfo.CurrentVersion };
            string repository = (AppBuildInfo.GitHubRepository ?? "").Trim().Trim('/');
            if (repository.Length == 0 || repository.IndexOf('/') <= 0 || repository.LastIndexOf('/') == repository.Length - 1)
            {
                result.Error = "O endereço de atualização ainda não foi configurado.";
                return result;
            }

            try
            {
                ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                Uri api = new Uri("https://api.github.com/repos/" + repository + "/releases/latest");
                GitHubReleaseInfo release = ReadJson<GitHubReleaseInfo>(api);
                Version latest;
                Version current;
                if (release == null || String.IsNullOrWhiteSpace(release.TagName) ||
                    !Version.TryParse(release.TagName.Trim().TrimStart('v', 'V'), out latest))
                {
                    result.Error = "A versão publicada no GitHub não está em um formato reconhecido.";
                    return result;
                }
                if (!Version.TryParse(AppBuildInfo.CurrentVersion, out current)) current = new Version(0, 0, 0, 0);
                result.LatestVersion = latest.ToString();
                if (latest <= current) return result;

                GitHubReleaseAsset installer = FindAsset(release, InstallerAssetName);
                GitHubReleaseAsset manifestAsset = FindAsset(release, ManifestAssetName);
                if (installer == null || manifestAsset == null || !IsReleaseUrl(installer.DownloadUrl) || !IsReleaseUrl(manifestAsset.DownloadUrl))
                {
                    result.Error = "A versão nova não contém os arquivos de atualização esperados.";
                    return result;
                }

                UpdateManifest manifest = ReadJson<UpdateManifest>(new Uri(manifestAsset.DownloadUrl));
                if (manifest == null || String.IsNullOrWhiteSpace(manifest.InstallerSha256) ||
                    !String.Equals(manifest.Version, latest.ToString(), StringComparison.OrdinalIgnoreCase) ||
                    !String.Equals(manifest.InstallerUrl, installer.DownloadUrl, StringComparison.OrdinalIgnoreCase) ||
                    manifest.InstallerSha256.Length != 64)
                {
                    result.Error = "O arquivo de atualização publicado não passou pela conferência.";
                    return result;
                }

                result.IsUpdateAvailable = true;
                result.InstallerUrl = manifest.InstallerUrl;
                result.InstallerSha256 = manifest.InstallerSha256.ToLowerInvariant();
                return result;
            }
            catch (WebException ex)
            {
                result.Error = ex.Status == WebExceptionStatus.ProtocolError
                    ? "Não consegui consultar a versão no GitHub. Confira se o repositório público já foi criado."
                    : "Não consegui consultar a versão. Verifique a conexão com a internet.";
                return result;
            }
            catch (Exception ex)
            {
                result.Error = "Não consegui verificar a atualização: " + ex.Message;
                return result;
            }
        }

        public static string DownloadAndVerifyInstaller(UpdateCheckResult update)
        {
            if (update == null || !update.IsUpdateAvailable || !IsReleaseUrl(update.InstallerUrl))
                throw new InvalidOperationException("A atualização não está pronta para baixar.");

            string fileName = "Runas-Update-" + update.LatestVersion.Replace('.', '-') + "-" + Guid.NewGuid().ToString("N") + ".exe";
            string path = Path.Combine(Path.GetTempPath(), fileName);
            try
            {
                DownloadToFile(new Uri(update.InstallerUrl), path);
                string actual = CalculateSha256(path);
                if (!String.Equals(actual, update.InstallerSha256, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("O arquivo baixado não confere com a verificação de integridade publicada.");
                return path;
            }
            catch
            {
                try { if (File.Exists(path)) File.Delete(path); } catch { }
                throw;
            }
        }

        private static GitHubReleaseAsset FindAsset(GitHubReleaseInfo release, string name)
        {
            if (release == null || release.Assets == null) return null;
            foreach (GitHubReleaseAsset asset in release.Assets)
                if (asset != null && String.Equals(asset.Name, name, StringComparison.OrdinalIgnoreCase)) return asset;
            return null;
        }

        private static bool IsReleaseUrl(string url)
        {
            Uri uri;
            return Uri.TryCreate(url, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps &&
                String.Equals(uri.Host, "github.com", StringComparison.OrdinalIgnoreCase) &&
                uri.AbsolutePath.IndexOf("/releases/download/", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static T ReadJson<T>(Uri uri) where T : class
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = "GET";
            request.Timeout = 12000;
            request.ReadWriteTimeout = 12000;
            request.UserAgent = "RunasCalculatorUpdater/2";
            request.Accept = "application/vnd.github+json, application/json";
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream input = response.GetResponseStream())
            {
                DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(T));
                return serializer.ReadObject(input) as T;
            }
        }

        private static void DownloadToFile(Uri uri, string destination)
        {
            HttpWebRequest request = (HttpWebRequest)WebRequest.Create(uri);
            request.Method = "GET";
            request.Timeout = 20000;
            request.ReadWriteTimeout = 60000;
            request.UserAgent = "RunasCalculatorUpdater/2";
            using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
            using (Stream input = response.GetResponseStream())
            using (FileStream output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                byte[] buffer = new byte[65536];
                int read;
                while ((read = input.Read(buffer, 0, buffer.Length)) > 0) output.Write(buffer, 0, read);
            }
        }

        private static string CalculateSha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream input = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(input);
                StringBuilder text = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash) text.Append(value.ToString("x2", CultureInfo.InvariantCulture));
                return text.ToString();
            }
        }
    }
}
