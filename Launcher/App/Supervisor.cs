using System.Diagnostics;
using System.Reflection;
using Artigo33.Distribution;
using static Artigo33.Launcher.DistributionClient;

namespace Artigo33.Launcher;

// The installed entry point stays in place. Only versioned, signed payloads can supersede it.
internal static class Supervisor
{
    internal static readonly string Data = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "Artigo33", "Launcher");
    internal static readonly string Updates = Path.Combine(Data, "Updates");
    internal static readonly Version Build = Version.Parse(Assembly.GetExecutingAssembly().GetName().Version!.ToString(3));
    internal const int Restart = 33;

    static Package? Read(string slot)
    {
        try { return Installed(Updates, "launcher", slot); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or ArgumentException or
            System.Security.Cryptography.CryptographicException or System.Text.Json.JsonException or FormatException)
        { return null; }
    }

    static string? Resolve(Package? package)
    {
        if (package == null || Version.Parse(package.Info.Version) <= Build) return null;
        string dir = Folder(Updates, package.Info);
        string exe = Path.Combine(dir, Release.Launcher);
        Release.NoLinks(exe);
        if (!File.Exists(exe) || Directory.EnumerateFileSystemEntries(dir).Count() != 1 ||
            !Release.Matches(exe, package.Info.Files.Single(), default).GetAwaiter().GetResult()) return null;
        return exe;
    }

    internal static void Run()
    {
        var seed = Environment.ProcessPath ?? throw new InvalidOperationException("Executável indisponível.");
        while (true)
        {
            var active = Read("signed");
            var pending = Read("pending");
            var previous = Read("previous");
            var rejected = Read("rejected")?.Info.Version;
            string pendingFile = Path.Combine(Updates, "launcher.pending.json");
            bool restart = false;
            foreach (var item in new[] { pending, active, previous, null })
            {
                string path = seed;
                if (item != null)
                {
                    if (item.Info.Version == rejected || (ReferenceEquals(item, pending) && active != null &&
                        Version.Parse(item.Info.Version) <= Version.Parse(active.Info.Version))) continue;
                    var candidate = Resolve(item);
                    if (candidate == null) continue;
                    path = candidate;
                }

                string signal = @"Local\Artigo33.Ready." + Guid.NewGuid().ToString("N");
                using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, signal);
                var start = new ProcessStartInfo(path)
                {
                    UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(path)!,
                    ArgumentList = { "--ui", signal }
                };
                using var child = new Process { StartInfo = start };
                bool launched;
                try { launched = child.Start(); }
                catch (System.ComponentModel.Win32Exception) when (item != null) { launched = false; }
                var timer = Stopwatch.StartNew();
                while (launched && !child.HasExited && timer.Elapsed < TimeSpan.FromSeconds(60) &&
                    !ready.WaitOne(100)) { }
                if (!launched || !ready.WaitOne(0))
                {
                    if (launched && !child.HasExited)
                    {
                        child.Kill();
                        child.WaitForExit();
                    }
                    if (item == null) throw new InvalidOperationException("Não foi possível iniciar o launcher instalado.");
                    WriteSlot(Updates, item, "rejected");
                    continue;
                }

                if (ReferenceEquals(item, pending) && item != null)
                {
                    Activate(Updates, item);
                    File.Delete(pendingFile);
                }
                else if (item != null && !ReferenceEquals(item, active))
                    WriteSlot(Updates, item, "signed");

                child.WaitForExit();
                if (item != null && child.ExitCode != 0 && child.ExitCode != Restart &&
                    timer.Elapsed < TimeSpan.FromSeconds(20))
                {
                    WriteSlot(Updates, item, "rejected");
                    continue;
                }
                restart = child.ExitCode == Restart;
                break;
            }
            if (!restart) return;
        }
    }
}
