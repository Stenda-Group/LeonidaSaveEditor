using System.Globalization;
using System.Security.Cryptography;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Game;

/// <summary>Un accessoire monté sur une arme (silencieux, chargeur, viseur…).</summary>
internal sealed record WeaponMod(int Line, uint Hash, string Nom, string Libelle, string Partie, uint Place, JsonTreeNode Noeud);

/// <summary>Une arme d'un inventaire : la ligne « weaponkit_… » et ses accessoires (lignes enfants).</summary>
internal sealed record GameWeapon(int Inv, int Line, uint Hash, string Nom, string Cle, string Libelle, List<WeaponMod> Mods)
{
    /// <summary>Où est l'arme : « soi » (sur le personnage), « range » (hors de ses mains), « vehicule », ou « ? ».</summary>
    public string Lieu { get; init; } = "?";
}

/// <summary>
/// Les armes des inventaires. Une arme est une ligne « weaponkit_&lt;arme&gt;_… » rangée dans
/// l'emplacement « slotid_weaponkit_&lt;arme&gt; » ; chaque accessoire est une ligne
/// « weaponmod_&lt;arme&gt;_&lt;partie&gt;_… » dont le parent est l'arme. Changer un accessoire,
/// c'est changer l'objet de sa ligne ; donner une arme, c'est ajouter l'arme et ses pièces.
/// </summary>
internal static class Weapons
{
    private const string PrefKit = "weaponkit_", PrefMod = "weaponmod_", PrefSpec = "weaponspec_";
    private const string SlotKit = "slotid_weaponkit_", SlotMod = "slotid_weaponmod_";

    /// <summary>Clé d'arme d'une ligne kit, tirée de son emplacement (« pistol_military »).</summary>
    private static string? CleDePlace(uint place)
    {
        var s = Names.Place(place);
        if (s == null || !s.StartsWith(SlotKit)) return null;
        s = s[SlotKit.Length..];
        return s.EndsWith("_default") ? s[..^8] : s;
    }

    /// <summary>Clé d'arme d'un nom de kit : l'emplacement connu le plus long qui en est le début.</summary>
    public static string? CleDeKit(string nom)
    {
        if (!nom.StartsWith(PrefKit)) return null;
        string reste = nom[PrefKit.Length..];
        return Names.ClesArmes.Where(c => reste == c || reste.StartsWith(c + "_")).MaxBy(c => c.Length);
    }

    /// <summary>Partie d'un accessoire : le mot qui suit la clé de l'arme (« muzzle », « mag »…).</summary>
    public static string Partie(string cle, string? nomMod, uint place)
    {
        if (nomMod != null && nomMod.StartsWith(PrefMod + cle + "_"))
            return nomMod[(PrefMod.Length + cle.Length + 1)..].Split('_')[0];
        var s = Names.Place(place);
        if (s != null && s.StartsWith(SlotMod + cle + "_")) return s[(SlotMod.Length + cle.Length + 1)..].Split('_')[0];
        return "?";
    }

    /// <summary>Nom affiché : celui de l'arme dans le jeu (« Kingfishers W-22 »), sinon celui du modèle de base.</summary>
    public static string Libelle(uint h, string nom, string cle)
    {
        if (Names.Objet(h) is { } l && l != nom) return Items.SansGuillemets(l);
        foreach (var spec in new[] { PrefSpec + cle + "_default", PrefSpec + cle })
            if (Names.Objet(Money.Joaat(spec)) is { } s && s != spec) return Items.SansGuillemets(s);
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(cle.Replace('_', ' '));
    }

    public static List<GameWeapon> Lire(JsonTree doc)
    {
        var r = new List<GameWeapon>();
        var invs = Money.Inventaires(doc);
        for (int k = 0; k < invs.Count; k++)
        {
            var lignes = invs[k].Lignes;
            foreach (var l in lignes)
            {
                uint h = unchecked((uint)l.Objet);
                var nom = Names.NomObjet(h);
                if (nom == null || !nom.StartsWith(PrefKit) || l.Parent != null) continue;
                var cle = CleDePlace(unchecked((uint)l.Place)) ?? CleDeKit(nom);
                if (cle == null) continue;
                var colObjet = invs[k].Colonnes[Money.Objet];
                var mods = lignes.Where(m => m.Parent == l.N).Select(m =>
                {
                    uint mh = unchecked((uint)m.Objet), mp = unchecked((uint)m.Place);
                    var mn = Names.NomObjet(mh);
                    return new WeaponMod(m.N, mh, mn ?? mh.ToString("x8"), LibellePiece(mh, mn, cle), Partie(cle, mn, mp), mp, colObjet[m.N]!);
                }).OrderBy(m => m.Partie).ToList();
                r.Add(new GameWeapon(k, l.N, h, nom, cle, Libelle(h, nom, cle), mods) { Lieu = LieuDe(doc, invs[k], l.N) });
            }
        }
        return r;
    }

