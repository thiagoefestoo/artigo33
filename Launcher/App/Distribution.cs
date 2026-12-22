using System.Diagnostics;
using System.Net.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Reflection;
using System.Security.Cryptography;
using Artigo33.Distribution;

namespace Artigo33.Launcher;

internal record Transfer(string Label, double Percent, double Speed = 0, long Done = 0, long Total = 0);
internal record Package(Release Info, byte[] Bytes);

internal static class DistributionClient
{
    // Directory of the independent static origin. Include the trailing slash.
    internal static readonly string Origin = Resource("origin.txt");
    static string Resource(string name)
    {
        using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(name)!);
        return reader.ReadToEnd().Trim();
    }
    const string Health = "https://artigo33.onrender.com/health";
    static readonly HttpClient Http = new(new HttpClientHandler
        { AllowAutoRedirect = false, UseCookies = false }) { Timeout = Timeout.InfiniteTimeSpan };

    public static async Task<bool> Online(CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(45));
        using var response = await Http.GetAsync(Health, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(8192, timeout.Token);
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(timeout.Token));
        return json.RootElement.TryGetProperty("status", out var value) && value.GetString() == "ok";
    }

    static Uri Url(string path)
    {
        if (!Uri.TryCreate(Origin, UriKind.Absolute, out var root) || root.Scheme != "https" ||
            root.IsLoopback || root.HostNameType != UriHostNameType.Dns || !root.Host.Contains('.') ||
            root.Host == new Uri(Health).Host || root.UserInfo + root.Query + root.Fragment != "" ||
            !Origin.EndsWith('/')) throw new InvalidOperationException("Configure a origem HTTPS de produção.");
        return new Uri(root, "stable/" + path);
    }

    static Package Verify(byte[] bytes, string channel, bool local = false)
    {
        using var key = RSA.Create();
        string pem = Resource("public.pem");
        if (!pem.StartsWith("-----BEGIN PUBLIC KEY-----", StringComparison.Ordinal))
            throw new InvalidDataException("Configure a chave pública do launcher.");
        key.ImportFromPem(pem);
        return new(Release.Verify(bytes, channel, key, local), bytes);
    }

    public static async Task<Package> Fetch(string channel, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        using var response = await Http.GetAsync(Url(channel + ".json"), HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(Release.Limit, timeout.Token);
        byte[] bytes = await response.Content.ReadAsByteArrayAsync(ct);
        return await Task.Run(() => Verify(bytes, channel), ct);
    }

    public static Package? Installed(string root, string channel, string slot = "signed")
    {
        var path = Path.Combine(root, $"{channel}.{slot}.json");
        Release.NoLinks(path);
        if (!File.Exists(path)) return null;
        if (new FileInfo(path).Length > Release.Limit) throw new InvalidDataException("Manifesto local inválido.");
        return Verify(File.ReadAllBytes(path), channel, slot != "pending");
    }

    public static string Folder(string root, Release release) =>
        Path.Combine(root, release.Channel, release.Version);

    static string Safe(string dir, Asset file)
    {
        var path = Path.GetFullPath(Path.Combine(dir, file.Path));
        if (!path.StartsWith(Path.TrimEndingDirectorySeparator(dir) + Path.DirectorySeparatorChar,
            StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Caminho inválido.");
        Release.NoLinks(path);
        return path;
    }

    static void CheckContents(string dir, Release release)
    {
        var allowed = release.Files.Select(f => Safe(dir, f)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var dirs = new Stack<string>();
        dirs.Push(dir);
        while (dirs.TryPop(out var folder))
        {
            foreach (var path in Directory.EnumerateFileSystemEntries(folder))
            {
                Release.NoLinks(path);
                if (Directory.Exists(path)) dirs.Push(path);
                else if (!allowed.Contains(path))
                    throw new InvalidDataException($"Arquivo fora do manifesto. Mova-o para outra pasta e tente novamente.\n{path}");
            }
        }
    }

    public static async Task<string> ForPlay(string root, IProgress<Transfer> progress, CancellationToken ct)
    {
        var local = Installed(root, "game")?.Info ?? throw new InvalidOperationException("Instale o jogo.");
        return await ValidateGame(root, local, progress, ct);
    }

    public static async Task<string> ValidateGame(string root, Release local, IProgress<Transfer> progress, CancellationToken ct)
    {
        string dir = Folder(root, local);
        CheckContents(dir, local);
        int n = 0;
        foreach (var file in local.Files)
        {
            ct.ThrowIfCancellationRequested();
            if (n++ % 16 == 0) progress.Report(new("Validando arquivos", 100d * n / local.Files.Length));
            if (!await Release.Matches(Safe(dir, file), file, ct))
                throw new InvalidDataException("Arquivo ausente ou alterado. Use Reparar.");
        }
        return Path.Combine(dir, Release.Game);
    }

    public static async Task<string> Install(string root, Package package, IProgress<Transfer> progress, CancellationToken ct)
    {
        var next = package.Info;
        var old = Installed(root, next.Channel)?.Info;
        if (old != null && (Version.Parse(old.Version) > Version.Parse(next.Version) ||
            old.Version == next.Version && !old.Files.SequenceEqual(next.Files)))
            throw new InvalidDataException("Versão anterior ou reutilizada. Confira a publicação.");
        string dir = Folder(root, next);
        Release.NoLinks(dir);
        Directory.CreateDirectory(dir);
        var work = new List<(Asset asset, string? source)>();
        int n = 0;
        foreach (var file in next.Files)
        {
            ct.ThrowIfCancellationRequested();
            if (n++ % 16 == 0) progress.Report(new("Conferindo arquivos", 100d * n / next.Files.Length));
            if (await Release.Matches(Safe(dir,file), file, ct)) continue;
            string? source = old != null && old.Version != next.Version ? Safe(Folder(root,old), file) : null;
            if (source != null && !await Release.Matches(source, file, ct)) source = null;
            work.Add((file, source));
        }
        var cache = Path.Combine(root, ".downloads");
        Release.NoLinks(cache);
        Directory.CreateDirectory(cache);
        var unique = new HashSet<string>();
        long remaining = package.Bytes.Length;
        foreach (var (asset, original) in work)
        {
            var part = Path.Combine(cache, asset.Sha256 + ".part");
            Release.NoLinks(part);
            long saved = original == null && unique.Add(asset.Sha256) && File.Exists(part) ? new FileInfo(part).Length : 0;
            remaining += asset.Size - (saved <= asset.Size ? saved : 0);
        }
        if (new DriveInfo(Path.GetPathRoot(dir)!).AvailableFreeSpace < remaining)
            throw new IOException("Espaço livre insuficiente para preparar a versão.");

        long total = work.Where(w => w.source == null).Sum(w => w.asset.Size);
        var elapsed = Stopwatch.StartNew();
        long complete = 0, transferred = 0, last = -200;
        int index = 0;
        foreach (var (file, source) in work)
        {
            ct.ThrowIfCancellationRequested();
            string dest = Safe(dir, file);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            string temp = Path.Combine(cache, file.Sha256 + ".part");
            Release.NoLinks(temp);
            void Update(long position, int received)
            {
                transferred += received;
                long ms = elapsed.ElapsedMilliseconds;
                if (ms - last < 150) return;
                last = ms;
                long done = complete + (source == null ? position : 0);
                progress.Report(new(source == null ? "Baixando arquivos" : "Reutilizando arquivos",
                    total > 0 ? 100d * done / total : 100d * index / work.Count,
                    transferred * 1000d / Math.Max(1, ms), done, total));
            }
            if (source != null)
            {
                Update(0, 0);
                if (File.Exists(temp)) File.Delete(temp);
                await using var input = File.OpenRead(source);
                await using var output = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, true);
                await input.CopyToAsync(output, ct);
            }
            else await Download(file, temp, Update, ct, next.AssetBaseUrl);

            if (!await Release.Matches(temp, file, ct))
            {
                File.Delete(temp);
                throw new InvalidDataException($"Falha de integridade em {file.Path}.");
            }
            ct.ThrowIfCancellationRequested();
            File.Move(temp, dest, true);
            if (source == null) complete += file.Size;
            index++;
        }
        CheckContents(dir, next);
        ct.ThrowIfCancellationRequested();
        if (next.Channel == "launcher") WriteSlot(root, package, "pending");
        else
        {
            Activate(root, package);
        }
        progress.Report(new("Versão verificada", 100));
        return dir;
    }

    public static void WriteSlot(string root, Package package, string slot)
    {
        string file = Path.Combine(root, $"{package.Info.Channel}.{slot}.json");
        Release.NoLinks(file);
        string tmp = file + "." + Guid.NewGuid().ToString("N");
        try
        {
            using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write))
            {
                stream.Write(package.Bytes);
                stream.Flush(true);
            }
            File.Move(tmp, file, true);
        }
        finally { File.Delete(tmp); }
    }

    public static void Activate(string root, Package package)
    {
        var old = Installed(root, package.Info.Channel);
        if (old != null && old.Info.Version != package.Info.Version)
        {
            if (package.Info.Channel != "game" || Installed(root, "game", "trial")?.Info.Version != old.Info.Version)
                WriteSlot(root, old, "previous");
            if (package.Info.Channel == "game") WriteSlot(root, package, "trial");
        }
        WriteSlot(root, package, "signed");
    }

    public static bool Rejected(string root, Release candidate) =>
        Installed(root, candidate.Channel, "rejected") is { } bad &&
        Version.Parse(candidate.Version) <= Version.Parse(bad.Info.Version);

    static async Task Download(Asset asset, string temp, Action<long,int> progress, CancellationToken ct,
        string? assetBaseUrl)
    {
        for (int attempt = 0; ; attempt++)
        {
            ct.ThrowIfCancellationRequested();
            long offset = File.Exists(temp) ? new FileInfo(temp).Length : 0;
            if (offset == asset.Size && await Release.Matches(temp, asset, ct)) return;
            if (offset >= asset.Size && File.Exists(temp)) { File.Delete(temp); offset = 0; }
            try
            {
                await Receive(asset, temp, offset, progress, ct, assetBaseUrl);
                if (offset == 0 || await Release.Matches(temp, asset, ct)) return;
                File.Delete(temp);
                throw new IOException("Fragmento inválido. Reiniciando download.");
            }
            catch (Exception ex) when (attempt < 3 && !ct.IsCancellationRequested &&
                ex is HttpRequestException or OperationCanceledException or IOException)
            {
                await Task.Delay(1000 << attempt, ct);
            }
        }
    }

    static async Task Receive(Asset asset, string temp, long offset, Action<long,int> progress, CancellationToken ct,
        string? assetBaseUrl)
    {
        Uri downloadUri = assetBaseUrl is null
            ? Url("blobs/" + asset.Sha256)
            : new Uri(new Uri(assetBaseUrl, UriKind.Absolute), asset.Sha256);
        using var request = new HttpRequestMessage(HttpMethod.Get, downloadUri);
        if (offset > 0) request.Headers.Range = new RangeHeaderValue(offset, null);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(45000);
        using var response = await SendDownload(request, timeout.Token);
        if (response.StatusCode == HttpStatusCode.RequestedRangeNotSatisfiable && offset > 0)
        {
            File.Delete(temp);
            throw new IOException("Reiniciando transferência.");
        }
        response.EnsureSuccessStatusCode();
        if (response.StatusCode == HttpStatusCode.OK) offset = 0;
        else
        {
            var range = response.Content.Headers.ContentRange;
            if (response.StatusCode != HttpStatusCode.PartialContent || range?.Unit != "bytes" ||
                range.From != offset || range.To != asset.Size - 1 || range.Length != asset.Size)
                throw new InvalidDataException("Intervalo de download inválido.");
        }
        if (response.Content.Headers.ContentLength is long size && size != asset.Size - offset)
            throw new InvalidDataException("Tamanho de download inválido.");
        await using var input = await response.Content.ReadAsStreamAsync(timeout.Token);
        if (offset == 0 && File.Exists(temp)) File.Delete(temp);
        await using var output = new FileStream(temp, offset == 0 ? FileMode.CreateNew : FileMode.Append,
            FileAccess.Write, FileShare.None, 131072, true);
        if (output.Length != offset) throw new IOException("Fragmento modificado.");
        var buffer = new byte[131072];
        progress(offset, 0);
        while (true)
        {
            timeout.CancelAfter(45000);
            int count = await input.ReadAsync(buffer, timeout.Token);
            if (count == 0) break;
            offset += count;
            if (offset > asset.Size) throw new InvalidDataException("Arquivo excedeu o tamanho assinado.");
            await output.WriteAsync(buffer.AsMemory(0,count), ct);
            progress(offset, count);
        }
        if (offset != asset.Size) throw new IOException("Download incompleto.");
    }

    static async Task<HttpResponseMessage> SendDownload(HttpRequestMessage initial, CancellationToken ct)
    {
        var request = initial;
        for (int hop = 0; hop <= 5; hop++)
        {
            var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.StatusCode is not (HttpStatusCode.MovedPermanently or HttpStatusCode.Redirect or
                HttpStatusCode.TemporaryRedirect or HttpStatusCode.PermanentRedirect))
            {
                if (!ReferenceEquals(request, initial)) request.Dispose();
                return response;
            }
            Uri? next = response.Headers.Location is { } location
                ? (location.IsAbsoluteUri ? location : new Uri(request.RequestUri!, location)) : null;
            response.Dispose();
            if (next is null || next.Scheme != "https" || next.UserInfo.Length != 0 ||
                !(next.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
                  next.Host.EndsWith(".githubusercontent.com", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("Redirecionamento HTTPS de download não autorizado.");
            if (hop == 5) throw new HttpRequestException("Redirecionamentos de download excedidos.");
            var redirected = new HttpRequestMessage(HttpMethod.Get, next);
            foreach (var header in request.Headers) redirected.Headers.TryAddWithoutValidation(header.Key, header.Value);
            if (!ReferenceEquals(request, initial)) request.Dispose();
            request = redirected;
        }
        if (!ReferenceEquals(request, initial)) request.Dispose();
        throw new HttpRequestException("Redirecionamento de download inválido.");
    }
}
