using System.Globalization;
using System.Security.Cryptography;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Jeu;

/// <summary>Un accessoire monté sur une arme (silencieux, chargeur, viseur…).</summary>
internal sealed record ModJeu(int Ligne, uint Hash, string Nom, string Libelle, string Partie, uint Place, NoeudJson Noeud);

/// <summary>Une arme d'un inventaire : la ligne « weaponkit_… » et ses accessoires (lignes enfants).</summary>
internal sealed record ArmeJeu(int Inv, int Ligne, uint Hash, string Nom, string Cle, string Libelle, List<ModJeu> Mods);

/// <summary>
/// Les armes des inventaires. Une arme est une ligne « weaponkit_&lt;arme&gt;_… » rangée dans
/// l'emplacement « slotid_weaponkit_&lt;arme&gt; » ; chaque accessoire est une ligne
/// « weaponmod_&lt;arme&gt;_&lt;partie&gt;_… » dont le parent est l'arme. Changer un accessoire,
/// c'est changer l'objet de sa ligne ; donner une arme, c'est ajouter l'arme et ses pièces.
/// </summary>
internal static class Armes
{
    private const string PrefKit = "weaponkit_", PrefMod = "weaponmod_", PrefSpec = "weaponspec_";
    private const string SlotKit = "slotid_weaponkit_", SlotMod = "slotid_weaponmod_";

    /// <summary>Clé d'arme d'une ligne kit, tirée de son emplacement (« pistol_military »).</summary>
    private static string? CleDePlace(uint place)
    {
        var s = Noms.Place(place);
        if (s == null || !s.StartsWith(SlotKit)) return null;
        s = s[SlotKit.Length..];
        return s.EndsWith("_default") ? s[..^8] : s;
    }

    /// <summary>Clé d'arme d'un nom de kit : l'emplacement connu le plus long qui en est le début.</summary>
    public static string? CleDeKit(string nom)
    {
        if (!nom.StartsWith(PrefKit)) return null;
        string reste = nom[PrefKit.Length..];
        return Noms.ClesArmes.Where(c => reste == c || reste.StartsWith(c + "_")).MaxBy(c => c.Length);
    }

    /// <summary>Partie d'un accessoire : le mot qui suit la clé de l'arme (« muzzle », « mag »…).</summary>
    public static string Partie(string cle, string? nomMod, uint place)
    {
        if (nomMod != null && nomMod.StartsWith(PrefMod + cle + "_"))
            return nomMod[(PrefMod.Length + cle.Length + 1)..].Split('_')[0];
        var s = Noms.Place(place);
        if (s != null && s.StartsWith(SlotMod + cle + "_")) return s[(SlotMod.Length + cle.Length + 1)..].Split('_')[0];
        return "?";
    }

    /// <summary>Nom affiché : celui de l'arme dans le jeu (« Kingfishers W-22 »), sinon celui du modèle de base.</summary>
    public static string Libelle(uint h, string nom, string cle)
    {
        if (Noms.Objet(h) is { } l && l != nom) return Objets.SansGuillemets(l);
        foreach (var spec in new[] { PrefSpec + cle + "_default", PrefSpec + cle })
            if (Noms.Objet(Argent.Joaat(spec)) is { } s && s != spec) return Objets.SansGuillemets(s);
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(cle.Replace('_', ' '));
    }

    public static List<ArmeJeu> Lire(DocumentJson doc)
    {
        var r = new List<ArmeJeu>();
        var invs = Argent.Inventaires(doc);
        for (int k = 0; k < invs.Count; k++)
        {
            var lignes = invs[k].Lignes;
            foreach (var l in lignes)
            {
                uint h = unchecked((uint)l.Objet);
                var nom = Noms.NomObjet(h);
                if (nom == null || !nom.StartsWith(PrefKit) || l.Parent != null) continue;
                var cle = CleDePlace(unchecked((uint)l.Place)) ?? CleDeKit(nom);
                if (cle == null) continue;
                var colObjet = invs[k].Colonnes[Argent.Objet];
                var mods = lignes.Where(m => m.Parent == l.N).Select(m =>
                {
                    uint mh = unchecked((uint)m.Objet), mp = unchecked((uint)m.Place);
                    var mn = Noms.NomObjet(mh);
                    return new ModJeu(m.N, mh, mn ?? mh.ToString("x8"), LibellePiece(mh, mn, cle), Partie(cle, mn, mp), mp, colObjet[m.N]!);
                }).OrderBy(m => m.Partie).ToList();
                r.Add(new ArmeJeu(k, l.N, h, nom, cle, Libelle(h, nom, cle), mods));
            }
        }
        return r;
    }