    // ---- La liste des armes d'un personnage (une ligne par arme, avec son emplacement) ----
    private const string ListeArmes = "$0xc500ddf4", Lieux = "$0xce559722", Sources = "$0x37cd3fc1",
        Attaches = "$0xc0251e62", Degats = "$0x4b22373a", PlaceVehicule = "$0x73d707b5", Favoris = "$0xc84eb3e9",
        Historique = "$0x62edb0ef", IdInventaire = "$0x3e226822";
    private const string PlaceArmesPossedees = "slotid_owned_weapons_0";

    /// <summary>Identifiant d'inventaire du personnage, tel que la colonne des lieux l'écrit (non signé).</summary>
    private static string? IdPerso(JsonTree doc, Money.Inventory inv) =>
        doc.Entier(inv.Proprio[IdInventaire]) is long id ? unchecked((uint)id).ToString(CultureInfo.InvariantCulture) : null;

    private static Dictionary<string, JsonTreeNode>? ColonnesArmes(Money.Inventory inv)
    {
        if (inv.Proprio[ListeArmes] is not { Genre: JsonKind.Objet } liste) return null;
        var r = new Dictionary<string, JsonTreeNode>();
        foreach (var v in liste.Enfants!)
        {
            if (v.Cle == null || v.Colonne is not { Genre: JsonKind.Tableau } c) return null;
            r[v.Cle] = c;
        }
        int n = r[Money.Guid].Enfants!.Count;
        return r.Values.All(c => c.Enfants!.Count == n) && r.ContainsKey(Lieux) ? r : null;
    }

    /// <summary>Ligne de la liste des armes dont dépend le kit (son parent), ou -1.</summary>
    private static int LigneArme(JsonTree doc, Money.Inventory inv, Dictionary<string, JsonTreeNode> armes, int ligneKit)
    {
        long ip = doc.Entier(inv.Colonnes[Money.Parent][ligneKit]) ?? -1;
        var parents = inv.Colonnes[Money.Parents].Enfants!;
        if (ip < 0 || ip >= parents.Count) return -1;
        var g = doc.Texte(parents[(int)ip]);
        return armes[Money.Guid].Enfants!.FindIndex(n => doc.Texte(n) == g);
    }

    private static string LieuDe(JsonTree doc, Money.Inventory inv, int ligneKit)
    {
        var armes = ColonnesArmes(inv);
        if (armes == null) return "?";
        int w = LigneArme(doc, inv, armes, ligneKit);
        if (w < 0) return "?";
        var lieu = doc.Texte(armes[Lieux][w]);
        return lieu == "0" ? "range" : lieu == IdPerso(doc, inv) ? "soi" : "vehicule";
    }

    /// <summary>
    /// Met une arme sur le personnage (« soi ») ou la range (« range ») : seule la colonne
    /// des lieux change. Une arme rangée dans un véhicule n'est pas déplacée (place inconnue).
    /// </summary>
    public static JsonTreeNode LieuAChanger(JsonTree doc, int numInv, int ligneKit, string lieu)
    {
        var invs = Money.Inventaires(doc);
        if (numInv < 0 || numInv >= invs.Count) throw new ArgumentException("inventaire_inconnu");
        var inv = invs[numInv];
        var armes = ColonnesArmes(inv) ?? throw new InvalidOperationException("sans_liste_armes");
        int w = LigneArme(doc, inv, armes, ligneKit);
        if (w < 0) throw new InvalidOperationException("sans_liste_armes");
        if (LieuDe(doc, inv, ligneKit) == "vehicule") throw new InvalidOperationException("dans_vehicule");
        if (lieu == "soi")
        {
            var kit = Lire(doc).FirstOrDefault(a => a.Inv == numInv && a.Line == ligneKit);
            if (kit != null && !PortableSurSoi(kit.Cle)) throw new InvalidOperationException("trop_grande");
        }
        return lieu switch
        {
            "soi" or "range" => armes[Lieux][w]!,
            _ => throw new ArgumentException("lieu_inconnu"),
        };
    }

