using System.Security.Cryptography;
using System.Text.Json;
using Artigo33.Distribution;

try
{
    using var key = RSA.Create(3072);
    if (args is ["public-key", var inputKey, var outputKey])
    {
        var pem = File.ReadAllText(inputKey).Trim();
        if (!pem.StartsWith("-----BEGIN PUBLIC KEY-----", StringComparison.Ordinal))
            throw new InvalidDataException("Apenas a chave pública é permitida.");
        key.ImportFromPem(pem);
        if (key.KeySize < 3072) throw new InvalidDataException("Chave RSA insuficiente.");
        File.WriteAllText(outputKey, key.ExportSubjectPublicKeyInfoPem());
        return 0;
    }
    if (args is ["key-check", var publicKeyPath, var privateKeyPath])
    {
        using var privateKey = RSA.Create();
        using var publicKey = RSA.Create();
        privateKey.ImportFromEncryptedPem(File.ReadAllText(privateKeyPath), Password("Senha da chave privada"));
        publicKey.ImportFromPem(File.ReadAllText(publicKeyPath));
        if (privateKey.KeySize < 3072 || publicKey.KeySize != privateKey.KeySize ||
            !CryptographicOperations.FixedTimeEquals(privateKey.ExportSubjectPublicKeyInfo(), publicKey.ExportSubjectPublicKeyInfo()))
            throw new InvalidDataException("O par de chaves nao corresponde ou tem tamanho insuficiente.");
        Console.WriteLine("Par RSA validado; a chave privada nao foi exibida.");
        return 0;
    }
    if (args is ["verify", "game" or "launcher", var manifestPath, var publicPath])
    {
        using var publicKey = RSA.Create();
        publicKey.ImportFromPem(File.ReadAllText(publicPath));
        var manifestBytes = File.ReadAllBytes(manifestPath);
        var verifiedRelease = Release.Verify(manifestBytes, args[1], publicKey);
        Console.WriteLine($"Manifesto valido: {verifiedRelease.Channel} {verifiedRelease.Version}; {verifiedRelease.Files.Length} arquivos; RSA-PSS/SHA-256.");
        return 0;
    }
    if (args is ["keygen", var directory])
    {
        directory = Path.GetFullPath(directory);
        Directory.CreateDirectory(directory);
        var password = Password("Senha da chave privada");
        if (password.Length < 16 || Password("Repita a senha") != password)
            throw new InvalidOperationException("Use pelo menos 16 caracteres e confirme a senha.");
        var options = new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600000);
        using var file = new StreamWriter(new FileStream(Path.Combine(directory, "private.pem"), FileMode.CreateNew));
        using var pub = new StreamWriter(new FileStream(Path.Combine(directory, "public.pem"), FileMode.CreateNew));
        file.Write(key.ExportEncryptedPkcs8PrivateKeyPem(password, options));
        pub.Write(key.ExportSubjectPublicKeyInfoPem());
        return 0;
    }

    if (args.Length is not (6 or 7) || args[0] != "pack" || args[1] is not ("game" or "launcher"))
        throw new ArgumentException("keygen PASTA, key-check CHAVE_PUBLICA CHAVE_PRIVADA, verify game|launcher MANIFESTO CHAVE_PUBLICA ou pack game|launcher X.Y.Z ORIGEM SAIDA CHAVE_PRIVADA [ASSET_BASE_HTTPS]");
    var channel = args[1];
    var source = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[3]));
    var publicRoot = Path.GetFullPath(args[4]);
    var output = Path.Combine(publicRoot, "stable");
    var secret = Path.GetFullPath(args[5]);
    if (Inside(source, publicRoot) || Inside(publicRoot, source) || Inside(source, secret) || Inside(publicRoot, secret))
        throw new InvalidOperationException("Separe a origem, a saída e a chave privada.");
    if (!Version.TryParse(args[2], out var version) || version.Build < 0 || version.Revision != -1 ||
        version.ToString() != args[2]) throw new ArgumentException("Use a versão X.Y.Z.");
    Release.NoLinks(source);
    Release.NoLinks(output);
    key.ImportFromEncryptedPem(File.ReadAllText(secret), Password("Senha da chave privada"));
    if (key.KeySize < 3072) throw new InvalidDataException("Chave RSA insuficiente.");
    var archive = Path.Combine(output, "releases", channel);
    Release.NoLinks(archive);
    Directory.CreateDirectory(archive);
    var versionFile = Path.Combine(archive, version + ".json");
    var head = Path.Combine(output, channel + ".json");
    Release.NoLinks(head);
    if (File.Exists(head))
    {
        var current = Release.Verify(File.ReadAllBytes(head), channel, key);
        if (version <= Version.Parse(current.Version)) throw new InvalidOperationException("A versão deve aumentar.");
    }
    if (File.Exists(versionFile)) throw new InvalidOperationException("Versão já reservada.");
    if (channel == "launcher")
    {
        var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(Path.Combine(source, Release.Launcher));
        if (new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart) != version)
            throw new InvalidDataException("Versão do executável divergente.");
    }
    var paths = channel == "launcher" ? new[] { Path.Combine(source, Release.Launcher) } :
        Enumerate(source).Order(StringComparer.Ordinal).ToArray();
    var assets = new List<Asset>();
    var blobs = Path.Combine(output, "blobs");
    Directory.CreateDirectory(blobs);
    Release.NoLinks(blobs);
    foreach (var path in paths)
    {
        Release.NoLinks(path);
        var name = Path.GetRelativePath(source, path).Replace('\\', '/');
        if (new[]{".pem",".pfx",".key",".env",".p12"}.Any(s => name.EndsWith(s, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Remova chaves e segredos da build.");
        using var input = File.OpenRead(path);
        var hash = Convert.ToHexString(SHA256.HashData(input));
        var asset = new Asset(name, input.Length, hash);
        assets.Add(asset);
        var blob = Path.Combine(blobs, hash);
        Release.NoLinks(blob);
        if (await Release.Matches(blob, asset, default)) continue;
        input.Position = 0;
        Atomic(blob, input);
    }
    string? assetBase = args.Length == 7 ? args[6] : null;
    var release = new Release("Artigo33", channel, args[2], assets.ToArray(), "stable", assetBase);
    release.Validate(channel);
    var payload = JsonSerializer.SerializeToUtf8Bytes(release);
    var signature = key.SignData(payload, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
    var bytes = JsonSerializer.SerializeToUtf8Bytes(new Envelope(payload, signature));
    Release.Verify(bytes, channel, key);
    Atomic(versionFile, new MemoryStream(bytes), false);
    Atomic(head, new MemoryStream(bytes));
    Console.WriteLine($"Pacote local {channel} {release.Version} • {assets.Count} arquivos.");
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static bool Inside(string root, string path)
{
    var relative = Path.GetRelativePath(root, path);
    return !Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar);
}

static IEnumerable<string> Enumerate(string root)
{
    foreach (var path in Directory.EnumerateFileSystemEntries(root))
    {
        Release.NoLinks(path);
        if (Directory.Exists(path))
        {
            if (Path.GetFileName(path).Contains("DontShipItWithYourGame", StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(path).EndsWith("_BurstDebugInformation_DoNotShip", StringComparison.OrdinalIgnoreCase))
                continue;
            foreach (var nested in Enumerate(path)) yield return nested;
        }
        else yield return path;
    }
}

static void Atomic(string path, Stream input, bool overwrite = true)
{
    var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
    try
    {
        using (var file = new FileStream(temp, FileMode.CreateNew)) input.CopyTo(file);
        File.Move(temp, path, overwrite);
    }
    finally { File.Delete(temp); }
}

static string Password(string label)
{
    if (Console.IsInputRedirected) throw new InvalidOperationException("Use um terminal interativo.");
    Console.Write(label + " > ");
    string result = "";
    while (true)
    {
        var k = Console.ReadKey(true);
        if (k.Key == ConsoleKey.Enter) { Console.WriteLine(); return result; }
        if (k.Key == ConsoleKey.Backspace && result.Length > 0) result = result[..^1];
        else if (!char.IsControl(k.KeyChar)) result += k.KeyChar;
    }
}