    /// <summary>Nom d'une pièce : celui du jeu, sinon tiré du nom interne (« …_regular_01 » = Standard).</summary>
    public static string LibellePiece(uint h, string? nom, string cle)
    {
        if (nom == null) return "—";
        if (Noms.Objet(h) is { } l && l != nom) return Objets.SansGuillemets(l);
        string p = PrefMod + cle + "_";
        string reste = nom.StartsWith(p) ? nom[p.Length..] : nom;
        var mots = reste.Split('_').Skip(1).Where(m => !m.All(char.IsDigit)).ToList();
        if (mots.Count == 0 || mots.Contains("regular")) return "Standard";
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(string.Join(' ', mots));
    }

    /// <summary>Les accessoires qui vont à cette partie de cette arme.</summary>
    public static IEnumerable<(uint Hash, string Nom, string Libelle)> Accessoires(string cle, string partie) =>
        Noms.TousLesObjets
            .Where(kv => kv.Value.StartsWith(PrefMod + cle + "_" + partie + "_"))
            .Select(kv => (kv.Key, kv.Value, LibellePiece(kv.Key, kv.Value, cle)))
            .OrderBy(x => x.Item3, StringComparer.CurrentCulture);

    /// <summary>Vérifie un changement d'accessoire et rend le nœud à retoucher (la retouche reste annulable).</summary>
    public static NoeudJson AccessoireAChanger(DocumentJson doc, int numInv, int ligne, uint nouveau)
    {
        var arme = Lire(doc).FirstOrDefault(a => a.Inv == numInv && a.Mods.Any(m => m.Ligne == ligne))
            ?? throw new ArgumentException("accessoire_inconnu");
        var mod = arme.Mods.First(m => m.Ligne == ligne);
        if (!Accessoires(arme.Cle, mod.Partie).Any(a => a.Hash == nouveau)) throw new ArgumentException("accessoire_refuse");
        return mod.Noeud;
    }

    /// <summary>Les armes qu'on peut donner : celles dont on connaît l'emplacement et au moins une pièce.</summary>
    public static IEnumerable<(uint Hash, string Nom, string Cle, string Libelle)> Catalogue() =>
        Noms.TousLesObjets
            .Where(kv => kv.Value.StartsWith(PrefKit))
            .Select(kv => (kv.Key, kv.Value, Cle: CleDeKit(kv.Value)))
            .Where(x => x.Cle != null && Noms.SlotId(SlotKit + x.Cle) != null || x.Cle != null && Noms.SlotId(SlotKit + x.Cle + "_default") != null)
            .Select(x => (x.Key, x.Value, x.Cle!, Libelle(x.Key, x.Value, x.Cle!)))
            .OrderBy(x => x.Item4, StringComparer.CurrentCulture).ThenBy(x => x.Item2);

    /// <summary>
    /// Pièces d'une arme neuve : celles d'un exemplaire déjà possédé (dans n'importe quel
    /// inventaire) s'il en existe un, sinon la pièce « regular_01 » de chaque emplacement connu.
    /// </summary>
    private static List<(uint Objet, uint Place)> PiecesDe(List<ArmeJeu> toutes, uint kit, string cle)
    {
        var meme = toutes.FirstOrDefault(a => a.Hash == kit && a.Mods.Count > 0)
                   ?? toutes.Where(a => a.Cle == cle && a.Mods.Count > 0).MaxBy(a => a.Mods.Count);
        if (meme != null) return meme.Mods.Select(m => (m.Hash, m.Place)).ToList();

        var r = new List<(uint, uint)>();
        foreach (var slot in Noms.TousLesSlots.Where(s => s.StartsWith(SlotMod + cle + "_")))
        {
            var suite = slot[(SlotMod.Length + cle.Length + 1)..];
            if (suite.EndsWith("_short") && !cle.EndsWith("_short")) continue;
            var partie = suite.Split('_')[0];
            var noms = new[] { partie, partie == "magazine" ? "mag" : partie, partie == "mag" ? "magazine" : partie }.Distinct();
            var choix = noms.SelectMany(p => Accessoires(cle, p))
                .OrderBy(a => a.Nom.Contains("_regular_01") ? 0 : a.Nom.Contains("_regular") ? 1 : 2).ThenBy(a => a.Nom)
                .Select(a => (uint?)a.Hash).FirstOrDefault();
            if (choix != null) r.Add((choix.Value, Noms.SlotId(slot)!.Value));
        }
        return r;
    }