    /// <summary>
    /// Le jeu ne laisse sur le personnage que les armes de poing, les armes blanches et
    /// les outils : une arme longue mise « sur soi » est rangée par le jeu au chargement.
    /// </summary>
    public static bool PortableSurSoi(string cle) => cle.Split('_')[0] is "pistol" or "revolver" or "melee" or "tool" or "sports";

    /// <summary>Nom du personnage d'un inventaire (Lucia, Jason), d'après son identifiant.</summary>
    public static string? Personnage(JsonTree doc, Money.Inventory inv) => doc.Entier(inv.Proprio[IdInventaire]) switch
    {
        -1073741822 => "Lucia",
        -1073741821 => "Jason",
        _ => null,
    };

    public static string ValeurLieu(JsonTree doc, int numInv, string lieu) =>
        lieu == "soi" ? IdPerso(doc, Money.Inventaires(doc)[numInv]) ?? throw new InvalidOperationException("sans_liste_armes") : "0";

    /// <summary>Nom d'une pièce : celui du jeu, sinon tiré du nom interne (« …_regular_01 » = Standard).</summary>
    public static string LibellePiece(uint h, string? nom, string cle)
    {
        if (nom == null) return "—";
        if (Names.Objet(h) is { } l && l != nom) return Items.SansGuillemets(l);
        string p = PrefMod + cle + "_";
        string reste = nom.StartsWith(p) ? nom[p.Length..] : nom;
        var mots = reste.Split('_').Skip(1).Where(m => !m.All(char.IsDigit)).ToList();
        if (mots.Count == 0 || mots.Contains("regular")) return "Standard";
        return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(string.Join(' ', mots));
    }

    /// <summary>Les accessoires qui vont à cette partie de cette arme.</summary>
    public static IEnumerable<(uint Hash, string Nom, string Libelle)> Accessoires(string cle, string partie) =>
        Names.TousLesObjets
            .Where(kv => kv.Value.StartsWith(PrefMod + cle + "_" + partie + "_"))
            .Select(kv => (kv.Key, kv.Value, LibellePiece(kv.Key, kv.Value, cle)))
            .OrderBy(x => x.Item3, StringComparer.CurrentCulture);

    /// <summary>Vérifie un changement d'accessoire et rend le nœud à retoucher (la retouche reste annulable).</summary>
    public static JsonTreeNode AccessoireAChanger(JsonTree doc, int numInv, int ligne, uint nouveau)
    {
        var arme = Lire(doc).FirstOrDefault(a => a.Inv == numInv && a.Mods.Any(m => m.Line == ligne))
            ?? throw new ArgumentException("accessoire_inconnu");
        var mod = arme.Mods.First(m => m.Line == ligne);
        if (!Accessoires(arme.Cle, mod.Partie).Any(a => a.Hash == nouveau)) throw new ArgumentException("accessoire_refuse");
        return mod.Noeud;
    }

    /// <summary>Les armes qu'on peut donner : celles dont on connaît l'emplacement et au moins une pièce.</summary>
    public static IEnumerable<(uint Hash, string Nom, string Cle, string Libelle)> Catalogue() =>
        Names.TousLesObjets
            .Where(kv => kv.Value.StartsWith(PrefKit))
            .Select(kv => (kv.Key, kv.Value, Cle: CleDeKit(kv.Value)))
            .Where(x => x.Cle != null && Names.SlotId(SlotKit + x.Cle) != null || x.Cle != null && Names.SlotId(SlotKit + x.Cle + "_default") != null)
            .Select(x => (x.Key, x.Value, x.Cle!, Libelle(x.Key, x.Value, x.Cle!)))
            .OrderBy(x => x.Item4, StringComparer.CurrentCulture).ThenBy(x => x.Item2);

