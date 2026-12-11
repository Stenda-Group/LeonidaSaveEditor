using System.Globalization;
using System.Security.Cryptography;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Jeu;

/// <summary>Un emplacement de pièce d'un modèle de véhicule, et la pièce qui l'occupe.</summary>
internal sealed record PieceVehicule(string Partie, uint Place, int Inv, int Ligne, uint Objet, string Libelle, NoeudJson? Noeud);

/// <summary>
/// Pièces des véhicules (bêta). Le jeu range les pièces d'un modèle dans l'inventaire
/// principal, une ligne par emplacement « slotid_vmod_&lt;modèle&gt;_base_&lt;partie&gt; »
/// dont l'objet est la pièce « vehiclemod_… ». Le nom interne du modèle se retrouve
/// par son hachage : joaat(« ganado ») est le modèle du '70 Ganado.
/// </summary>
internal static class Garage
{
    private const string PrefSlot = "slotid_vmod_", PrefMod = "vehiclemod_";

    /// <summary>Préfixes des pièces (après « vehiclemod_[&lt;modèle&gt;|cmn]_ ») propres à chaque partie.</summary>
    private static readonly Dictionary<string, string[]> Prefixes = new()
    {
        ["rims"] = ["rim_"], ["brakediscs"] = ["brakedisc_"], ["bonnet"] = ["bonnet_0", "bonnet_1"], ["bonnet_catches"] = ["bonnet_catch_"],
        ["bumper_f"] = ["bumf_"], ["bumper_r"] = ["bumr_"], ["exhaust"] = ["exhaust_"], ["intakes"] = ["intakes_"],
        ["roof_attachments"] = ["roof_att_"], ["splitter"] = ["splitter_"], ["spoiler"] = ["spoiler_"],
        ["truckbed_accessories"] = ["tb_acc_"], ["seats"] = ["seats_"], ["steering"] = ["stwheel_"], ["boost"] = ["nitrous_boost"],
    };

    private static readonly Lazy<Dictionary<uint, string>> _modeles = new(() => Noms.TousLesSlots
        .Where(s => s.StartsWith(PrefSlot))
        .Select(s => s[PrefSlot.Length..].Split('_')[0])
        .Distinct()
        .ToDictionary(m => Argent.Joaat(m), m => m));

    /// <summary>
    /// Nom interne d'un véhicule enregistré : la sauvegarde garde l'identifiant de sa fiche
    /// technique (« ganado_base_spec »), d'où l'on tire « ganado ».
    /// </summary>
    public static string? NomInterne(uint spec)
    {
        if (Noms.Qualif(spec) is not { } q || !q.EndsWith("_spec")) return null;
        q = q[..^5];
        return q.EndsWith("_base") ? q[..^5] : q;
    }

    /// <summary>Hachage du modèle (celui de la table des véhicules), pour sa photo.</summary>
    public static uint ModeleDe(uint spec) => NomInterne(spec) is { } m ? Argent.Joaat(m) : spec;

    /// <summary>Nom interne du modèle (« ganado »), s'il a des emplacements de pièces connus.</summary>
    public static string? Modele(uint spec) => NomInterne(spec) is { } m && _modeles.Value.ContainsValue(m) ? m : null;

    private static IEnumerable<(string Partie, uint Place)> Emplacements(string modele)
    {
        string p = PrefSlot + modele + "_base_";
        return Noms.TousLesSlots.Where(s => s.StartsWith(p)).Select(s => (s[p.Length..], Noms.SlotId(s)!.Value)).OrderBy(x => x.Item1);
    }

    /// <summary>Les pièces qu'on sait mettre à cette partie de ce modèle.</summary>
    public static List<(uint Hash, string Libelle)> Choix(string modele, string partie)
    {
        string[] prefs;
        if (Prefixes.TryGetValue(partie, out var p)) prefs = p;
        else if (partie.StartsWith("wear_")) prefs = ["wearstate_" + partie[5..] + "_"];
        else if (partie.StartsWith("respray_")) prefs = [partie + "_"];
        else return [];
        var r = new List<(uint, string)>();
        foreach (var (h, nom) in Noms.TousLesObjets)
        {
            if (!nom.StartsWith(PrefMod)) continue;
            string reste = nom[PrefMod.Length..];
            if (reste.StartsWith(modele + "_")) reste = reste[(modele.Length + 1)..];
            else if (reste.StartsWith("cmn_")) reste = reste[4..];
            else if (_modeles.Value.Values.Any(m => reste.StartsWith(m + "_"))) continue; // pièce d'un autre modèle
            if (prefs.Any(reste.StartsWith)) r.Add((h, Objets.Libelle(h, nom)));
        }
        return r.OrderBy(x => x.Item2, StringComparer.CurrentCulture).ToList();
    }

