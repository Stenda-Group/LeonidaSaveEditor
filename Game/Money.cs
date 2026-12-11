using System.Security.Cryptography;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Game;

/// <summary>
/// L'argent de la partie. Il n'est PAS dans une simple statistique : le jeu le
/// range dans l'inventaire, en « billets » placés dans des boîtes de capacité
/// fixe (poche, compte courant, épargne familiale), puis le recopie dans des
/// statistiques-miroirs et dans un grand livre de transactions. Tout doit
/// concorder.
///
/// Portage de la méthode de Twiggy4K/gta-vi-save-tools (licence MIT,
/// workshop/inventory-profile.cjs et expand-inventory.cjs), éprouvée en jeu :
/// poche 19 999, courant 1 999 999, épargne 1 000 000.
/// </summary>
internal static class Money
{
    // Limites retenues par l'outil d'origine (vérifiées en jeu, pas des plafonds du jeu).
    public const long MaxPoche = 20_000, MaxCourant = 2_000_000, MaxEpargne = 1_000_000;

    private const long Billets = 2084597891, Boite = 1490883802, Portefeuille = 4163145158, BoitePortefeuille = 0xed7f9a66;
    private const long RacineCourant = 869874572, RacineEpargne = 1019291102;

    internal const string Principal = "$0xfc8f2620", Guid = "$0xb4bfeab1", Parent = "$0xc5730137",
        Objet = "$0xbe8e255c", Place = "$0x12ae4287", Quantite = "$0xe3fead7a", Equipe = "$0x63b44f39",
        Inscriptions = "$0xabb1e011", Parents = "$0xd558e4da";
    private const string StatValeur = "$0x450ce2f0", StatId = "$0x92f37a48", StatPerso = "$0x46be9d78";
    private const string Solde = "$0x818f6f6d", Mouvement = "$0xa662d8be";

    /// <summary>Boîte → (place de ses billets, capacité).</summary>
    private static readonly Dictionary<long, (long Place, long Capacite)> Boites = new()
    {
        [0x26457c8e] = (6837455, 15_000),
        [0xcfefdcf1] = (Joaat("slotid_currency_cash_5000"), 5_000),
        [0x33894998] = (2177639769, 85_000),
        [0x00fc0216] = (0x9e5f7b71, 400_000),
        [0xdb44180c] = (0x33aff5cf, 1_500_000),
        [0xb84a2da6] = (Joaat("slotid_currency_cash_95000"), 95_000),
        [0xa61b8949] = (Joaat("slotid_currency_cash_400000"), 400_000),
        [0x6ab81283] = (Joaat("slotid_currency_cash_500000"), 500_000),
        [0x88e64edf] = (Joaat("slotid_currency_cash_1000000"), 1_000_000),
    };
    // Les boîtes propres du compte courant, dans l'ordre où le jeu les remplit (15 000, 85 000, 400 000, 1 500 000).
    // Les grosses boîtes 400 000 / 500 000 / 1 000 000 sont celles de l'épargne : sous le compte courant,
    // l'argent s'y affiche mais le jeu ne le dépense pas (constat de save-garage, GPL : savoir seulement).
    private static readonly long[] BoitesCourant = [0x26457c8e, 0x33894998, 0x00fc0216, 0xdb44180c];
    private static readonly long[] BoitesEpargne = [0xcfefdcf1, 0xb84a2da6, 0xa61b8949, 0x6ab81283];

    public static uint Joaat(string s)
    {
        uint h = 0;
        foreach (var c in s.ToLowerInvariant())
        {
            h += (byte)c; h += h << 10; h ^= h >> 6;
        }
        h += h << 3; h ^= h >> 11; h += h << 15;
        return h;
    }

    // ---- SaveReader de l'inventaire ----