    /// <summary>
    /// Pièces d'une arme neuve : celles d'un exemplaire déjà possédé (dans n'importe quel
    /// inventaire) s'il en existe un, sinon la pièce « regular_01 » de chaque emplacement connu.
    /// </summary>
    private static List<(uint Objet, uint Place)> PiecesDe(List<GameWeapon> toutes, uint kit, string cle)
    {
        var meme = toutes.FirstOrDefault(a => a.Hash == kit && a.Mods.Count > 0)
                   ?? toutes.Where(a => a.Cle == cle && a.Mods.Count > 0).MaxBy(a => a.Mods.Count);
        if (meme != null) return meme.Mods.Select(m => (m.Hash, m.Place)).ToList();

        var r = new List<(uint, uint)>();
        foreach (var slot in Names.TousLesSlots.Where(s => s.StartsWith(SlotMod + cle + "_")))
        {
            var suite = slot[(SlotMod.Length + cle.Length + 1)..];
            if (suite.EndsWith("_short") && !cle.EndsWith("_short")) continue;
            var partie = suite.Split('_')[0];
            var noms = new[] { partie, partie == "magazine" ? "mag" : partie, partie == "mag" ? "magazine" : partie }.Distinct();
            var choix = noms.SelectMany(p => Accessoires(cle, p))
                .OrderBy(a => a.Nom.Contains("_regular_01") ? 0 : a.Nom.Contains("_regular") ? 1 : 2).ThenBy(a => a.Nom)
                .Select(a => (uint?)a.Hash).FirstOrDefault();
            if (choix != null) r.Add((choix.Value, Names.SlotId(slot)!.Value));
        }
        return r;
    }

