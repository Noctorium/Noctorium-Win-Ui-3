// The window: a loading page while the engine starts, then the player's page the engine serves. Links out go to the
// browser. Closing the window leaves Noctorium in the tray, playing, unless that is turned off; quitting from the tray,
// or closing with it off, stops the engine.

using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Microsoft.UI.Xaml;
using Microsoft.Web.WebView2.Core;

namespace Noctorium.WinUI;

public sealed partial class MainWindow : Window
{
    /// <summary>The app's own pages (the loading page and its picture), served from Assets under this name.</summary>
    private const string OwnHost = "noctorium.winui";
    private const string LoadingPage = $"https://{OwnHost}/loading.html";

    private Engine? engine;
    private string? problem;
    private readonly Tray tray;
    private readonly MediaControls media = new();
    private bool quitting;

    public MainWindow()
    {
        InitializeComponent();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1280, 820));
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "noctorium.ico"));
        // A black title bar over the black player, whatever the system's own colours.
        var bar = AppWindow.TitleBar;
        bar.BackgroundColor = bar.InactiveBackgroundColor = bar.ButtonBackgroundColor = bar.ButtonInactiveBackgroundColor = Microsoft.UI.Colors.Black;
        bar.ForegroundColor = bar.ButtonForegroundColor = Microsoft.UI.Colors.White;
        bar.InactiveForegroundColor = bar.ButtonInactiveForegroundColor = Microsoft.UI.Colors.Gray;

        tray = new Tray(ShowWindow, Command, Quit);
        media.Pressed += (command) => DispatcherQueue.TryEnqueue(() => Command(command));
        AppWindow.Closing += (_, e) =>
        {
            if (quitting || !Startup.CloseToTray) return;
            e.Cancel = true;
            AppWindow.Hide();
        };
        Closed += (_, _) =>
        {
            StopEngine();
            media.Dispose();
            tray.Dispose();
        };
        Start();
        _ = OpenAsync();
    }

    /// <summary>Brings the window back from the tray, or to the front.</summary>
    public void ShowWindow()
    {
        AppWindow.Show();
        Activate();
        // The page has the shortcuts, and a window that was hidden comes back without the keyboard in it.
        View.Focus(FocusState.Programmatic);
    }

    private void Quit()
    {
        quitting = true;
        Close();
    }

    /// <summary>One of the engine's commands, sent down the page's own connection: toggle, next, previous, stop.</summary>
    private void Command(string type) =>
        _ = View.CoreWebView2?.ExecuteScriptAsync($"window.__noctoriumCommand && window.__noctoriumCommand({JsonSerializer.Serialize(type)})");

    private async System.Threading.Tasks.Task OpenAsync()
    {
        // Its own folder for the web view's data: beside the program is not always somewhere it may write.
        var data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Noctorium WinUI", "WebView2");
        // Sound may start without a click on the page: the media keys, the tray and Windows' own controls play too.
        // And the web view's own media controls are off: the app's (MediaControls) stand for Noctorium wherever the
        // sound comes from, and both at once would be Noctorium twice in Windows' list.
        var options = new CoreWebView2EnvironmentOptions
        {
            AdditionalBrowserArguments = "--autoplay-policy=no-user-gesture-required --disable-features=HardwareMediaKeyHandling",
        };
        var environment = await CoreWebView2Environment.CreateWithOptionsAsync(null, data, options);
        await View.EnsureCoreWebView2Async(environment);
        var web = View.CoreWebView2;
        web.SetVirtualHostNameToFolderMapping(OwnHost, Path.Combine(AppContext.BaseDirectory, "Assets"), CoreWebView2HostResourceAccessKind.Allow);
        await web.AddScriptToExecuteOnDocumentCreatedAsync(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Assets", "bridge.js")));
        // The engine's page and this app's own loading page stay in the window; every other page opens in the browser.
        web.NavigationStarting += (_, e) =>
        {
            if (Ours(e.Uri)) return;
            e.Cancel = true;
            OpenInBrowser(e.Uri);
        };
        web.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            OpenInBrowser(e.Uri);
        };
        web.WebMessageReceived += (_, e) =>
        {
            if (!Ours(e.Source)) return;
            var text = e.TryGetWebMessageAsString();
            if (text == "retry") Start();
            else if (text?.StartsWith("icon:", StringComparison.Ordinal) == true) SetIcon(text[5..]);
            else if (text?.StartsWith('{') == true) Playing(text);
        };
        // The page's title starts with "Mini · " while its mini player is on: the window goes small and on top.
        web.DocumentTitleChanged += (_, _) => Mini(web.DocumentTitle.StartsWith(MiniMark, StringComparison.Ordinal));
        // The engine may be ready already; if not, Start shows its page when it is.
        if (engine is { } running) web.Navigate(running.Address);
        else Show(problem ?? "");
    }

    /// <summary>The App icon setting's picture, CLASSIC or the new one, on the window and in the tray.</summary>
    private void SetIcon(string style)
    {
        var file = Path.Combine(AppContext.BaseDirectory, "Assets", style == "CLASSIC" ? "noctorium-classic.ico" : "noctorium.ico");
        AppWindow.SetIcon(file);
        tray.SetIcon(file);
    }

    /// <summary>What the page heard is playing, for Windows' media controls and the tray.</summary>
    private void Playing(string json)
    {
        try
        {
            using var message = JsonDocument.Parse(json);
            if (!message.RootElement.TryGetProperty("playback", out var playback)) return;
            string? Text(string name) => playback.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            var title = Text("title");
            var artwork = Text("artwork") is { } art && engine is { } running && Uri.TryCreate(new Uri(running.Address), art, out var resolved) ? resolved : null;
            media.Show(Text("status"), title, Text("artist"), Text("album"), artwork);
            tray.Playing(title, Text("artist"));
        }
        catch (JsonException) { }
    }

    private const string MiniMark = "Mini · ";
    private bool mini;
    private Windows.Graphics.RectInt32 fullPlace;

    /// <summary>The mini player: small and above every window, or back to where and how big the window was.</summary>
    private void Mini(bool on)
    {
        if (on == mini || AppWindow.Presenter is not Microsoft.UI.Windowing.OverlappedPresenter presenter) return;
        mini = on;
        presenter.IsAlwaysOnTop = on;
        if (on)
        {
            fullPlace = new(AppWindow.Position.X, AppWindow.Position.Y, AppWindow.Size.Width, AppWindow.Size.Height);
            var scale = Content?.XamlRoot?.RasterizationScale ?? 1.0;
            AppWindow.Resize(new Windows.Graphics.SizeInt32((int)(380 * scale), (int)(190 * scale)));
        }
        else
        {
            AppWindow.MoveAndResize(fullPlace);
        }
    }

    private static bool Ours(string address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri)
        && (uri.Host is "127.0.0.1" or OwnHost || uri.Scheme is "about" or "data");

    private static void OpenInBrowser(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme is not ("http" or "https")) return;
        try { Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true }); } catch (Exception) { }
    }

    /// <summary>Starts the engine and shows its page, or why not.</summary>
    private async void Start()
    {
        StopEngine();
        problem = null;
        var launcher = Engine.Find(AppContext.BaseDirectory, Environment.GetEnvironmentVariable("NOCTORIUM_CLI"));
        try
        {
            var running = await Engine.StartAsync(launcher, TimeSpan.FromSeconds(180));
            engine = running;
            running.Stopped += () => DispatcherQueue.TryEnqueue(() =>
            {
                if (engine != running) return;
                engine = null;
                media.Show(null, null, null, null, null);
                tray.Playing(null, null);
                Show("Noctorium's engine stopped.");
            });
            View.CoreWebView2?.Navigate(running.Address);
        }
        catch (EngineException why)
        {
            Show(why.Message);
        }
    }

    /// <summary>The loading page, saying what went wrong (nothing, while it starts), with its "Try again".</summary>
    private void Show(string words)
    {
        problem = words.Length == 0 ? null : words;
        if (View.CoreWebView2 is not { } web) return;
        var script = problem is null ? null : $"window.problem && window.problem({JsonSerializer.Serialize(problem)})";
        if (web.Source == LoadingPage)
        {
            if (script is not null) _ = web.ExecuteScriptAsync(script);
            return;
        }
        void Say(CoreWebView2 sender, CoreWebView2NavigationCompletedEventArgs args)
        {
            sender.NavigationCompleted -= Say;
            if (script is not null) _ = sender.ExecuteScriptAsync(script);
        }
        web.NavigationCompleted += Say;
        web.Navigate(LoadingPage);
    }

    private void StopEngine()
    {
        var running = engine;
        engine = null;
        running?.Stop(TimeSpan.FromSeconds(5));
    }
}