    internal sealed class Line
    {
        public int N;
        public long Objet, Place, Quantite;
        public int? Parent;
        public bool Inscrite;
        public JsonTreeNode NoeudQuantite = null!;
        public long Capacite;
        public bool HorsSolde;
        /// <summary>Portefeuille vide (N = -1) : l'inventaire où ajouter la ligne de billets.</summary>
        public Inventory? Vide;
    }

    internal sealed class Inventory
    {
        public JsonTreeNode Proprio = null!;
        public List<Line> Lignes = [];
        public Dictionary<string, JsonTreeNode> Colonnes = [];
    }

    internal sealed record Account(string Nom, Inventory Inv, Line Racine, List<Line> Boites, List<Line> Lignes, long Total);
    internal sealed record StatRow(long Id, long Perso, long Valeur, JsonTreeNode Noeud);
    internal sealed record Ledger(JsonTreeNode Derniere, long Solde, long Mouvement);

    /// <summary>
    /// Colonne d'un inventaire. Une colonne vide s'écrit parfois
    /// { "$content": "int_array" } sans « $data » : on la lit comme un tableau
    /// vide (Debut = -1 : elle ne pourra pas être agrandie).
    /// </summary>
    private static JsonTreeNode Col(JsonTreeNode? n)
    {
        if (n?.Colonne is { } c) return c;
        if (n is { Genre: JsonKind.Objet } && n["$content"] != null && n["$data"] == null)
            return new JsonTreeNode { Genre = JsonKind.Tableau, Debut = -1, Fin = -1, Parent = n, Enfants = [] };
        throw new FormatException("Colonne d'inventaire non prise en charge.");
    }

    internal static List<Inventory> Inventaires(JsonTree doc)
    {
        var liste = new List<Inventory>();
        foreach (var main in doc.Chercher(Principal))
        {
            var proprio = main.Parent!;
            var inv = new Inventory { Proprio = proprio };
            foreach (var k in new[] { Guid, Parent, Objet, Place, Quantite, Equipe })
                inv.Colonnes[k] = Col(main[k]);
            inv.Colonnes[Parents] = Col(proprio[Parents]);
            inv.Colonnes[Inscriptions] = Col(proprio[Inscriptions]);

            int n = inv.Colonnes[Objet].Enfants!.Count;
            if (inv.Colonnes.Values.Take(6).Any(c => c.Enfants!.Count != n))
                throw new FormatException("Colonnes d'inventaire de longueurs différentes.");
            var ids = inv.Colonnes[Guid].Enfants!.Select(doc.Texte).ToList();
            var idsParents = inv.Colonnes[Parents].Enfants!.Select(doc.Texte).ToList();
            var inscrites = inv.Colonnes[Inscriptions].Enfants!.Select(e => doc.Entier(e)).ToHashSet();
            for (int i = 0; i < n; i++)
            {
                long ip = doc.Entier(inv.Colonnes[Parent][i]) ?? -1;
                int? parent = ip >= 0 && ip < idsParents.Count ? ids.IndexOf(idsParents[(int)ip]) : null;
                inv.Lignes.Add(new Line
                {
                    N = i,
                    Objet = doc.Entier(inv.Colonnes[Objet][i]) ?? -1,
                    Place = doc.Entier(inv.Colonnes[Place][i]) ?? -1,
                    Quantite = doc.Entier(inv.Colonnes[Quantite][i]) ?? -1,
                    Parent = parent < 0 ? null : parent,
                    Inscrite = inscrites.Contains(i * 16 + 1),
                    NoeudQuantite = inv.Colonnes[Quantite][i]!,
                });
            }
            liste.Add(inv);
        }
        return liste;
    }

    private static T Unique<T>(IEnumerable<T> l, string quoi)
    {
        var a = l.Take(2).ToList();
        return a.Count == 1 ? a[0] : throw new FormatException($"Money : {quoi} absent ou ambigu.");
    }

