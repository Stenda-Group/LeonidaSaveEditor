using System.Text.Json;

namespace LeonidaSaveEditor;

/// <summary>Réglages de l'application, gardés dans « Documents\Leonida Save Editor ».</summary>
internal sealed class AppSettings
{
    public string? Langue { get; set; }
    public List<string> Dossiers { get; set; } = [];

    public static string DossierApp =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Leonida Save Editor");

    /// <summary>Copies de sécurité faites avant chaque écriture.</summary>
    public static string DossierCopies => Path.Combine(DossierApp, "Backups");

    private static string Fichier => Path.Combine(DossierApp, "settings.json");

    public static AppSettings Charger()
    {
        try
        {
            if (File.Exists(Fichier))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Fichier)) ?? new();
        }
        catch (Exception) { /* réglages illisibles : on repart des défauts */ }
        return new();
    }

    public void Enregistrer()
    {
        Directory.CreateDirectory(DossierApp);
        File.WriteAllText(Fichier, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
