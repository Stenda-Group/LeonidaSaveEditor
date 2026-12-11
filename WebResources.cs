using System.Reflection;

namespace LeonidaSaveEditor;

/// <summary>
/// L'interface rangée dans l'exécutable : chaque fichier de wwwroot est une ressource
/// « www/&lt;chemin&gt; ». Rien n'est écrit à côté du .exe.
/// </summary>
internal static class WebResources
{
    private static readonly Assembly Moi = typeof(WebResources).Assembly;

    /// <summary>Names des ressources, rangés par chemin avec des « / » (MSBuild peut écrire des « \ »).</summary>
    private static readonly Lazy<Dictionary<string, string>> Index = new(() => Moi.GetManifestResourceNames()
        .Where(n => n.StartsWith("www/") || n.StartsWith("www\\"))
        .ToDictionary(n => n[4..].Replace('\\', '/'), n => n, StringComparer.OrdinalIgnoreCase));

    public static Stream? Ouvrir(string chemin)
    {
        chemin = chemin.Replace('\\', '/').TrimStart('/');
        if (chemin.Length == 0) chemin = "index.html";
        return Index.Value.TryGetValue(chemin, out var nom) ? Moi.GetManifestResourceStream(nom) : null;
    }

    public static string Type(string chemin) => Path.GetExtension(chemin).ToLowerInvariant() switch
    {
        ".html" => "text/html; charset=utf-8",
        ".css" => "text/css; charset=utf-8",
        ".js" => "text/javascript; charset=utf-8",
        ".json" => "application/json; charset=utf-8",
        ".tsv" or ".txt" => "text/plain; charset=utf-8",
        ".svg" => "image/svg+xml",
        ".png" => "image/png",
        ".jpg" or ".jpeg" => "image/jpeg",
        ".webp" => "image/webp",
        ".ico" => "image/x-icon",
        ".woff2" => "font/woff2",
        ".woff" => "font/woff",
        ".ttf" => "font/ttf",
        _ => "application/octet-stream"
    };
}