    /// <summary>Donne une arme complète (bêta) : le kit, rangé comme une arme déjà présente, puis ses pièces.</summary>
    public static void Donner(SaveSlot e, int numInv, uint kit, string lieu = "soi")
    {
        if (e.Jsav.Document.NombreModifs > 0) e.Recomposer();
        var doc = e.Jsav.Document;
        var nom = Names.NomObjet(kit) ?? throw new ArgumentException("arme_inconnue");
        var cle = CleDeKit(nom) ?? throw new ArgumentException("arme_inconnue");
        uint place = Names.SlotId(SlotKit + cle) ?? Names.SlotId(SlotKit + cle + "_default") ?? throw new ArgumentException("arme_inconnue");
        var invs = Money.Inventaires(doc);
        if (numInv < 0 || numInv >= invs.Count) throw new ArgumentException("inventaire_inconnu");
        var inv = invs[numInv];
        var toutes = Lire(doc);
        if (toutes.Any(a => a.Inv == numInv && a.Cle == cle)) throw new InvalidOperationException("deja_present");
        // Modèle de rangement : une arme de cet inventaire, et un de ses accessoires.
        var modele = toutes.FirstOrDefault(a => a.Inv == numInv && a.Mods.Count > 0) ?? throw new InvalidOperationException("sans_modele");
        var pieces = PiecesDe(toutes, kit, cle);
        if (pieces.Count == 0) throw new InvalidOperationException("sans_modele");
        if (lieu is not ("soi" or "range")) throw new ArgumentException("lieu_inconnu");
        if (!PortableSurSoi(cle)) lieu = "range";
        uint spec = new[] { PrefSpec + cle + "_default", PrefSpec + cle }.Select(Money.Joaat)
            .Where(h => Names.NomObjet(h) != null).Select(h => (uint?)h).FirstOrDefault() ?? throw new ArgumentException("arme_inconnue");
        var armes = ColonnesArmes(inv) ?? throw new InvalidOperationException("sans_liste_armes");
        string idPerso = IdPerso(doc, inv) ?? throw new InvalidOperationException("sans_liste_armes");
        string placePossedee = Names.SlotId(PlaceArmesPossedees)?.ToString(CultureInfo.InvariantCulture) ?? Money.Joaat(PlaceArmesPossedees).ToString(CultureInfo.InvariantCulture);
        List<string> TabA(string k) => armes[k].Enfants!.Select(doc.Texte).ToList();
        var ta = armes.Keys.ToDictionary(k => k, TabA);
        // Modèle : une arme possédée du personnage (même conteneur, mêmes colonnes annexes).
        int mw = ta[Money.Place].FindIndex(p => p == placePossedee);
        if (mw < 0) throw new InvalidOperationException("sans_modele");

        var c = inv.Colonnes;
        List<string> Tab(string cle2)
        {
            var col = c[cle2];
            if (col.Genre != JsonKind.Tableau || col.Debut < 0) throw new FormatException("Colonne d'inventaire non prise en charge.");
            return col.Enfants!.Select(doc.Texte).ToList();
        }
        var t = new[] { Money.Guid, Money.Parent, Money.Objet, Money.Place, Money.Quantite, Money.Equipe, Money.Inscriptions, Money.Parents }
            .ToDictionary(x => x, Tab);
        var pris = doc.Tous().Where(n => n.Genre == JsonKind.Nombre).Select(doc.Texte).ToHashSet();
        string NouveauGuid()
        {
            string g;
            do g = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)).ToString(CultureInfo.InvariantCulture);
            while (g == "0" || g.StartsWith('-') || !pris.Add(g));
            return g;
        }
        void Line(string guid, string parent, uint objet, uint emplacement, string equipe)
        {
            int n = t[Money.Guid].Count;
            t[Money.Guid].Add(guid);
            t[Money.Parent].Add(parent);
            t[Money.Objet].Add(objet.ToString(CultureInfo.InvariantCulture));
            t[Money.Place].Add(emplacement.ToString(CultureInfo.InvariantCulture));
            t[Money.Quantite].Add("1");
            t[Money.Equipe].Add(equipe);
            t[Money.Inscriptions].Add((n * 16 + 1).ToString(CultureInfo.InvariantCulture));
        }

        // La ligne de l'arme dans la liste des armes, comme le jeu écrit une arme achetée.
        string gArme = NouveauGuid();
        int nArme = ta[Money.Guid].Count;
        foreach (var (k, col) in ta)
            col.Add(k switch
            {
                Money.Guid => gArme,
                Money.Objet => spec.ToString(CultureInfo.InvariantCulture),
                Money.Place => placePossedee,
                Money.Quantite => "1",
                Money.Equipe => "false",
                Degats => "0",
                Attaches => uint.MaxValue.ToString(CultureInfo.InvariantCulture),
                PlaceVehicule => "0",
                Lieux => lieu == "soi" ? idPerso : "0",
                Sources => idPerso,
                Favoris => "true",
                _ => col[mw],
            });
        t[Money.Inscriptions].Add((nArme * 16 + 3).ToString(CultureInfo.InvariantCulture));
        t[Money.Parents].Add(gArme);
        string iArme = (t[Money.Parents].Count - 1).ToString(CultureInfo.InvariantCulture);

        string gKit = NouveauGuid();
        Line(gKit, iArme, kit, place, t[Money.Equipe][modele.Line]);
        // Les pièces désignent l'arme par une nouvelle entrée de la liste des parents.
        t[Money.Parents].Add(gKit);
        string iParent = (t[Money.Parents].Count - 1).ToString(CultureInfo.InvariantCulture);
        string eqMod = t[Money.Equipe][modele.Mods[0].Line];
        foreach (var (objet, emplacement) in pieces) Line(NouveauGuid(), iParent, objet, emplacement, eqMod);

        foreach (var (cle2, valeurs) in t)
            doc.ModifierBrut(c[cle2], "[" + string.Join(",", valeurs) + "]");
        foreach (var (k, valeurs) in ta)
            doc.ModifierBrut(armes[k], "[" + string.Join(",", valeurs) + "]");
        // Historique des armes possédées : trié, une entrée « 0x… » par arme.
        if (inv.Proprio[Historique] is { Genre: JsonKind.Tableau } hist)
        {
            var vus = hist.Enfants!.Select(n => n["$data"] is { } d ? doc.Texte(d).Trim('"') : null).ToList();
            var cleHist = "0x" + spec.ToString("x8", CultureInfo.InvariantCulture);
            if (vus.All(v => v != null) && !vus.Contains(cleHist))
            {
                vus.Add(cleHist);
                doc.ModifierBrut(hist, "[" + string.Join(",", vus.Order(StringComparer.Ordinal).Select(v => $"{{\"$data\":\"{v}\"}}")) + "]");
            }
        }
        e.Recomposer();

        var relu = Lire(e.Jsav.Document).Where(a => a.Inv == numInv && a.Hash == kit).ToList();
        if (relu.Count != 1 || relu[0].Mods.Count != pieces.Count) throw new InvalidOperationException("verification");
    }
}