    /// <summary>Donne une arme complète (bêta) : le kit, rangé comme une arme déjà présente, puis ses pièces.</summary>
    public static void Donner(Emplacement e, int numInv, uint kit)
    {
        if (e.Jsav.Document.NombreModifs > 0) e.Recomposer();
        var doc = e.Jsav.Document;
        var nom = Noms.NomObjet(kit) ?? throw new ArgumentException("arme_inconnue");
        var cle = CleDeKit(nom) ?? throw new ArgumentException("arme_inconnue");
        uint place = Noms.SlotId(SlotKit + cle) ?? Noms.SlotId(SlotKit + cle + "_default") ?? throw new ArgumentException("arme_inconnue");
        var invs = Argent.Inventaires(doc);
        if (numInv < 0 || numInv >= invs.Count) throw new ArgumentException("inventaire_inconnu");
        var inv = invs[numInv];
        var toutes = Lire(doc);
        if (toutes.Any(a => a.Inv == numInv && a.Cle == cle)) throw new InvalidOperationException("deja_present");
        // Modèle de rangement : une arme de cet inventaire, et un de ses accessoires.
        var modele = toutes.FirstOrDefault(a => a.Inv == numInv && a.Mods.Count > 0) ?? throw new InvalidOperationException("sans_modele");
        var pieces = PiecesDe(toutes, kit, cle);
        if (pieces.Count == 0) throw new InvalidOperationException("sans_modele");

        var c = inv.Colonnes;
        List<string> Tab(string cle2)
        {
            var col = c[cle2];
            if (col.Genre != GenreJson.Tableau || col.Debut < 0) throw new FormatException("Colonne d'inventaire non prise en charge.");
            return col.Enfants!.Select(doc.Texte).ToList();
        }
        var t = new[] { Argent.Guid, Argent.Parent, Argent.Objet, Argent.Place, Argent.Quantite, Argent.Equipe, Argent.Inscriptions, Argent.Parents }
            .ToDictionary(x => x, Tab);
        var pris = doc.Tous().Where(n => n.Genre == GenreJson.Nombre).Select(doc.Texte).ToHashSet();
        string NouveauGuid()
        {
            string g;
            do g = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)).ToString(CultureInfo.InvariantCulture);
            while (g == "0" || g.StartsWith('-') || !pris.Add(g));
            return g;
        }
        void Ligne(string guid, string parent, uint objet, uint emplacement, string equipe)
        {
            int n = t[Argent.Guid].Count;
            t[Argent.Guid].Add(guid);
            t[Argent.Parent].Add(parent);
            t[Argent.Objet].Add(objet.ToString(CultureInfo.InvariantCulture));
            t[Argent.Place].Add(emplacement.ToString(CultureInfo.InvariantCulture));
            t[Argent.Quantite].Add("1");
            t[Argent.Equipe].Add(equipe);
            t[Argent.Inscriptions].Add((n * 16 + 1).ToString(CultureInfo.InvariantCulture));
        }

        string gKit = NouveauGuid();
        Ligne(gKit, t[Argent.Parent][modele.Ligne], kit, place, t[Argent.Equipe][modele.Ligne]);
        // Les pièces désignent l'arme par une nouvelle entrée de la liste des parents.
        t[Argent.Parents].Add(gKit);
        string iParent = (t[Argent.Parents].Count - 1).ToString(CultureInfo.InvariantCulture);
        string eqMod = t[Argent.Equipe][modele.Mods[0].Ligne];
        foreach (var (objet, emplacement) in pieces) Ligne(NouveauGuid(), iParent, objet, emplacement, eqMod);

        foreach (var (cle2, valeurs) in t)
            doc.ModifierBrut(c[cle2], "[" + string.Join(",", valeurs) + "]");
        e.Recomposer();

        var relu = Lire(e.Jsav.Document).Where(a => a.Inv == numInv && a.Hash == kit).ToList();
        if (relu.Count != 1 || relu[0].Mods.Count != pieces.Count) throw new InvalidOperationException("verification");
    }
}
