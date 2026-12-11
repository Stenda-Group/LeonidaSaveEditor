using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Game;

/// <summary>
/// Véhicules enregistrés (bloc « Vehicles »). Chaque véhicule est un bloc
/// binaire ($0x08ccb621.$data) protégé par un CRC-32 (« crc ») ; le modèle est
/// l'identifiant de spécification à l'octet 16, la plaque est écrite en clair.
/// Seule la plaque se modifie : changer de modèle laisserait derrière lui les
/// pièces de l'ancien (inventaire « vmod_&lt;modèle&gt; ») et, pour un véhicule
/// suivi, un nom de modèle 64 bits qu'on ne sait pas recalculer.
/// </summary>
internal static partial class Vehicles
{
    private const string Bloc = "$0x7e56d644", Liste = "$0x74b31be3", Donnees = "$0x08ccb621",
        Crc = "$0x5405a4f4", Cle = "$0x1b60404d", Suivi = "$0x39f9d084", CleSuivie = "$0x044dcf59";

    [GeneratedRegex("(?<![A-Z0-9 ])([A-Z0-9 ]{8})(?![A-Z0-9 ])")]
    private static partial Regex PlaqueRegex();

    [GeneratedRegex("^[A-Z0-9 ]{1,8}$")]
    public static partial Regex PlaqueValide();

    private static JsonTreeNode? Enregistrements(JsonTree doc, Dictionary<string, JsonTreeNode>? code = null)
    {
        code ??= SaveReader.Blocs(doc, "CodeSaveBlocks");
        return code.TryGetValue(Bloc, out var b) ? b[Liste] : null;
    }

    public static List<GameVehicle> Lire(JsonTree doc, Dictionary<string, JsonTreeNode>? code = null)
    {
        var r = new List<GameVehicle>();
        var liste = Enregistrements(doc, code);
        if (liste?.Enfants == null) return r;

        // Les véhicules « suivis » (volés, laissés quelque part) sont repris par ScriptVehicleTracking.
        var suivis = SaveReader.Blocs(doc, "ScriptSaveBlocks").TryGetValue(Suivi, out var s)
            ? doc.Tous().Where(n => n.Cle == CleSuivie && EstDans(n, s)).Select(n => doc.Entier(n)).ToHashSet()
            : [];

        for (int i = 0; i < liste.Enfants.Count; i++)
        {
            var rec = liste.Enfants[i];
            var octets = Octets(doc, rec);
            if (octets == null || octets.Length < 24) { r.Add(new(i, 0, "?", "", -1, false)); continue; }
            uint modele = BitConverter.ToUInt32(octets, 16);
            var texte = Encoding.Latin1.GetString(octets);
            var plaques = PlaqueRegex().Matches(texte).Where(m => m.Value.Any(char.IsAsciiLetterUpper)).ToList();
            var nom = Names.Vehicule(modele) ?? "0x" + modele.ToString("x8", CultureInfo.InvariantCulture);
            bool perso = !suivis.Contains(doc.Entier(rec[Cle]));
            r.Add(plaques.Count == 1
                ? new(i, modele, nom, plaques[0].Value.Trim(), plaques[0].Index, perso)
                : new(i, modele, nom, "", -1, perso));
        }
        return r;
    }

    private static bool EstDans(JsonTreeNode n, JsonTreeNode parent)
    {
        for (var x = n; x != null; x = x.Parent) if (x == parent) return true;
        return false;
    }

    private static byte[]? Octets(JsonTree doc, JsonTreeNode rec)
    {
        var d = rec[Donnees]?["$data"];
        if (d?.Enfants == null) return null;
        var o = new byte[d.Enfants.Count];
        for (int i = 0; i < o.Length; i++)
        {
            var v = doc.Entier(d.Enfants[i]);
            if (v is not (>= 0 and <= 255)) return null;
            o[i] = (byte)v;
        }
        return o;
    }

    /// <summary>Change la plaque d'un véhicule (8 caractères au plus, A-Z, 0-9, espace) et recalcule son CRC.</summary>
    public static void ModifierPlaque(JsonTree doc, int index, string plaque)
    {
        plaque = plaque.Trim().ToUpperInvariant();
        if (!PlaqueValide().IsMatch(plaque)) throw new FormatException("plaque_invalide");
        var v = Lire(doc).ElementAtOrDefault(index) ?? throw new ArgumentException("vehicule_inconnu");
        if (v.PositionPlaque < 0) throw new InvalidOperationException("sans_plaque");

        var rec = Enregistrements(doc)!.Enfants![index];
        var d = rec[Donnees]!["$data"]!;
        var octets = Octets(doc, rec)!;
        // Même largeur que l'original : la plaque est centrée sur 8 caractères, comme dans le jeu.
        int marge = (8 - plaque.Length) / 2;
        var neuf = Encoding.ASCII.GetBytes(plaque.PadLeft(plaque.Length + marge).PadRight(8));
        for (int i = 0; i < 8; i++)
        {
            int p = v.PositionPlaque + i;
            if (octets[p] == neuf[i]) continue;
            octets[p] = neuf[i];
            doc.Modifier(d.Enfants![p], neuf[i].ToString(CultureInfo.InvariantCulture));
        }
        var crc = rec[Crc] ?? throw new FormatException("Véhicule sans CRC.");
        doc.Modifier(crc, Crc32(octets).ToString(CultureInfo.InvariantCulture));
    }

    private static readonly uint[] Table = Enumerable.Range(0, 256).Select(i =>
    {
        uint c = (uint)i;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    public static uint Crc32(ReadOnlySpan<byte> octets)
    {
        uint c = 0xFFFFFFFF;
        foreach (var b in octets) c = Table[(c ^ b) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFF;
    }
}