    private static Account LireCompte(List<Inventory> invs, long racine, string nom)
    {
        var (inv, r) = Unique(invs.SelectMany(i => i.Lignes.Where(l => l.Objet == racine).Select(l => (i, l))), "racine " + nom);
        var boites = inv.Lignes.Where(l => l.Parent == r.N && l.N != r.N).ToList();
        if (!r.Inscrite || boites.Any(b => !b.Inscrite || b.Place != Boite))
            throw new FormatException($"Money : boîtes du compte {nom} non reconnues.");
        var propres = racine == RacineCourant ? BoitesCourant : BoitesEpargne;
        // Les boîtes propres d'abord, dans l'ordre du jeu : c'est l'ordre où l'argent est réparti.
        var lignes = inv.Lignes.Where(l => l.Objet == Billets && boites.Any(b => b.N == l.Parent))
            .OrderBy(l => Array.IndexOf(propres, inv.Lignes[l.Parent!.Value].Objet) is var i and >= 0 ? i : propres.Length).ToList();
        var vues = new HashSet<int>();
        foreach (var l in lignes)
        {
            var boite = inv.Lignes[l.Parent!.Value];
            bool premiere = vues.Add(boite.N);
            if (Boites.TryGetValue(boite.Objet, out var spec))
            {
                if (l.Place != spec.Place || (premiere && l.Quantite > spec.Capacite))
                    throw new FormatException($"Money : boîte du compte {nom} inattendue.");
                // Le jeu ne dépense que la première ligne de billets d'une boîte : les suivantes (laissées
                // par des outils, 665 lignes de 1,5 M$ dans une sauvegarde « 100 % ») ne comptent pas et sont vidées.
                l.Capacite = premiere ? spec.Capacite : 0;
                if (!premiere) l.HorsSolde = true;
            }
            else l.Capacite = l.Quantite; // boîte inconnue : jamais remplie au-delà de ce qu'elle contient
        }
        return new Account(nom, inv, r, boites, lignes, lignes.Where(l => !l.HorsSolde).Sum(l => l.Quantite));
    }

    // ---- Modèle complet ----

    public sealed class Model
    {
        internal Account Courant = null!, Epargne = null!;
        internal Line Poche = null!;
        internal long Perso;
        internal bool PocheAmbigue;
        internal List<StatRow> Stats = [];
        internal Ledger? LivreCourant, LivreEpargne;
        internal List<Inventory> Invs = [];

        public long ValeurPoche => Poche.Quantite;
        public long ValeurCourant => Courant.Total;
        public long ValeurEpargne => Epargne.Total;
        public long CapaciteCourant => Courant.Lignes.Sum(l => l.Capacite);
        public long CapaciteEpargne => Epargne.Lignes.Sum(l => l.Capacite);
    }

