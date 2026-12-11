using System.Globalization;
using System.Security.Cryptography;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Jeu;

/// <summary>Un objet empilable d'un inventaire : nourriture, boisson, objet de poche, munitions.</summary>
internal sealed record ObjetJeu(int Inv, int Ligne, uint Hash, string Nom, string Libelle, string Famille, long Quantite, NoeudJson Noeud);

/// <summary>
/// Objets empilables des inventaires. Seules ces familles sont proposées : leur
/// quantité est un simple compteur. Armes, vêtements, propriétés et véhicules
/// forment des arborescences (pièces, emplacements) qu'on ne recompose pas.
/// </summary>
internal static class Objets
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
        Noms.Objet(h) is { } l && l != nom ? SansGuillemets(l) : CultureInfo.InvariantCulture.TextInfo.ToTitleCase(nom.Replace('_', ' '));

    /// <summary>La table des noms garde des libellés mis entre guillemets à la CSV, parfois deux fois (« """18"""" Standard""" »).</summary>
    public static string SansGuillemets(string l)
    {
        while (l.Length > 1 && l[0] == '"' && l[^1] == '"') l = l[1..^1].Replace("\"\"", "\"");
        return l;
    }

    public static List<ObjetJeu> Lire(DocumentJson doc)
    {
        var r = new List<ObjetJeu>();
        var invs = Argent.Inventaires(doc);
        for (int k = 0; k < invs.Count; k++)
            foreach (var l in invs[k].Lignes)
            {
                uint h = unchecked((uint)l.Objet);
                var nom = Noms.NomObjet(h);
                var f = Famille(nom);
                if (f == null || l.Quantite < 0) continue;
                r.Add(new ObjetJeu(k, l.N, h, nom!, Libelle(h, nom!), f, l.Quantite, l.NoeudQuantite));
            }
        return r;
    }

    /// <summary>Le catalogue des objets qu'on peut ajouter, famille par famille.</summary>
    public static IEnumerable<(uint Hash, string Nom, string Libelle, string Famille)> Catalogue() =>
        Noms.TousLesObjets
            .Select(kv => (kv.Key, kv.Value, Famille(kv.Value)))
            .Where(x => x.Item3 != null && Noms.Objet(x.Key) is { Length: > 0 } l && l != x.Value)
            .Select(x => (x.Key, x.Value, Libelle(x.Key, x.Value), x.Item3!))
            .OrderBy(x => x.Item4).ThenBy(x => x.Item3);

    /// <summary>
    /// Ajoute un objet à un inventaire, rangé comme un objet de la même famille
    /// déjà présent dans cet inventaire (même conteneur, même emplacement) :
    /// c'est la seule forme que l'on sait vraie pour cet inventaire.
    /// </summary>
    public static void Ajouter(Emplacement e, int numInv, uint objet, long quantite)
    {
        // Les colonnes vont être réécrites d'un bloc : les retouches en attente y entrent d'abord.
        if (e.Jsav.Document.NombreModifs > 0) e.Recomposer();
        var doc = e.Jsav.Document;
        var nom = Noms.NomObjet(objet) ?? throw new ArgumentException("objet_inconnu");
        var famille = Famille(nom) ?? throw new ArgumentException("objet_inconnu");
        if (quantite < 1 || quantite > Max(famille, nom)) throw new ArgumentOutOfRangeException(nameof(quantite));
        var invs = Argent.Inventaires(doc);
        if (numInv < 0 || numInv >= invs.Count) throw new ArgumentException("inventaire_inconnu");
        var inv = invs[numInv];
        if (inv.Lignes.Any(l => unchecked((uint)l.Objet) == objet)) throw new InvalidOperationException("deja_present");

        // Modèle : un objet de la même famille (sinon un consommable quelconque pour la nourriture et les boissons).
        Argent.Ligne? modele = null;
        foreach (var filtre in new Func<string, bool>[]
                 {
                     n => Famille(n) == famille,
                     n => famille != "munitions" && Famille(n) is "boissons" or "nourriture"
                 })
        {
            modele = inv.Lignes.FirstOrDefault(l => Noms.NomObjet(unchecked((uint)l.Objet)) is { } n && filtre(n));
            if (modele != null) break;
        }
        if (modele == null) throw new InvalidOperationException("sans_modele");

        var colonnes = inv.Colonnes;
        List<string> Tab(string cle)
        {
            var col = colonnes[cle];
            if (col.Genre != GenreJson.Tableau || col.Debut < 0) throw new FormatException("Colonne d'inventaire non prise en charge.");
            return col.Enfants!.Select(doc.Texte).ToList();
        }
        var t = new[] { Argent.Guid, Argent.Parent, Argent.Objet, Argent.Place, Argent.Quantite, Argent.Equipe, Argent.Inscriptions }
            .ToDictionary(c => c, Tab);
        var pris = doc.Tous().Where(n => n.Genre == GenreJson.Nombre).Select(doc.Texte).ToHashSet();

        int n = t[Argent.Guid].Count;
        string g;
        do g = BitConverter.ToInt64(RandomNumberGenerator.GetBytes(8)).ToString(CultureInfo.InvariantCulture);
        while (g == "0" || !pris.Add(g));
        t[Argent.Guid].Add(g);
        // Même parent que le modèle : la colonne désigne une entrée de la liste des parents.
        t[Argent.Parent].Add(t[Argent.Parent][modele.N]);
        t[Argent.Objet].Add(objet.ToString(CultureInfo.InvariantCulture));
        t[Argent.Place].Add(modele.Place.ToString(CultureInfo.InvariantCulture));
        t[Argent.Quantite].Add(quantite.ToString(CultureInfo.InvariantCulture));
        t[Argent.Equipe].Add(t[Argent.Equipe][modele.N]);
        t[Argent.Inscriptions].Add((n * 16 + 1).ToString(CultureInfo.InvariantCulture));

        foreach (var (cle, valeurs) in t)
            doc.ModifierBrut(colonnes[cle], "[" + string.Join(",", valeurs) + "]");
        e.Recomposer();

        // Vérification : l'objet se relit à sa place, avec sa quantité.
        var relu = Lire(e.Jsav.Document).Where(o => o.Inv == numInv && o.Hash == objet).ToList();
        if (relu.Count != 1 || relu[0].Quantite != quantite) throw new InvalidOperationException("verification");
    }
}
