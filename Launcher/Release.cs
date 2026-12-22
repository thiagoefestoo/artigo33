global using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Artigo33.Distribution;

internal record Asset(string Path, long Size, string Sha256);
internal record Envelope(byte[] Payload, byte[] Signature);
internal record Release(string Product, string Channel, string Version, Asset[] Files, string? Track,
    string? AssetBaseUrl = null)
{
    public const int Limit = 16 * 1024 * 1024;
    public const string Game = "Artigo33.exe", Launcher = "Artigo33.Launcher.exe";

    public static Release Verify(byte[] bytes, string channel, RSA key, bool local = false)
    {
        if (bytes.Length > Limit) throw new InvalidDataException("Manifesto muito grande.");
        var signed = JsonSerializer.Deserialize<Envelope>(bytes);
        if (signed?.Payload == null || signed.Signature == null || key.KeySize < 3072 ||
            !key.VerifyData(signed.Payload, signed.Signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss))
            throw new InvalidDataException("Assinatura do manifesto inválida.");
        var release = JsonSerializer.Deserialize<Release>(signed.Payload) ?? throw new InvalidDataException();
        release.Validate(channel, local);
        return release;
    }

    public void Validate(string channel, bool local = false)
    {
        if ((Track != "stable" && !(local && Track == null)) ||
            Product != "Artigo33" || Channel != channel || channel is not ("game" or "launcher") ||
            !System.Version.TryParse(Version, out var version) || version.Build < 0 || version.Revision != -1 ||
            version.ToString() != Version || Files is not { Length: > 0 and <= 60000 })
            throw new InvalidDataException("Produto, versão ou canal inválido.");
        if (AssetBaseUrl is not null &&
            (!Uri.TryCreate(AssetBaseUrl, UriKind.Absolute, out var assetRoot) || assetRoot.Scheme != "https" ||
             assetRoot.UserInfo.Length != 0 || assetRoot.Query.Length != 0 || assetRoot.Fragment.Length != 0 ||
             !AssetBaseUrl.EndsWith("/", StringComparison.Ordinal) || assetRoot.HostNameType != UriHostNameType.Dns ||
             !assetRoot.Host.Contains('.')))
            throw new InvalidDataException("Origem HTTPS de arquivos inválida.");
        var paths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in Files)
        {
            if (file.Size < 0 || !Regex.IsMatch(file.Sha256, @"\A[A-F0-9]{64}\z") ||
                !paths.Add(file.Path) || file.Path.Split('/').Any(UnsafePart))
                throw new InvalidDataException("Arquivo inválido no manifesto.");
        }
        _ = Files.Sum(f => f.Size);
        if (channel == "game" && (!paths.Contains(Game) || !paths.Contains("UnityPlayer.dll") ||
            !Files.Any(f => f.Path.StartsWith("Artigo33_Data/", StringComparison.OrdinalIgnoreCase))) ||
            channel == "launcher" && (Files.Length != 1 || !paths.Contains(Launcher)))
            throw new InvalidDataException("A pasta de distribuição está incompleta.");
    }

    static bool UnsafePart(string part) => part.Length is 0 or > 255 ||
        part.EndsWith('.') || part.EndsWith(' ') || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
        part.Contains('\\') || part.Contains(':') ||
        Regex.IsMatch(part, @"^(CON|AUX|PRN|NUL|COM[0-9¹²³]|LPT[0-9¹²³]) *(?:\.|$)",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public static async Task<bool> Matches(string path, Asset file, CancellationToken ct)
    {
        if (!File.Exists(path) || new FileInfo(path).Length != file.Size) return false;
        await using var stream = File.OpenRead(path);
        return Convert.ToHexString(await SHA256.HashDataAsync(stream, ct)) == file.Sha256;
    }

    public static void NoLinks(string path)
    {
        for (string? p = Path.GetFullPath(path); p != null; p = Path.GetDirectoryName(p))
        {
            if (new FileInfo(p).LinkTarget != null || (Path.Exists(p) &&
                (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0))
                throw new IOException("Escolha uma pasta sem links ou junções.");
        }
    }
}