    /// <summary>Emplacements d'un modèle : la pièce posée (s'il y en a une) et si l'on sait en proposer d'autres.</summary>
    public static List<(PieceVehicule Piece, bool Choix)> Lire(DocumentJson doc, string modele)
    {
        var invs = Argent.Inventaires(doc);
        var poses = new Dictionary<uint, (int Inv, Argent.Ligne L)>();
        for (int k = 0; k < invs.Count; k++)
            foreach (var l in invs[k].Lignes)
                poses.TryAdd(unchecked((uint)l.Place), (k, l));
        var r = new List<(PieceVehicule, bool)>();
        foreach (var (partie, place) in Emplacements(modele))
        {
            bool choix = Choix(modele, partie).Count > 0;
            if (poses.TryGetValue(place, out var x))
            {
                uint h = uint.Parse(doc.Texte(invs[x.Inv].Colonnes[Argent.Objet][x.L.N]!), CultureInfo.InvariantCulture);
                var nom = Noms.NomObjet(h);
                r.Add((new PieceVehicule(partie, place, x.Inv, x.L.N, h, nom == null ? "—" : Objets.Libelle(h, nom), invs[x.Inv].Colonnes[Argent.Objet][x.L.N]), choix));
            }
            else if (choix) r.Add((new PieceVehicule(partie, place, -1, -1, 0, "", null), true));
        }
        return r;
    }

    /// <summary>Vérifie un changement de pièce posée et rend le nœud à retoucher (la retouche reste annulable).</summary>
    public static NoeudJson PieceAChanger(DocumentJson doc, string modele, string partie, uint nouvelle)
    {
        if (!Choix(modele, partie).Any(c => c.Hash == nouvelle)) throw new ArgumentException("piece_refusee");
        var p = Lire(doc, modele).FirstOrDefault(x => x.Piece.Partie == partie).Piece;
        return p?.Noeud ?? throw new ArgumentException("piece_absente");
    }

    /// <summary>
    /// Pose une pièce sur un emplacement vide (bêta) : nouvelle ligne de l'inventaire principal,
    /// rangée comme une pièce de véhicule déjà présente (même parent, même état « équipé »).
    /// </summary>
    public static void Poser(Emplacement e, string modele, string partie, uint piece)
    {
        if (e.Jsav.Document.NombreModifs > 0) e.Recomposer();
        var doc = e.Jsav.Document;
        if (!Choix(modele, partie).Any(c => c.Hash == piece)) throw new ArgumentException("piece_refusee");
        var vide = Lire(doc, modele).FirstOrDefault(x => x.Piece.Partie == partie).Piece ?? throw new ArgumentException("piece_inconnue");
        if (vide.Noeud != null) throw new InvalidOperationException("deja_present");

        var invs = Argent.Inventaires(doc);
        // Modèle : une pièce de véhicule posée (« slotid_vmod_ »), dans l'inventaire qui en a.
        int numInv = -1;
        Argent.Ligne? modeleLigne = null;
        for (int k = 0; k < invs.Count && modeleLigne == null; k++)
        {
            modeleLigne = invs[k].Lignes.FirstOrDefault(l => l.Parent == null && Noms.Place(unchecked((uint)l.Place)) is { } s && s.StartsWith(PrefSlot)
                && Noms.NomObjet(unchecked((uint)l.Objet))?.StartsWith(PrefMod) == true);
            if (modeleLigne != null) numInv = k;
        }
        if (modeleLigne == null) throw new InvalidOperationException("sans_modele");

        var inv = invs[numInv];
        List<string> Tab(string cle)
        {
            var col = inv.Colonnes[cle];
            if (col.Genre != GenreJson.Tableau || col.Debut < 0) throw new FormatException("Colonne d'inventaire non prise en charge.");
            return col.Enfants!.Select(doc.Texte).ToList();
        }
        var t = new[] { Argent.Guid, Argent.Parent, Argent.Objet, Argent.Place, Argent.Quantite, Argent.Equipe, Argent.Inscriptions }
            .ToDictionary(c => c, Tab);
        var pris = doc.Tous().Where(n => n.Genre == GenreJson.Nombre).Select(doc.Texte).ToHashSet();
        int n = t[Argent.Guid].Count;
        string g;
        do g = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)).ToString(CultureInfo.InvariantCulture);
        while (g == "0" || g.StartsWith('-') || !pris.Add(g));
        t[Argent.Guid].Add(g);
        t[Argent.Parent].Add(t[Argent.Parent][modeleLigne.N]);
        t[Argent.Objet].Add(piece.ToString(CultureInfo.InvariantCulture));
        t[Argent.Place].Add(vide.Place.ToString(CultureInfo.InvariantCulture));
        t[Argent.Quantite].Add("1");
        t[Argent.Equipe].Add("true");
        t[Argent.Inscriptions].Add((n * 16 + 1).ToString(CultureInfo.InvariantCulture));
        foreach (var (cle, valeurs) in t)
            doc.ModifierBrut(inv.Colonnes[cle], "[" + string.Join(",", valeurs) + "]");
        e.Recomposer();

        var relu = Lire(e.Jsav.Document, modele).FirstOrDefault(x => x.Piece.Partie == partie).Piece;
        if (relu?.Objet != piece) throw new InvalidOperationException("verification");
    }
}
