using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace LeonidaSaveEditor;

/// <summary>
/// Fenêtre unique : un WebView2 qui affiche l'interface (wwwroot) et lui relaie
/// les demandes vers le <see cref="Bridge"/>. Les messages vont par paires :
/// { id, action, … } de la page, { id, ok, donnees | code, detail } en retour.
/// </summary>
internal sealed class MainWindow : Form
{
    private readonly WebView2 _vue = new() { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.FromArgb(18, 12, 28) };
    private readonly Bridge _pont = new();
    private readonly SemaphoreSlim _file = new(1, 1);

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = null };

    public MainWindow(string? fichier = null, bool demo = false)
    {
        _pont.FichierDepart = fichier;
        _pont.Demo = demo;
        Text = "Leonida Save Editor";
        BackColor = Color.FromArgb(18, 12, 28);
        MinimumSize = new Size(1000, 680);
        Size = new Size(1360, 860);
        StartPosition = FormStartPosition.CenterScreen;
        using (var icone = WebResources.Ouvrir("img/icon.ico")) if (icone != null) Icon = new Icon(icone);
        Controls.Add(_vue);

        _pont.ChoisirDossier = () => SurInterface(() =>
        {
            using var d = new FolderBrowserDialog { ShowNewFolderButton = false, UseDescriptionForTitle = true, Description = "Leonida Save Editor" };
            return d.ShowDialog(this) == DialogResult.OK ? d.SelectedPath : null;
        });
        _pont.ChoisirFichier = () => SurInterface(() =>
        {
            using var d = new OpenFileDialog { Filter = "Save Game Data|*.*", CheckFileExists = true, Title = "Leonida Save Editor" };
            return d.ShowDialog(this) == DialogResult.OK ? d.FileName : null;
        });
        _pont.ChoisirExport = nom => SurInterface(() =>
        {
            using var d = new SaveFileDialog { FileName = nom, Filter = "JSON|*.json", Title = "Leonida Save Editor" };
            return d.ShowDialog(this) == DialogResult.OK ? d.FileName : null;
        });

        Load += async (_, _) => await Demarrer();
    }

    private T SurInterface<T>(Func<T> f) => InvokeRequired ? (T)Invoke(f) : f();

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Barre de titre sombre (Windows 10 20H1 et plus).
        int oui = 1;
        DwmSetWindowAttribute(Handle, 20, ref oui, sizeof(int));
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int valeur, int taille);

    private async Task Demarrer()
    {
        try
        {
            var donnees = Path.Combine(AppSettings.DossierApp, "WebView2");
            var env = await CoreWebView2Environment.CreateAsync(null, donnees);
            await _vue.EnsureCoreWebView2Async(env);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                "Microsoft Edge WebView2 Runtime est nécessaire : https://go.microsoft.com/fwlink/p/?LinkId=2124703\n\n" + ex.Message,
                "Leonida Save Editor", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
            return;
        }

        var cw = _vue.CoreWebView2;
        // L'interface est rangée dans l'exécutable (ressources « www/… ») et servie de là.
        cw.AddWebResourceRequestedFilter("https://leonida.app/*", CoreWebView2WebResourceContext.All);
        cw.WebResourceRequested += (_, e) =>
        {
            var chemin = Uri.UnescapeDataString(new Uri(e.Request.Uri).AbsolutePath.TrimStart('/'));
            var flux = WebResources.Ouvrir(chemin);
            e.Response = flux == null
                ? cw.Environment.CreateWebResourceResponse(null, 404, "Not Found", "")
                : cw.Environment.CreateWebResourceResponse(flux, 200, "OK",
                    $"Content-Type: {WebResources.Type(chemin)}\r\nCache-Control: no-store");
        };
        cw.Settings.AreDefaultContextMenusEnabled = false;
        cw.Settings.IsStatusBarEnabled = false;
        cw.Settings.IsZoomControlEnabled = false;
#if !DEBUG
        cw.Settings.AreDevToolsEnabled = false;
        cw.Settings.AreBrowserAcceleratorKeysEnabled = false;
#endif
        cw.WebMessageReceived += Recevoir;
        // Toute navigation hors de l'application s'ouvre dans le navigateur du système.
        cw.NewWindowRequested += (_, e) => { e.Handled = true; OuvrirExterne(e.Uri); };
        cw.NavigationStarting += (_, e) =>
        {
            if (!e.Uri.StartsWith("https://leonida.app/", StringComparison.OrdinalIgnoreCase))
            {
                e.Cancel = true;
                OuvrirExterne(e.Uri);
            }
        };
        cw.Navigate("https://leonida.app/index.html");
    }

    private static void OuvrirExterne(string uri)
    {
        if (uri.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri) { UseShellExecute = true });
    }

    private async void Recevoir(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        JsonObject? m;
        try { m = JsonNode.Parse(e.WebMessageAsJson) as JsonObject; }
        catch (JsonException) { return; }
        if (m == null) return;
        var id = long.TryParse(m["rid"]?.ToJsonString(), out var rid) ? rid : 0;
        var action = m["action"]?.GetValue<string>() ?? "";

        // Fichier glissé sur la page : WebView2 donne son chemin réel.
        if (action == "deposer")
        {
            var fichier = e.AdditionalObjects?.OfType<CoreWebView2File>().FirstOrDefault();
            if (fichier == null) { Repondre(id, null, new BridgeError("fichier_illisible")); return; }
            m["action"] = action = "ouvrir";
            m["chemin"] = fichier.Path;
        }

        await _file.WaitAsync();
        try
        {
            var resultat = await Task.Run(() => _pont.Traiter(action, m));
            Repondre(id, resultat, null);
        }
        catch (BridgeError ex) { Repondre(id, null, ex); }
        catch (Exception ex) { Repondre(id, null, new BridgeError("erreur_inattendue", ex.GetType().Name + " : " + ex.Message)); }
        finally { _file.Release(); }
    }

    private void Repondre(long id, object? donnees, BridgeError? erreur)
    {
        string json = erreur == null
            ? JsonSerializer.Serialize(new { rid = id, ok = true, donnees }, Json)
            : JsonSerializer.Serialize(new { rid = id, ok = false, code = erreur.Code, detail = erreur.Detail }, Json);
        if (InvokeRequired) BeginInvoke(() => _vue.CoreWebView2?.PostWebMessageAsJson(json));
        else _vue.CoreWebView2?.PostWebMessageAsJson(json);
    }
}
