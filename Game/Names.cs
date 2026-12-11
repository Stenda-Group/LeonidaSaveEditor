using System.Globalization;
using System.Reflection;

namespace LeonidaSaveEditor.Game;

/// <summary>
/// Names en clair des hachages de la sauvegarde, tirés de
/// NotHGM/gta6-hash-database (licence MIT, Names/LICENSE). Tout ce qui n'y est
/// pas reste affiché sous sa forme « $0x… ».
/// </summary>
internal static class Names
{
    private static readonly Lazy<Dictionary<uint, string>> _cles = new(() =>
    {
        var d = Charger("json_keys", 1);
        foreach (var (h, n) in Charger("sections", 1)) d.TryAdd(h, n);
        return d;
    });
    private static readonly Lazy<Dictionary<uint, string>> _bases = new(() => Charger("stat_bases", 1));
    private static readonly Lazy<Dictionary<uint, string>> _qualifs = new(() => Charger("stat_qualifiers", 1));
    private static readonly Lazy<Dictionary<uint, string>> _proprios = new(() => Charger("stat_owners", 1));
    private static readonly Lazy<Dictionary<uint, string>> _vehicules = new(() =>
    {
        // Marque + nom : « Vapid Ganado », comme dans le jeu.
        var noms = Charger("vehicles", 1);
        var marques = Charger("vehicles", 2);
        return noms.ToDictionary(kv => kv.Key, kv => marques.TryGetValue(kv.Key, out var m) ? m + " " + kv.Value : kv.Value);
    });
    private static readonly Lazy<Dictionary<uint, string>> _nomsObjets = new(() => Charger("items", 1));
    private static readonly Lazy<Dictionary<uint, string>> _specs = new(() => Charger("stat_qualifiers", 2));
    private static readonly Lazy<Dictionary<uint, string>> _objets = new(() => Charger("items", 2, 1));
    private static readonly Lazy<Dictionary<(uint, uint, uint), string>> _ecran = new(ChargerEcran);
    private static readonly Lazy<Dictionary<uint, string>> _places = new(() => Charger("slots", 1));
    private static readonly Lazy<Dictionary<string, uint>> _placesParNom = new(() => _places.Value.ToDictionary(kv => kv.Value, kv => kv.Key));
    /// <summary>Clés d'armes : « slotid_weaponkit_&lt;clé&gt;[_default] ».</summary>
    private static readonly Lazy<List<string>> _clesArmes = new(() => _places.Value.Values
        .Where(v => v.StartsWith("slotid_weaponkit_"))
        .Select(v => v["slotid_weaponkit_".Length..])
        .Select(v => v.EndsWith("_default") ? v[..^8] : v)
        .Distinct().ToList());

    /// <summary>« $0x1234abcd » → nom connu, sinon null.</summary>
    public static string? Cle(string? cle)
    {
        if (cle == null || !cle.StartsWith("$0x") || cle.Length != 11) return null;
        return uint.TryParse(cle.AsSpan(3), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var h)
            && _cles.Value.TryGetValue(h, out var n) ? n : null;
    }

    public static string? Base(uint h) => _bases.Value.GetValueOrDefault(h);
    public static string? Qualif(uint h) => _qualifs.Value.GetValueOrDefault(h);
    /// <summary>Nom que le jeu donne à un qualificatif de statistique (« Mutated Mottled Duck »).</summary>
    public static string? Libelle(uint h) => _specs.Value.GetValueOrDefault(h);
    /// <summary>Le hachage est-il celui d'un modèle de véhicule connu ?</summary>
    public static bool EstModele(uint h) => _vehicules.Value.ContainsKey(h);
    private static readonly Lazy<Dictionary<uint, string>> _marques = new(() => Charger("vehicles", 2));
    public static string? Marque(uint h) => _marques.Value.GetValueOrDefault(h);
    public static string? Proprio(uint h) => _proprios.Value.GetValueOrDefault(h);
    /// <summary>Modèle de véhicule : par son hachage de modèle ou de « &lt;modèle&gt;_base_spec ».</summary>
    public static string? Vehicule(uint h) =>
        _vehicules.Value.GetValueOrDefault(h) ?? Casse(_specs.Value.GetValueOrDefault(h))
        ?? (_qualifs.Value.GetValueOrDefault(h) is { } q && q.EndsWith("_base_spec") ? q[..^10].ToUpperInvariant() : null);
    /// <summary>« '70 VAPID GANADO » → « '70 Vapid Ganado » : même casse que les autres noms.</summary>
    public static string? Casse(string? s) =>
        s == null || s.Any(char.IsLower) ? s : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(s.ToLowerInvariant());
    public static string? Objet(uint h) => _objets.Value.GetValueOrDefault(h);
    /// <summary>Nom interne d'un objet (« ammo_pistol »), qui dit sa famille.</summary>
    public static string? NomObjet(uint h) => _nomsObjets.Value.GetValueOrDefault(h);
    /// <summary>Tous les objets connus : hachage → nom interne.</summary>
    public static IReadOnlyDictionary<uint, string> TousLesObjets => _nomsObjets.Value;
    /// <summary>Nom d'un emplacement d'inventaire (« slotid_weaponkit_pistol_military_default »).</summary>
    public static string? Place(uint h) => _places.Value.GetValueOrDefault(h);
    public static uint? SlotId(string nom) => _placesParNom.Value.TryGetValue(nom, out var h) ? h : null;
    public static IEnumerable<string> TousLesSlots => _places.Value.Values;
    public static IReadOnlyList<string> ClesArmes => _clesArmes.Value;
    public static string? Ecran(uint b, uint q, uint o) => _ecran.Value.GetValueOrDefault((b, q, o));

    private static Stream Ouvrir(string nom) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream($"Names.{nom}.tsv")
        ?? throw new FileNotFoundException("Table de noms absente : " + nom);

    /// <summary>Charge hachage → nom ; prend la première colonne non vide parmi celles données.</summary>
    private static Dictionary<uint, string> Charger(string nom, params int[] colonnes)
    {
        var d = new Dictionary<uint, string>();
        using var lecteur = new StreamReader(Ouvrir(nom));
        lecteur.ReadLine();
        string? ligne;
        while ((ligne = lecteur.ReadLine()) != null)
        {
            var c = ligne.Split('\t');
            if (!uint.TryParse(c[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var h)) continue;
            foreach (var i in colonnes)
                if (i < c.Length && c[i].Length > 0) { d.TryAdd(h, c[i]); break; }
        }
        return d;
    }

    private static Dictionary<(uint, uint, uint), string> ChargerEcran()
    {
        var d = new Dictionary<(uint, uint, uint), string>();
        using var lecteur = new StreamReader(Ouvrir("stat_screen_labels"));
        lecteur.ReadLine();
        string? ligne;
        while ((ligne = lecteur.ReadLine()) != null)
        {
            var c = ligne.Split('\t');
            if (c.Length < 4) continue;
            if (uint.TryParse(c[0], NumberStyles.HexNumber, null, out var b) &&
                uint.TryParse(c[1], NumberStyles.HexNumber, null, out var q) &&
                uint.TryParse(c[2], NumberStyles.HexNumber, null, out var o))
                d.TryAdd((b, q, o), c[3]);
        }
        return d;
    }
}
