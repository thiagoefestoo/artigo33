using System.ComponentModel;
using System.Diagnostics;
using static Artigo33.Launcher.Supervisor;
using System.Windows;
using System.Windows.Media;
using Artigo33.Distribution;
using Microsoft.Win32;
using static Artigo33.Launcher.DistributionClient;

namespace Artigo33.Launcher;

public partial class MainWindow : Window
{
    internal readonly TaskCompletionSource Rendered = new(TaskCreationOptions.RunContinuationsAsynchronously);
    static readonly string Settings = Path.Combine(Data, "folder.txt");
    bool restart;
    readonly CancellationTokenSource lifetime = new();
    CancellationTokenSource? operation;
    string root = Path.Combine(Data, "Games");
    Package? local;
    bool closing;

    public MainWindow() => InitializeComponent();

    async void Start(object sender, RoutedEventArgs e)
    {
        _ = MonitorServer(lifetime.Token);
        LauncherUpdate.Content = $"Launcher {Build}  ↻";
        LauncherUpdate.ToolTip = "Procurar atualização do launcher";
        try
        {
            if (File.Exists(Settings))
            {
                string folder = File.ReadAllText(Settings);
                if (Path.IsPathFullyQualified(folder) && !folder.StartsWith(@"\\"))
                    root = Path.GetFullPath(folder);
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        Buttons();
        await Rendered.Task;
        if (IsLoaded) await Run(ct => Check(ct, true));
    }

    async Task MonitorServer(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            bool online;
            try { online = await Online(ct); }
            catch (Exception) { online = false; }
            if (ct.IsCancellationRequested) break;
            Dot.Fill = online ? Brushes.MediumSpringGreen : Brushes.Coral;
            Server.Text = online ? "Servidor online" : "Servidor indisponível";
            try { await Task.Delay(TimeSpan.FromMinutes(2), ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    void Message(string title, string detail, double percent = 0)
    {
        Status.Text = title;
        Detail.Text = detail;
        Detail.ToolTip = detail;
        Rate.Text = "";
        Bar.Value = percent;
    }

    IProgress<Transfer> Progress(CancellationToken ct) => new Progress<Transfer>(value =>
    {
        if (operation == null || operation.Token != ct || ct.IsCancellationRequested) return;
        var stats = value.Total > 0 ? $"{value.Done / 1048576d:N1} de {value.Total / 1048576d:N1} MiB" : "Verificação SHA-256";
        Message(value.Label, stats, value.Percent);
        Rate.Text = (value.Speed > 0 ? $"{value.Speed / 1048576:N1} MiB/s   " : "") + $"{value.Percent:N0}%";
    });

    void Buttons()
    {
        bool idle = operation == null;
        Play.IsEnabled = Repair.IsEnabled = idle && local != null;
        Browse.IsEnabled = LauncherUpdate.IsEnabled = Sync.IsEnabled = idle;
        Cancel.Visibility = idle ? Visibility.Collapsed : Visibility.Visible;
    }

    async Task Run(Func<CancellationToken,Task> action)
    {
        if (operation != null) return;
        using var cancel = operation = new CancellationTokenSource();
        Buttons();
        try { await action(cancel.Token); }
        catch (OperationCanceledException)
        {
            Message(cancel.IsCancellationRequested ? "Operação cancelada" : "Tempo de conexão esgotado",
                "Tente novamente. Os arquivos já verificados serão reaproveitados.");
        }
        catch (Exception ex) { Message("Não foi possível concluir", ex.Message); }
        finally
        {
            operation = null;
            Buttons();
            if (closing) Close();
            else if (restart) Application.Current.Shutdown(Restart);
        }
    }

    async Task Check(CancellationToken ct, bool startup = false)
    {
        local = null;
        LocationText.ToolTip = LocationText.Text = root;
        VersionLabel.Text = "Sem instalação verificada";
        Sync.Content = "Instalar";
        try { local = await Task.Run(() => Installed(root, "game"), ct); }
        catch (Exception ex) when (ex is InvalidDataException or System.Text.Json.JsonException or
            System.Security.Cryptography.CryptographicException or FormatException)
        {
            var previous = Installed(root, "game", "previous");
            if (previous == null) throw;
            var progress = Progress(ct);
            await Task.Run(() => ValidateGame(root, previous.Info, progress, ct), ct);
            WriteSlot(root, previous, "signed");
            local = previous;
        }
        if (local != null)
        {
            VersionLabel.Text = "Versão instalada   " + local.Info.Version;
            Sync.Content = "Verificar atualização";
        }
        if (Origin.Length == 0)
        {
            Message("Distribuição pendente", "Configure o endereço HTTPS e a chave pública antes de distribuir o launcher.");
            return;
        }
        string? warning = null;
        if (startup)
        {
            try { await PrepareLauncher(ct); }
            catch (Exception ex) when (!ct.IsCancellationRequested) { warning = ex.Message; }
            if (restart) return;
        }
        Message("Consultando versões", "Buscando manifesto assinado");
        var latest = await Fetch("game", ct);
        if (Rejected(root, latest.Info))
        {
            Message("Atualização suspensa", "A versão falhou ao iniciar. Aguarde uma versão superior.");
            return;
        }
        if (local == null || Version.Parse(latest.Info.Version) > Version.Parse(local.Info.Version))
            await SyncGame(false, ct, latest);
        else Message("Jogo instalado", "Os arquivos serão verificados antes de jogar.", 100);
        if (warning != null) Message("Launcher mantido na versão atual", warning);
    }

    async void Choose(object sender, RoutedEventArgs e)
    {
        var picker = new OpenFolderDialog { Title = "Pasta de instalação do Artigo33", Multiselect = false };
        if (Directory.Exists(root)) picker.InitialDirectory = root;
        if (picker.ShowDialog(this) != true) return;
        await Run(async ct =>
        {
            var folder = Path.GetFullPath(picker.FolderName);
            if (folder.StartsWith(@"\\") || folder == Path.GetPathRoot(folder))
                throw new IOException("Escolha uma subpasta local.");
            Release.NoLinks(folder);
            Directory.CreateDirectory(Data);
            string pending = Settings + "." + Guid.NewGuid().ToString("N");
            try
            {
                await File.WriteAllTextAsync(pending, folder, ct);
                File.Move(pending, Settings, true);
            }
            finally { File.Delete(pending); }
            root = folder;
            await Check(ct);
        });
    }

    async void UpdateGame(object sender, RoutedEventArgs e) => await Run(ct => SyncGame(false, ct));
    async void RepairGame(object sender, RoutedEventArgs e) => await Run(ct => SyncGame(true, ct));

    async Task SyncGame(bool repair, CancellationToken ct, Package? fetched = null)
    {
        EnsureStopped();
        Message(repair ? "Preparando reparação" : "Buscando versão", "Validando assinatura");
        var package = repair ? local! : fetched ?? await Fetch("game", ct);
        if (!repair && Rejected(root, package.Info))
            throw new InvalidOperationException("Versão suspensa após falha de inicialização.");
        var progress = Progress(ct);
        await Task.Run(() => Install(root, package, progress, ct), ct);
        local = package;
        Sync.Content = "Verificar atualização";
        VersionLabel.Text = "Versão instalada   " + package.Info.Version;
        Message("Pronto para jogar", repair ? "Arquivos verificados e reparados." : "Instalação verificada.", 100);
    }

    static void EnsureStopped()
    {
        var games = Process.GetProcessesByName("Artigo33");
        foreach (var game in games) game.Dispose();
        if (games.Length != 0) throw new InvalidOperationException("Feche o Artigo33 antes de continuar.");
    }

    async void PlayGame(object sender, RoutedEventArgs e) => await Run(async ct =>
    {
        EnsureStopped();
        Message("Verificando jogo", "Conferindo assinatura e arquivos");
        var progress = Progress(ct);
        bool trial = Installed(root, "game", "trial")?.Info.Version == local!.Info.Version;
        try
        {
            var path = await Task.Run(() => ForPlay(root, progress, ct), ct);
            ct.ThrowIfCancellationRequested();
            using var game = Process.Start(new ProcessStartInfo(path)
                { WorkingDirectory = Path.GetDirectoryName(path)!, UseShellExecute = false })
                ?? throw new IOException("O Windows não iniciou o jogo.");
            if (trial)
            {
                Message("Iniciando nova versão", "Aguardando a inicialização do jogo.");
                var exit = game.WaitForExitAsync(ct);
                await Task.WhenAny(exit, Task.Delay(15000, ct));
                ct.ThrowIfCancellationRequested();
                if (game.HasExited && game.ExitCode != 0)
                    throw new InvalidOperationException("O jogo encerrou com erro durante a inicialização.");
                File.Delete(Path.Combine(root, "game.trial.json"));
            }
            Message("Jogo iniciado", "O login é feito dentro do Artigo33.", 100);
        }
        catch (Exception failure) when (trial && !ct.IsCancellationRequested)
        {
            var previous = Installed(root, "game", "previous");
            if (previous == null || previous.Info.Version == local.Info.Version) throw;
            await Task.Run(() => ValidateGame(root, previous.Info, progress, ct), ct);
            WriteSlot(root, local, "rejected");
            WriteSlot(root, previous, "signed");
            local = previous;
            VersionLabel.Text = "Versão restaurada   " + previous.Info.Version;
            Message("Versão anterior restaurada", failure.Message);
        }
    });

    async void SelfUpdate(object sender, RoutedEventArgs e) => await Run(PrepareLauncher);

    async Task PrepareLauncher(CancellationToken ct)
    {
        Message("Verificando launcher", "Canal stable   •   " + Build);
        var package = await Fetch("launcher", ct);
        if (Version.Parse(package.Info.Version) <= Build)
        {
            Message("Launcher atualizado", "Versão   " + Build, 100);
            return;
        }
        if (Rejected(Updates, package.Info))
            throw new InvalidOperationException("Esta versão falhou ao iniciar. Aguarde a próxima publicação.");
        var progress = Progress(ct);
        await Task.Run(() => Install(Updates, package, progress, ct), ct);
        restart = true;
    }

    void Stop(object sender, RoutedEventArgs e) => operation?.Cancel();

    void ClosingWindow(object? sender, CancelEventArgs e)
    {
        lifetime.Cancel();
        if (operation == null) return;
        closing = e.Cancel = true;
        operation.Cancel();
    }
}