    /// <summary>Lit l'argent ; lève FormatException si la sauvegarde n'a pas la forme connue.</summary>
    public static Model Lire(JsonTree doc)
    {
        var invs = Inventaires(doc);
        if (invs.Count == 0) throw new FormatException("Money : aucun inventaire.");
        var m = new Model { Invs = invs };
        m.Courant = LireCompte(invs, RacineCourant, "courant");
        m.Epargne = LireCompte(invs, RacineEpargne, "épargne");

        // Table des statistiques d'argent : 262 courant, 265 poche, 274 poche + courant, 275 épargne.
        var table = Unique(doc.Chercher("$0x97232209").Where(t => t[StatValeur] != null && t[StatId] != null && t[StatPerso] != null), "table de statistiques");
        var vals = Col(table[StatValeur]).Enfants!;
        var ids = Col(table[StatId]).Enfants!;
        var persos = Col(table[StatPerso]).Enfants!;
        for (int i = 0; i < Math.Min(vals.Count, Math.Min(ids.Count, persos.Count)); i++)
        {
            long id = doc.Entier(ids[i]) ?? -1;
            if (id is 262 or 265 or 274 or 275)
                m.Stats.Add(new StatRow(id, doc.Entier(persos[i]) ?? -1, doc.Entier(vals[i]) ?? throw new FormatException("Statistique d'argent invalide."), vals[i]));
        }

        StatRow StatDe(long id, long perso) => Unique(m.Stats.Where(s => s.Id == id && s.Perso == perso), $"statistique {id}");

        // Portefeuille : celui dont les miroirs concordent avec un seul personnage.
        var portefeuilles = invs.SelectMany(i => i.Lignes.Where(l => l.Objet == Billets && l.Place == Portefeuille)).ToList();
        // Poche à 0 : le jeu retire la ligne de billets, la boîte du portefeuille reste vide.
        foreach (var inv in invs)
            foreach (var b in inv.Lignes.Where(b => b.Objet == BoitePortefeuille && !inv.Lignes.Any(l => l.Parent == b.N && l.Objet == Billets)))
                portefeuilles.Add(new Line { N = -1, Objet = Billets, Place = Portefeuille, Parent = b.N, Vide = inv });
        var candidats = new List<(Line Poche, long Perso)>();
        foreach (var p in portefeuilles)
            foreach (var code in m.Stats.Where(s => s.Id == 265).Select(s => s.Perso).Distinct())
            {
                try
                {
                    var banque = StatDe(262, code);
                    if (StatDe(265, code).Valeur == p.Quantite && Portee(m.Courant, banque.Valeur) != null
                        && StatDe(274, code).Valeur == p.Quantite + banque.Valeur)
                        candidats.Add((p, code));
                }
                catch (FormatException) { }
            }
        // Plusieurs portefeuilles vides pour le même personnage (Lucia et Jason à 0) : rien ne dit lequel
        // est le sien. La poche se lit à 0, mais on refuse d'y mettre de l'argent plutôt que de deviner.
        if (candidats.Count > 1 && candidats.All(c => c.Poche.Vide != null && c.Perso == candidats[0].Perso))
        {
            candidats = [candidats[0]];
            m.PocheAmbigue = true;
        }
        (m.Poche, m.Perso) = Unique(candidats, "portefeuille du personnage");

        m.LivreCourant = LireLivre(doc, "$0x1e1e8a08", m.Courant.Total);
        m.LivreEpargne = LireLivre(doc, "$0xf4a14422", m.Epargne.Total);
        return m;
    }

    /// <summary>Quelles lignes de billets expliquent une valeur de miroir (tout le compte, ou un sous-ensemble unique).</summary>
    private static List<Line>? Portee(Account c, long valeur)
    {
        if (valeur == c.Total) return c.Lignes;
        var pos = c.Lignes.Where(l => !l.HorsSolde && l.Quantite > 0 && l.Quantite <= valeur).ToList();
        if (valeur <= 0 || pos.Count > 16) return null;
        var trouves = new List<List<Line>>();
        void Chercher(int i, long somme, List<Line> pris)
        {
            if (trouves.Count > 1) return;
            if (somme == valeur) { trouves.Add(pris); return; }
            if (i >= pos.Count || somme > valeur) return;
            Chercher(i + 1, somme, pris);
            Chercher(i + 1, somme + pos[i].Quantite, [.. pris, pos[i]]);
        }
        Chercher(0, 0, []);
        return trouves.Count == 1 ? trouves[0] : null;
    }

    private static Ledger? LireLivre(JsonTree doc, string cle, long total)
    {
        var l = doc.Chercher(cle);
        if (l.Count != 1 || l[0].Genre != JsonKind.Tableau || l[0].Enfants!.Count == 0) return null;
        var e = l[0].Enfants!;
        for (int i = 1; i < e.Count; i++)
            if (doc.Entier(e[i][Solde]) != doc.Entier(e[i - 1][Solde]) + doc.Entier(e[i][Mouvement]))
                throw new FormatException("Money : grand livre incohérent.");
        var der = e[^1];
        long solde = doc.Entier(der[Solde]) ?? -1;
        // Pas d'égalité exigée avec le compte : des lignes de billets en trop (jamais dépensées) gonflent ce miroir,
        // alors que le jeu s'en tient à la statistique 262, déjà vérifiée. Le dernier solde est recalé à l'écriture.
        return new Ledger(der, solde, doc.Entier(der[Mouvement]) ?? 0);
    }

