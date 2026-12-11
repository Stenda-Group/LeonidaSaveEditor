using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using LeonidaSaveEditor.Format;

namespace LeonidaSaveEditor.Jeu;

/// <summary>Une statistique du jeu : (base, qualificatif, propriétaire) → valeur.</summary>
/// <summary>Ecran : le libellé vient de l'écran des statistiques du jeu (sinon il est rebâti sur les noms internes).</summary>
internal sealed record StatJeu(string Libelle, string Personnage, uint Base, uint Qualif, uint Proprio, NoeudJson Noeud, bool Ecran);

/// <summary>Un véhicule enregistré. Plaque à -1 : aucune plaque lisible (l'enregistrement n'en a pas, ou plusieurs candidates).</summary>
internal sealed record VehiculeJeu(int Index, uint ModeleHash, string Modele, string Plaque, int PositionPlaque, bool Personnel);

/// <summary>Un champ « résumé » éditable directement (activité du joueur…).</summary>
internal sealed record ChampJeu(string Id, string Libelle, NoeudJson Noeud, long Max);

internal sealed class AnalyseJeu
{
    public List<StatJeu> Stats { get; } = [];
    public List<VehiculeJeu> Vehicules { get; } = [];
    public List<ChampJeu> Champs { get; } = [];
    public double? Histoire { get; set; }
    public double? Global { get; set; }
    public long? TempsJoueMs { get; set; }
    /// <summary>Poche + courant + épargne, quand l'argent est lisible.</summary>
    public long? Argent { get; set; }
}

/// <summary>Lecture des blocs connus, d'après le lecteur Leonida et la base de noms.</summary>
internal static partial class Lecture
{
    public const uint Jason = 0x25350e5c, Lucia = 0xb3634b85, Histoire = 0x5b5eeffe;

    /// <summary>Fusionne les blocs « code » (ou « script ») : hachage de bloc → contenu.</summary>
    public static Dictionary<string, NoeudJson> Blocs(DocumentJson doc, string liste)
    {
        var d = new Dictionary<string, NoeudJson>();
        foreach (var bloc in doc.Racine[liste]?.Enfants ?? [])
            foreach (var enfant in bloc.Enfants?.FirstOrDefault()?.Enfants ?? [])
                d[enfant.Cle!] = enfant;
        return d;
    }

    public static uint? U32(DocumentJson doc, NoeudJson? n)
    {
        var v = doc.Entier(n);
        return v is >= 0 and <= uint.MaxValue ? (uint)v : null;
    }

    public static AnalyseJeu Analyser(DocumentJson doc)
    {
        var r = new AnalyseJeu();
        var code = Blocs(doc, "CodeSaveBlocks");
        LireStats(doc, code, r);
        LireVehicules(doc, code, r);

        foreach (var (id, libelle) in new[]
        {
            ("wanted", "TIMES WANTED"), ("deaths", "TOTAL DEATHS"),
            ("shots", "SHOTS FIRED"), ("fish", "FISHING: FISH CAUGHT")
        })
        {
            var s = r.Stats.FirstOrDefault(x => x.Libelle == libelle && x.Noeud.Genre == GenreJson.Nombre);
            if (s != null) r.Champs.Add(new ChampJeu(id, Traduire(id), s.Noeud, int.MaxValue));
        }
        try
        {
            var m = Jeu.Argent.Lire(doc);
            r.Argent = m.ValeurPoche + m.ValeurCourant + m.ValeurEpargne;
        }
        catch (FormatException) { }
        return r;
    }

    private static string Traduire(string id) => id switch
    {
        "wanted" => "Fois recherché",
        "deaths" => "Morts",
        "shots" => "Coups de feu tirés",
        "fish" => "Poissons pêchés",
        _ => id
    };

    private static void LireStats(DocumentJson doc, Dictionary<string, NoeudJson> code, AnalyseJeu r)
    {
        if (!code.TryGetValue("$0x0635cbd9", out var section)) return;
        var bases = section["$0x50983a95"]?.Colonne;
        var qualifs = section["$0x592f1d24"]?.Colonne;
        var proprios = section["$0xe93457ea"]?.Colonne;
        if (bases == null || qualifs == null || proprios == null) return;

        foreach (var t in section.Enfants!)
        {
            if (t["$0x92f37a48"] == null) continue;
            var valeurs = t["$0x450ce2f0"]?.Colonne;
            var ib = t["$0x92f37a48"]?.Colonne;
            var iq = t["$0x4d20ff5b"]?.Colonne;
            var io = t["$0x46be9d78"]?.Colonne;
            if (valeurs?.Enfants == null || ib == null || iq == null || io == null) continue;

            for (int i = 0; i < valeurs.Enfants.Count; i++)
            {
                uint? b = Indexe(doc, bases, ib, i), q = Indexe(doc, qualifs, iq, i), o = Indexe(doc, proprios, io, i);
                if (b == null || q == null || o == null) continue;
                var noeud = valeurs.Enfants[i];
                string? ecran = Noms.Ecran(b.Value, q.Value, o.Value);
                // Hors menu du jeu : « base · sujet », le sujet sous le nom que lui donne le jeu
                // (animal, boisson, arme, véhicule…) quand on le connaît ; l'interface traduit les deux.
                string libelle = ecran
                    ?? $"{Noms.Base(b.Value) ?? b.Value.ToString("x8")} · {Sujet(q.Value)}";
                string perso = o.Value switch
                {
                    Jason => "Jason",
                    Lucia => "Lucia",
                    Histoire => "Histoire",
                    _ => Noms.Proprio(o.Value) ?? o.Value.ToString("x8")
                };
                r.Stats.Add(new StatJeu(libelle, perso, b.Value, q.Value, o.Value, noeud, ecran != null));

                if (o == Histoire && libelle == "TIME PLAYED") r.TempsJoueMs ??= doc.Entier(noeud);
                if (o == Histoire && libelle == "STORY COMPLETION") r.Histoire ??= doc.Reel(noeud);
                if (o == Histoire && libelle == "100% COMPLETION") r.Global ??= doc.Reel(noeud);
            }
        }
    }

    /// <summary>
    /// Sujet d'une statistique : nom du jeu (animal, boutique, boisson…), sinon objet, sinon
    /// véhicule (modèle ou « &lt;modèle&gt;_base_spec »), sinon nom interne.
    /// </summary>
    private static string Sujet(uint q) =>
        Noms.Casse(Noms.Libelle(q) ?? Noms.Objet(q) ?? Noms.Vehicule(q)) ?? Noms.Qualif(q) ?? q.ToString("x8");

    private static uint? Indexe(DocumentJson doc, NoeudJson table, NoeudJson indices, int i)
    {
        var idx = doc.Entier(indices[i]);
        return idx is >= 0 && idx < int.MaxValue ? U32(doc, table[(int)idx]) : null;
    }

    private static void LireVehicules(DocumentJson doc, Dictionary<string, NoeudJson> code, AnalyseJeu r) =>
        r.Vehicules.AddRange(Vehicules.Lire(doc, code));
}
