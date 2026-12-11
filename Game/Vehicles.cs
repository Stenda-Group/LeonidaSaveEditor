using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Game;

/// <summary>
/// Véhicules enregistrés (bloc « Vehicles »). Chaque véhicule est un bloc
/// binaire ($0x08ccb621.$data) protégé par un CRC-32 (« crc ») ; le modèle est
/// l'identifiant de spécification à l'octet 16, la plaque est écrite en clair.
/// On ne fabrique aucun enregistrement : remplacer le véhicule personnel recopie
/// celui d'un autre véhicule de la sauvegarde, tel que le jeu l'a écrit.
/// </summary>
internal static partial class Vehicles
{
    private const string Bloc = "$0x7e56d644", Liste = "$0x74b31be3", Donnees = "$0x08ccb621",
        Crc = "$0x5405a4f4", Cle = "$0x1b60404d", Suivi = "$0x39f9d084", CleSuivie = "$0x044dcf59",
        // Suivi des scripts : liste des véhicules personnels sortis, par numéro de série.
        Pistage = "$0x45a134ec", Personnels = "$0x0e889caa", Serie = "$0xfc9de891",
        // Liste des véhicules de l'inventaire : série, clé de l'enregistrement, objet (vehiclespec_…_item).
        ListeVeh = "$0x6ebbccb1", ColSerie = "$0x851442d9", ColCle = "$0xd65b1f97", ColObjet = "$0xbe8e255c";

    private static uint? U32(long? v) => v is { } x ? unchecked((uint)x) : null;

    /// <summary>
    /// Véhicules personnels sortis : le jeu les nomme par série dans son suivi, et la ligne
    /// d'inventaire de cette série donne la clé de l'enregistrement et l'objet du modèle.
    /// </summary>
    private static List<(uint Cle, JsonTreeNode Objet)> Actifs(JsonTree doc)
    {
        var r = new List<(uint, JsonTreeNode)>();
        if (!SaveReader.Blocs(doc, "ScriptSaveBlocks").TryGetValue(Suivi, out var s)) return r;
        var series = (s[Pistage]?[Personnels]?.Enfants ?? []).Select(e => U32(doc.Entier(e[Serie]))).Where(v => v is not (null or 0)).ToHashSet();
        foreach (var liste in doc.Chercher(ListeVeh))
        {
            var se = liste[ColSerie]?.Colonne?.Enfants;
            var cl = liste[ColCle]?.Colonne?.Enfants;
            var ob = liste[ColObjet]?.Colonne?.Enfants;
            if (se == null || cl == null || ob == null || se.Count != cl.Count || se.Count != ob.Count) continue;
            for (int k = 0; k < se.Count; k++)
                if (series.Contains(U32(doc.Entier(se[k]))) && U32(doc.Entier(cl[k])) is { } c) r.Add((c, ob[k]));
        }
        return r;
    }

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

        var actifs = Actifs(doc).Select(a => a.Cle).ToHashSet();
        for (int i = 0; i < liste.Enfants.Count; i++)
        {
            var rec = liste.Enfants[i];
            bool actif = U32(doc.Entier(rec[Cle])) is { } k && actifs.Contains(k);
            var octets = Octets(doc, rec);
            if (octets == null || octets.Length < 24) { r.Add(new(i, 0, "?", "", -1, false)); continue; }
            uint modele = BitConverter.ToUInt32(octets, 16);
            var texte = Encoding.Latin1.GetString(octets);
            var plaques = PlaqueRegex().Matches(texte).Where(m => m.Value.Any(char.IsAsciiLetterUpper)).ToList();
            var nom = Names.Vehicule(modele) ?? "0x" + modele.ToString("x8", CultureInfo.InvariantCulture);
            bool perso = !suivis.Contains(doc.Entier(rec[Cle]));
            r.Add(plaques.Count == 1
                ? new(i, modele, nom, plaques[0].Value.Trim(), plaques[0].Index, perso, actif)
                : new(i, modele, nom, "", -1, perso, actif));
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
        // Essai en jeu (11/12/2026) : un véhicule sorti dans le monde reprend sa plaque à la sauvegarde suivante.
        if (!PlaqueModifiable(v)) throw new InvalidOperationException("plaque_monde");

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

    /// <summary>Seul un véhicule rangé garde une plaque changée : le personnel sorti et les véhicules laissés en ville la reprennent.</summary>
    public static bool PlaqueModifiable(GameVehicle v) => v.PositionPlaque >= 0 && v.Personnel && !v.Actif;

    /// <summary>Peut remplacer le véhicule personnel : un autre véhicule à plaque (un véhicule de route).</summary>
    // shortcut: « a une plaque » tient lieu de « véhicule de route » (le jet-ski n'en a pas) ; une vraie liste des classes le remplacerait.
    public static bool PeutRemplacer(GameVehicle v) => !v.Actif && v.PositionPlaque >= 0;

    /// <summary>
    /// Remplace le véhicule personnel sorti par un autre véhicule de la sauvegarde : l'enregistrement
    /// de la source (modèle, pièces, plaque) est recopié octet pour octet dans celui du véhicule
    /// personnel, qui garde sa clé, sa série et sa place sur la carte ; la ligne d'inventaire prend
    /// l'objet du nouveau modèle. Le véhicule source reste où il est. Chaque personnage peut avoir
    /// le sien : la cible est nommée.
    /// </summary>
    public static void RemplacerPersonnel(SaveSlot e, int cible, int source)
    {
        if (e.Jsav.Document.NombreModifs > 0) e.Recomposer();
        var doc = e.Jsav.Document;
        var vs = Lire(doc);
        var src = vs.ElementAtOrDefault(source) ?? throw new ArgumentException("vehicule_inconnu");
        if (!PeutRemplacer(src)) throw new InvalidOperationException("non_remplacable");
        var vc = vs.ElementAtOrDefault(cible) ?? throw new ArgumentException("vehicule_inconnu");
        var recs = Enregistrements(doc)!.Enfants!;
        uint? cle = U32(doc.Entier(recs[cible][Cle]));
        var ligne = Actifs(doc).Where(a => a.Cle == cle).ToList();
        if (!vc.Actif || ligne.Count != 1) throw new InvalidOperationException("sans_personnel");
        if (Names.Qualif(src.ModeleHash) is not { } fiche || !fiche.EndsWith("_spec")) throw new InvalidOperationException("modele_inconnu");
        uint objet = Money.Joaat("vehiclespec_" + fiche + "_item");

        var octets = Octets(doc, recs[src.Index]) ?? throw new FormatException("Enregistrement illisible.");
        var rc = recs[cible];
        doc.ModifierBrut(rc[Donnees]!["$data"]!, "[" + string.Join(",", octets) + "]");
        doc.Modifier(rc[Crc] ?? throw new FormatException("Véhicule sans CRC."), Crc32(octets).ToString(CultureInfo.InvariantCulture));
        doc.Modifier(ligne[0].Objet, objet.ToString(CultureInfo.InvariantCulture));
        e.Recomposer();

        // Vérification : le véhicule personnel se relit avec le modèle et la plaque de la source.
        var relu = Lire(e.Jsav.Document).ElementAtOrDefault(cible);
        if (relu is not { Actif: true } || relu.ModeleHash != src.ModeleHash || relu.Plaque != src.Plaque
            || Actifs(e.Jsav.Document).Count(a => a.Cle == cle && U32(e.Jsav.Document.Entier(a.Objet)) == objet) != 1)
            throw new InvalidOperationException("verification");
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