    // ---- Écriture ----

    /// <summary>
    /// Pose les nouveaux montants dans la sauvegarde (en attente d'enregistrement).
    /// Ajoute d'abord les boîtes manquantes si un compte doit dépasser leur capacité.
    /// </summary>
    public static void Appliquer(SaveSlot e, long poche, long courant, long epargne)
    {
        var m = Lire(e.Jsav.Document);
        // Un montant déjà au-delà de la limite dans la sauvegarde (partie modifiée ailleurs) reste accepté tel quel :
        // sinon changer le seul compte courant était refusé à cause de l'épargne.
        if (poche < 0 || poche > MaxPoche && poche != m.ValeurPoche) throw new ArgumentOutOfRangeException(nameof(poche));
        if (courant < 0 || courant > MaxCourant && courant != m.ValeurCourant) throw new ArgumentOutOfRangeException(nameof(courant));
        if (epargne < 0 || epargne > MaxEpargne && epargne != m.ValeurEpargne) throw new ArgumentOutOfRangeException(nameof(epargne));
        if (poche > 0 && m.PocheAmbigue) throw new InvalidOperationException("poche_ambigue");
        bool plusCourant = courant > m.CapaciteCourant, plusEpargne = epargne > m.CapaciteEpargne, plusPoche = poche > 0 && m.Poche.Vide != null;
        if (plusCourant || plusEpargne || plusPoche)
        {
            if (Agrandir(e.Jsav.Document, m, plusCourant, plusEpargne, plusPoche))
            {
                e.Recomposer();
                m = Lire(e.Jsav.Document);
            }
        }

        var doc = e.Jsav.Document;
        var nouvelles = new Dictionary<JsonTreeNode, long>();
        void Poser(JsonTreeNode n, long v, long ancien) { if (v != ancien) nouvelles[n] = v; }

        if (m.Poche.Vide == null) Poser(m.Poche.NoeudQuantite, poche, m.Poche.Quantite);
        var sp = m.Stats.Single(s => s.Id == 265 && s.Perso == m.Perso);
        Poser(sp.Noeud, poche, sp.Valeur);

        void Repartir(Account c, long total)
        {
            long reste = total;
            foreach (var l in c.Lignes)
            {
                long q = Math.Min(reste, l.Capacite);
                reste -= q;
                Poser(l.NoeudQuantite, q, l.Quantite);
            }
            if (reste > 0) throw new InvalidOperationException("capacite");
        }
        Repartir(m.Courant, courant);
        Repartir(m.Epargne, epargne);

        long TotalPortee(List<Line> portee, Account c, long cible) =>
            portee == c.Lignes ? cible : portee.Sum(l => nouvelles.TryGetValue(l.NoeudQuantite, out var v) ? v : l.Quantite);

        foreach (var s in m.Stats.Where(s => s.Id == 262))
        {
            var portee = Portee(m.Courant, s.Valeur);
            if (portee == null) continue;
            long nc = TotalPortee(portee, m.Courant, courant);
            Poser(s.Noeud, nc, s.Valeur);
            var cash = m.Stats.FirstOrDefault(x => x.Id == 265 && x.Perso == s.Perso);
            var combine = m.Stats.FirstOrDefault(x => x.Id == 274 && x.Perso == s.Perso);
            if (cash != null && combine != null && combine.Valeur == cash.Valeur + s.Valeur)
                Poser(combine.Noeud, nc + (s.Perso == m.Perso ? poche : cash.Valeur), combine.Valeur);
        }
        foreach (var s in m.Stats.Where(s => s.Id == 275))
        {
            var portee = Portee(m.Epargne, s.Valeur);
            if (portee != null) Poser(s.Noeud, TotalPortee(portee, m.Epargne, epargne), s.Valeur);
        }

        void Ledger(Ledger? l, long cible)
        {
            if (l == null || cible == l.Solde) return;
            Poser(l.Derniere[Solde]!, cible, l.Solde);
            Poser(l.Derniere[Mouvement]!, l.Mouvement + cible - l.Solde, l.Mouvement);
        }
        Ledger(m.LivreCourant, courant);
        Ledger(m.LivreEpargne, epargne);

        foreach (var (n, v) in nouvelles)
            doc.Modifier(n, v.ToString(System.Globalization.CultureInfo.InvariantCulture));

        var verif = Lire(doc);
        // Lire() relit les valeurs en attente (Texte() les rend) : tout doit concorder.
        if (verif.ValeurPoche != poche || verif.ValeurCourant != courant || verif.ValeurEpargne != epargne)
            throw new InvalidOperationException("La vérification des montants a échoué.");
    }

