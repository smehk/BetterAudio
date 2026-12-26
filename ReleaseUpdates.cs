using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Velopack;
using Velopack.Sources;

namespace MixerCore;

internal static class Program
{
    [STAThread]
    public static void Main()
    {
        VelopackApp.Build().Run();
        var app = new App();
        app.InitializeComponent();
        app.Run();
    }
}

internal static class ReleaseUpdates
{
    const string Repo = "https://github.com/smehk/BetterAudio";
    static UpdateManager manager;
    static CancellationTokenSource active;
    static bool manual, restart;
    static readonly DispatcherTimer timer = new();
    public static event Action Changed;
    public static string Status { get; private set; } = "Recherche au démarrage puis toutes les 6 heures.";
    public static bool Ready { get; private set; }
    public static bool Enabled
    {
        get => App.Settings.AutomaticUpdates;
        set
        {
            App.Settings.AutomaticUpdates = value;
            if (value) _ = Check(false);
            else if (!manual && !Ready)
            {
                active?.Cancel();
                Report("Recherche automatique désactivée.");
            }
        }
    }

    static void Report(string message)
    {
        Status = message;
        Changed?.Invoke();
    }

    public static void Start(App app)
    {
        try
        {
            manager = new UpdateManager(new GithubSource(Repo, null, false));
            if (!manager.IsInstalled)
            {
                Report("Utilise la version installée pour recevoir les mises à jour.");
                return;
            }
            app.Exit += (_, _) =>
            {
                timer.Stop();
                active?.Cancel();
                if (!Ready) return;
                try { manager.WaitExitThenApplyUpdates(manager.UpdatePendingRestart, silent:true, restart:restart); }
                catch (Exception ex) { Trace.WriteLine(ex); }
            };
            timer.Interval = TimeSpan.FromSeconds(20);
            timer.Tick += (_, _) =>
            {
                timer.Interval = TimeSpan.FromHours(6);
                if (Enabled) _ = Check(false);
            };
            timer.Start();
            if (!Enabled) Report("Recherche automatique désactivée.");
        }
        catch (Exception ex)
        {
            Trace.WriteLine(ex);
            Report("Service de mise à jour indisponible.");
        }
    }

    public static void Manual()
    {
        if (Ready)
        {
            restart = true;
            System.Windows.Application.Current.Shutdown();
        }
        else _ = Check(true);
    }

    static async Task Check(bool requested)
    {
        if (active != null || Ready || manager == null || !manager.IsInstalled) return;
        manual = requested;
        using var operation = new CancellationTokenSource();
        active = operation;
        try
        {
            Report("Recherche en cours…");
            var update = await manager.CheckForUpdatesAsync();
            operation.Token.ThrowIfCancellationRequested();
            if (update == null)
            {
                Report($"À jour · dernière vérification à {DateTime.Now:HH:mm}");
                return;
            }
            var version = update.TargetFullRelease.Version;
            Report($"Téléchargement de la version {version}…");
            await manager.DownloadUpdatesAsync(update, null, operation.Token);
            Ready = manager.UpdatePendingRestart != null;
            Report(Ready ? $"Version {version} prête à installer à la fermeture." : "Téléchargement incomplet.");
        }
        catch (OperationCanceledException) when (operation.IsCancellationRequested)
        {
            Report("Recherche interrompue.");
        }
        catch (Exception ex)
        {
            Trace.WriteLine(ex);
            Report("Impossible de vérifier ou télécharger la mise à jour. Réessaie plus tard.");
        }
        finally { active = null; manual = false; }
    }
}
