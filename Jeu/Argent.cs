using System.Security.Cryptography;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Jeu;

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
internal static class Argent
{
    // Limites retenues par l'outil d'origine (vérifiées en jeu, pas des plafonds du jeu).
    public const long MaxPoche = 20_000, MaxCourant = 2_000_000, MaxEpargne = 1_000_000;

    private const long Billets = 2084597891, Boite = 1490883802, Portefeuille = 4163145158;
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
        [0xb84a2da6] = (Joaat("slotid_currency_cash_95000"), 95_000),
        [0xa61b8949] = (Joaat("slotid_currency_cash_400000"), 400_000),
        [0x6ab81283] = (Joaat("slotid_currency_cash_500000"), 500_000),
        [0x88e64edf] = (Joaat("slotid_currency_cash_1000000"), 1_000_000),
    };
    private static readonly long[] BoitesCourant = [0x26457c8e, 0x33894998, 0xa61b8949, 0x6ab81283, 0x88e64edf];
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

    // ---- Lecture de l'inventaire ----

    internal sealed class Ligne
    {
        public int N;
        public long Objet, Place, Quantite;
        public int? Parent;
        public bool Inscrite;
        public NoeudJson NoeudQuantite = null!;
        public long Capacite;
    }

    internal sealed class Inventaire
    {
        public NoeudJson Proprio = null!;
        public List<Ligne> Lignes = [];
        public Dictionary<string, NoeudJson> Colonnes = [];
    }

    internal sealed record Compte(string Nom, Inventaire Inv, Ligne Racine, List<Ligne> Boites, List<Ligne> Lignes, long Total);
    internal sealed record Stat(long Id, long Perso, long Valeur, NoeudJson Noeud);
    internal sealed record Livre(NoeudJson Derniere, long Solde, long Mouvement);

    /// <summary>
    /// Colonne d'un inventaire. Une colonne vide s'écrit parfois
    /// { "$content": "int_array" } sans « $data » : on la lit comme un tableau
    /// vide (Debut = -1 : elle ne pourra pas être agrandie).
    /// </summary>
    private static NoeudJson Col(NoeudJson? n)
    {
        if (n?.Colonne is { } c) return c;
        if (n is { Genre: GenreJson.Objet } && n["$content"] != null && n["$data"] == null)
            return new NoeudJson { Genre = GenreJson.Tableau, Debut = -1, Fin = -1, Parent = n, Enfants = [] };
        throw new FormatException("Colonne d'inventaire non prise en charge.");
    }

    internal static List<Inventaire> Inventaires(DocumentJson doc)
    {
        var liste = new List<Inventaire>();
        foreach (var main in doc.Chercher(Principal))
        {
            var proprio = main.Parent!;
            var inv = new Inventaire { Proprio = proprio };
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
                inv.Lignes.Add(new Ligne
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
        return a.Count == 1 ? a[0] : throw new FormatException($"Argent : {quoi} absent ou ambigu.");
    }

    private static Compte LireCompte(List<Inventaire> invs, long racine, string nom)
    {
        var (inv, r) = Unique(invs.SelectMany(i => i.Lignes.Where(l => l.Objet == racine).Select(l => (i, l))), "racine " + nom);
        var boites = inv.Lignes.Where(l => l.Parent == r.N && l.N != r.N).ToList();
        if (!r.Inscrite || boites.Any(b => !b.Inscrite || b.Place != Boite))
            throw new FormatException($"Argent : boîtes du compte {nom} non reconnues.");
        var lignes = inv.Lignes.Where(l => l.Objet == Billets && boites.Any(b => b.N == l.Parent)).ToList();
        foreach (var l in lignes)
        {
            var boite = inv.Lignes[l.Parent!.Value];
            if (Boites.TryGetValue(boite.Objet, out var spec))
            {
                if (l.Place != spec.Place || l.Quantite > spec.Capacite)
                    throw new FormatException($"Argent : boîte du compte {nom} inattendue.");
                l.Capacite = spec.Capacite;
            }
            else l.Capacite = l.Quantite; // boîte inconnue : jamais remplie au-delà de ce qu'elle contient
        }
        return new Compte(nom, inv, r, boites, lignes, lignes.Sum(l => l.Quantite));
    }

    // ---- Modèle complet ----

    public sealed class Modele
    {
        internal Compte Courant = null!, Epargne = null!;
        internal Ligne Poche = null!;
        internal long Perso;
        internal List<Stat> Stats = [];
        internal Livre? LivreCourant, LivreEpargne;
        internal List<Inventaire> Invs = [];

        public long ValeurPoche => Poche.Quantite;
        public long ValeurCourant => Courant.Total;
        public long ValeurEpargne => Epargne.Total;
        public long CapaciteCourant => Courant.Lignes.Sum(l => l.Capacite);
        public long CapaciteEpargne => Epargne.Lignes.Sum(l => l.Capacite);
    }

    /// <summary>Lit l'argent ; lève FormatException si la sauvegarde n'a pas la forme connue.</summary>
    public static Modele Lire(DocumentJson doc)
    {
        var invs = Inventaires(doc);
        if (invs.Count == 0) throw new FormatException("Argent : aucun inventaire.");
        var m = new Modele { Invs = invs };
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
                m.Stats.Add(new Stat(id, doc.Entier(persos[i]) ?? -1, doc.Entier(vals[i]) ?? throw new FormatException("Statistique d'argent invalide."), vals[i]));
        }

        Stat StatDe(long id, long perso) => Unique(m.Stats.Where(s => s.Id == id && s.Perso == perso), $"statistique {id}");

        // Portefeuille : celui dont les miroirs concordent avec un seul personnage.
        var portefeuilles = invs.SelectMany(i => i.Lignes.Where(l => l.Objet == Billets && l.Place == Portefeuille)).ToList();
        var candidats = new List<(Ligne Poche, long Perso)>();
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
        (m.Poche, m.Perso) = Unique(candidats, "portefeuille du personnage");

        m.LivreCourant = LireLivre(doc, "$0x1e1e8a08", m.Courant.Total);
        m.LivreEpargne = LireLivre(doc, "$0xf4a14422", m.Epargne.Total);
        return m;
    }

    /// <summary>Quelles lignes de billets expliquent une valeur de miroir (tout le compte, ou un sous-ensemble unique).</summary>
    private static List<Ligne>? Portee(Compte c, long valeur)
    {
        if (valeur == c.Total) return c.Lignes;
        var pos = c.Lignes.Where(l => l.Quantite > 0 && l.Quantite <= valeur).ToList();
        if (valeur <= 0 || pos.Count > 16) return null;
        var trouves = new List<List<Ligne>>();
        void Chercher(int i, long somme, List<Ligne> pris)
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

    private static Livre? LireLivre(DocumentJson doc, string cle, long total)
    {
        var l = doc.Chercher(cle);
        if (l.Count != 1 || l[0].Genre != GenreJson.Tableau || l[0].Enfants!.Count == 0) return null;
        var e = l[0].Enfants!;
        for (int i = 1; i < e.Count; i++)
            if (doc.Entier(e[i][Solde]) != doc.Entier(e[i - 1][Solde]) + doc.Entier(e[i][Mouvement]))
                throw new FormatException("Argent : grand livre incohérent.");
        var der = e[^1];
        long solde = doc.Entier(der[Solde]) ?? -1;
        if (solde != total) throw new FormatException("Argent : le grand livre ne correspond pas au compte.");
        return new Livre(der, solde, doc.Entier(der[Mouvement]) ?? 0);
    }

    // ---- Écriture ----

    /// <summary>
    /// Pose les nouveaux montants dans la sauvegarde (en attente d'enregistrement).
    /// Ajoute d'abord les boîtes manquantes si un compte doit dépasser leur capacité.
    /// </summary>
    public static void Appliquer(Emplacement e, long poche, long courant, long epargne)
    {
        if (poche < 0 || poche > MaxPoche) throw new ArgumentOutOfRangeException(nameof(poche));
        if (courant < 0 || courant > MaxCourant) throw new ArgumentOutOfRangeException(nameof(courant));
        if (epargne < 0 || epargne > MaxEpargne) throw new ArgumentOutOfRangeException(nameof(epargne));

        var m = Lire(e.Jsav.Document);
        if (courant > m.Courant.Total || epargne > m.Epargne.Total)
        {
            if (Agrandir(e.Jsav.Document, m, courant > m.Courant.Total, epargne > m.Epargne.Total))
            {
                e.Recomposer();
                m = Lire(e.Jsav.Document);
            }
        }

        var doc = e.Jsav.Document;
        var nouvelles = new Dictionary<NoeudJson, long>();
        void Poser(NoeudJson n, long v, long ancien) { if (v != ancien) nouvelles[n] = v; }

        Poser(m.Poche.NoeudQuantite, poche, m.Poche.Quantite);
        var sp = m.Stats.Single(s => s.Id == 265 && s.Perso == m.Perso);
        Poser(sp.Noeud, poche, sp.Valeur);

        void Repartir(Compte c, long total)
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

        long TotalPortee(List<Ligne> portee, Compte c, long cible) =>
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

        void Livre(Livre? l, long cible)
        {
            if (l == null || cible == l.Solde) return;
            Poser(l.Derniere[Solde]!, cible, l.Solde);
            Poser(l.Derniere[Mouvement]!, l.Mouvement + cible - l.Solde, l.Mouvement);
        }
        Livre(m.LivreCourant, courant);
        Livre(m.LivreEpargne, epargne);

        foreach (var (n, v) in nouvelles)
            doc.Modifier(n, v.ToString(System.Globalization.CultureInfo.InvariantCulture));

        var verif = Lire(doc);
        // Lire() relit les valeurs en attente (Texte() les rend) : tout doit concorder.
        if (verif.ValeurPoche != poche || verif.ValeurCourant != courant || verif.ValeurEpargne != epargne)
            throw new InvalidOperationException("La vérification des montants a échoué.");
    }

    /// <summary>Ajoute à l'inventaire les boîtes reconnues qui manquent (avec des billets à 0).</summary>
    private static bool Agrandir(DocumentJson doc, Modele m, bool courant, bool epargne)
    {
        var tableaux = new Dictionary<NoeudJson, List<string>>();
        var pris = doc.Tous().Where(n => n.Genre == GenreJson.Nombre).Select(doc.Texte).ToHashSet();
        bool ajout = false;

        List<string> Tab(NoeudJson col)
        {
            if (!tableaux.TryGetValue(col, out var t))
            {
                if (col.Genre != GenreJson.Tableau || col.Debut < 0) throw new FormatException("Colonne d'inventaire non prise en charge.");
                t = col.Enfants!.Select(doc.Texte).ToList();
                tableaux[col] = t;
            }
            return t;
        }

        int Ajouter(Inventaire inv, int ligneParent, long objet, long place, long quantite)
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

        foreach (var (c, liste, actif) in new[] { (m.Courant, BoitesCourant, courant), (m.Epargne, BoitesEpargne, epargne) })
        {
            if (!actif) continue;
            foreach (var objet in liste)
            {
                var spec = Boites[objet];
                var existantes = c.Boites.Where(b => b.Objet == objet).ToList();
                if (existantes.Count > 1) throw new FormatException("Argent : boîte en double.");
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