    /// <summary>Ajoute à l'inventaire les boîtes reconnues qui manquent (avec des billets à 0).</summary>
    private static bool Agrandir(JsonTree doc, Model m, bool courant, bool epargne, bool poche)
    {
        var tableaux = new Dictionary<JsonTreeNode, List<string>>();
        var pris = doc.Tous().Where(n => n.Genre == JsonKind.Nombre).Select(doc.Texte).ToHashSet();
        bool ajout = false;

        List<string> Tab(JsonTreeNode col)
        {
            if (!tableaux.TryGetValue(col, out var t))
            {
                if (col.Genre != JsonKind.Tableau || col.Debut < 0) throw new FormatException("Colonne d'inventaire non prise en charge.");
                t = col.Enfants!.Select(doc.Texte).ToList();
                tableaux[col] = t;
            }
            return t;
        }

        int Ajouter(Inventory inv, int ligneParent, long objet, long place, long quantite)
        {
            var guids = Tab(inv.Colonnes[Guid]);
            var parents = Tab(inv.Colonnes[Parents]);
            int n = guids.Count;
            string guidParent = guids[ligneParent];
            int ip = parents.IndexOf(guidParent);
            if (ip < 0) { ip = parents.Count; parents.Add(guidParent); }
            string g;
            do g = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)).ToString(System.Globalization.CultureInfo.InvariantCulture);
            while (g == "0" || !pris.Add(g));
            guids.Add(g);
            Tab(inv.Colonnes[Parent]).Add(ip.ToString());
            Tab(inv.Colonnes[Objet]).Add(objet.ToString());
            Tab(inv.Colonnes[Place]).Add(place.ToString());
            Tab(inv.Colonnes[Quantite]).Add(quantite.ToString());
            Tab(inv.Colonnes[Equipe]).Add("false");
            Tab(inv.Colonnes[Inscriptions]).Add((n * 16 + 1).ToString());
            ajout = true;
            return n;
        }

        if (poche) Ajouter(m.Poche.Vide!, m.Poche.Parent!.Value, Billets, Portefeuille, 0);
        foreach (var (c, liste, actif) in new[] { (m.Courant, BoitesCourant, courant), (m.Epargne, BoitesEpargne, epargne) })
        {
            if (!actif) continue;
            foreach (var objet in liste)
            {
                var spec = Boites[objet];
                var existantes = c.Boites.Where(b => b.Objet == objet).ToList();
                if (existantes.Count > 1) throw new FormatException("Money : boîte en double.");
                int boite = existantes.Count == 1 ? existantes[0].N : Ajouter(c.Inv, c.Racine.N, objet, Boite, 1);
                if (existantes.Count == 0 || !c.Inv.Lignes.Any(l => l.Parent == boite && l.Objet == Billets))
                    Ajouter(c.Inv, boite, Billets, spec.Place, 0);
            }
        }
        if (!ajout) return false;
        foreach (var (col, t) in tableaux)
            doc.ModifierBrut(col, "[" + string.Join(",", t) + "]");
        return true;
    }
}
