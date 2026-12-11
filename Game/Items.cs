using System.Globalization;
using System.Security.Cryptography;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Game;

/// <summary>Un objet empilable d'un inventaire : nourriture, boisson, objet de poche, munitions.</summary>
internal sealed record GameItem(int Inv, int Line, uint Hash, string Nom, string Libelle, string Famille, long Quantite, JsonTreeNode Noeud);

/// <summary>
/// Items empilables des inventaires. Seules ces familles sont proposées : leur
/// quantité est un simple compteur. Weapons, vêtements, propriétés et véhicules
/// forment des arborescences (pièces, emplacements) qu'on ne recompose pas.
/// </summary>
internal static class Items
{
    public static string? Famille(string? nom) => nom switch
    {
        null => null,
        _ when nom.StartsWith("ammo_") => "munitions",
        _ when nom.StartsWith("consumable_drink_") => "boissons",
        _ when nom.StartsWith("consumable_food_") => "nourriture",
        _ when nom.StartsWith("consumable_pocket_") => "poche",
        _ => null
    };

    public static long Max(string famille) => famille == "munitions" ? 9999 : 99;

    /// <summary>Plafond d'un objet : les explosifs et projectiles se comptent à l'unité.</summary>
    public static long Max(string famille, string nom) =>
        nom.StartsWith("ammo_thrown_") || nom.StartsWith("ammo_launched_") ? 99 : Max(famille);

    /// <summary>Libellé du jeu, sinon le nom interne rendu lisible.</summary>
    public static string Libelle(uint h, string nom) =>
        Names.Objet(h) is { } l && l != nom ? SansGuillemets(l) : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(nom.Replace('_', ' '));

    /// <summary>La table des noms garde des libellés mis entre guillemets à la CSV, parfois deux fois (« """18"""" Standard""" »).</summary>
    public static string SansGuillemets(string l)
    {
        while (l.Length > 1 && l[0] == '"' && l[^1] == '"') l = l[1..^1].Replace("\"\"", "\"");
        return l;
    }

    public static List<GameItem> Lire(JsonTree doc)
    {
        var r = new List<GameItem>();
        var invs = Money.Inventaires(doc);
        for (int k = 0; k < invs.Count; k++)
            foreach (var l in invs[k].Lignes)
            {
                uint h = unchecked((uint)l.Objet);
                var nom = Names.NomObjet(h);
                var f = Famille(nom);
                if (f == null || l.Quantite < 0) continue;
                r.Add(new GameItem(k, l.N, h, nom!, Libelle(h, nom!), f, l.Quantite, l.NoeudQuantite));
            }
        return r;
    }

    /// <summary>Le catalogue des objets qu'on peut ajouter, famille par famille.</summary>
    public static IEnumerable<(uint Hash, string Nom, string Libelle, string Famille)> Catalogue() =>
        Names.TousLesObjets
            .Select(kv => (kv.Key, kv.Value, Famille(kv.Value)))
            .Where(x => x.Item3 != null && Names.Objet(x.Key) is { Length: > 0 } l && l != x.Value)
            .Select(x => (x.Key, x.Value, Libelle(x.Key, x.Value), x.Item3!))
            .OrderBy(x => x.Item4).ThenBy(x => x.Item3);

    /// <summary>
    /// Ajoute un objet à un inventaire, rangé comme un objet de la même famille
    /// déjà présent dans cet inventaire (même conteneur, même emplacement) :
    /// c'est la seule forme que l'on sait vraie pour cet inventaire.
    /// </summary>
    public static void Ajouter(SaveSlot e, int numInv, uint objet, long quantite)
    {
        // Les colonnes vont être réécrites d'un bloc : les retouches en attente y entrent d'abord.
        if (e.Jsav.Document.NombreModifs > 0) e.Recomposer();
        var doc = e.Jsav.Document;
        var nom = Names.NomObjet(objet) ?? throw new ArgumentException("objet_inconnu");
        var famille = Famille(nom) ?? throw new ArgumentException("objet_inconnu");
        if (quantite < 1 || quantite > Max(famille, nom)) throw new ArgumentOutOfRangeException(nameof(quantite));
        var invs = Money.Inventaires(doc);
        if (numInv < 0 || numInv >= invs.Count) throw new ArgumentException("inventaire_inconnu");
        var inv = invs[numInv];
        if (inv.Lignes.Any(l => unchecked((uint)l.Objet) == objet)) throw new InvalidOperationException("deja_present");

        // Modèle : un objet de la même famille (sinon un consommable quelconque pour la nourriture et les boissons).
        Money.Line? modele = null;
        foreach (var filtre in new Func<string, bool>[]
                 {
                     n => Famille(n) == famille,
                     n => famille != "munitions" && Famille(n) is "boissons" or "nourriture"
                 })
        {
            modele = inv.Lignes.FirstOrDefault(l => Names.NomObjet(unchecked((uint)l.Objet)) is { } n && filtre(n));
            if (modele != null) break;
        }
        if (modele == null) throw new InvalidOperationException("sans_modele");

        var colonnes = inv.Colonnes;
        List<string> Tab(string cle)
        {
            var col = colonnes[cle];
            if (col.Genre != JsonKind.Tableau || col.Debut < 0) throw new FormatException("Colonne d'inventaire non prise en charge.");
            return col.Enfants!.Select(doc.Texte).ToList();
        }
        var t = new[] { Money.Guid, Money.Parent, Money.Objet, Money.Place, Money.Quantite, Money.Equipe, Money.Inscriptions }
            .ToDictionary(c => c, Tab);
        var pris = doc.Tous().Where(n => n.Genre == JsonKind.Nombre).Select(doc.Texte).ToHashSet();

        int n = t[Money.Guid].Count;
        string g;
        do g = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)).ToString(CultureInfo.InvariantCulture);
        while (g == "0" || !pris.Add(g));
        t[Money.Guid].Add(g);
        // Même parent que le modèle : la colonne désigne une entrée de la liste des parents.
        t[Money.Parent].Add(t[Money.Parent][modele.N]);
        t[Money.Objet].Add(objet.ToString(CultureInfo.InvariantCulture));
        t[Money.Place].Add(modele.Place.ToString(CultureInfo.InvariantCulture));
        t[Money.Quantite].Add(quantite.ToString(CultureInfo.InvariantCulture));
        t[Money.Equipe].Add(t[Money.Equipe][modele.N]);
        t[Money.Inscriptions].Add((n * 16 + 1).ToString(CultureInfo.InvariantCulture));

        foreach (var (cle, valeurs) in t)
            doc.ModifierBrut(colonnes[cle], "[" + string.Join(",", valeurs) + "]");
        e.Recomposer();

        // Vérification : l'objet se relit à sa place, avec sa quantité.
        var relu = Lire(e.Jsav.Document).Where(o => o.Inv == numInv && o.Hash == objet).ToList();
        if (relu.Count != 1 || relu[0].Quantite != quantite) throw new InvalidOperationException("verification");
    }
}
