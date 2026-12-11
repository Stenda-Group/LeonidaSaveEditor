using System.Text;
using LeonidaSaveEditor.Format;
using LeonidaSaveEditor.Jeu;

namespace LeonidaSaveEditor;

/// <summary>
/// Essais sans interface : « LeonidaSaveEditor.exe --essai &lt;dossier vN ou fichier 0&gt; &lt;journal.txt&gt; ».
/// ÉCRIT dans la sauvegarde donnée : ne lui passer qu'une COPIE.
/// </summary>
internal static class Essais
{
    /// <summary>« --pont &lt;chemin&gt; &lt;journal&gt; » : rejoue les demandes de l'interface, sans rien écrire.</summary>
    public static int Pont(string chemin, string journal)
    {
        var o = new System.Text.Json.JsonSerializerOptions { WriteIndented = false };
        var p = new Pont();
        var sb = new StringBuilder();
        try
        {
            string J(object x) => System.Text.Json.JsonSerializer.Serialize(x, o);
            var etat = System.Text.Json.Nodes.JsonNode.Parse(J(p.Traiter("ouvrir", new() { ["chemin"] = chemin })))!;
            sb.AppendLine("racine " + etat["racine"]);
            var r = J(p.Traiter("enfants", new() { ["id"] = etat["racine"]!.GetValue<long>(), ["debut"] = 0 }));
            sb.AppendLine(r[..Math.Min(1500, r.Length)]);
        }
        catch (Exception ex) { sb.AppendLine("ÉCHEC : " + ex); }
        File.WriteAllText(journal, sb.ToString());
        return 0;
    }

    /// <summary>
    /// Enchaîne des actions du pont lues dans un fichier JSON ([{ "action": …, … }, …]) et journalise
    /// leurs réponses (tronquées à « max » caractères, 4000 par défaut). Écrit seulement si on lui demande « enregistrer ».
    /// </summary>
    public static int Appels(string fichier, string journal)
    {
        var o = new System.Text.Json.JsonSerializerOptions { WriteIndented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        var p = new Pont();
        var sb = new StringBuilder();
        foreach (var n in System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(fichier))!.AsArray())
        {
            var m = n!.AsObject();
            string action = m["action"]!.GetValue<string>();
            int max = m["max"]?.GetValue<int>() ?? 4000;
            try
            {
                var r = System.Text.Json.JsonSerializer.Serialize(p.Traiter(action, m), o);
                sb.AppendLine($"== {action} ({r.Length} car.)").AppendLine(r[..Math.Min(max, r.Length)]);
            }
            catch (Exception ex) { sb.AppendLine($"== {action} ÉCHEC : {ex.GetType().Name} {ex.Message}"); }
        }
        File.WriteAllText(journal, sb.ToString());
        return 0;
    }

    /// <summary>Vide tous les inventaires (ligne, parent, objet, emplacement, quantité) pour étude.</summary>
    public static int Inventaires(string chemin, string journal)
    {
        var sb = new StringBuilder();
        var e = Emplacement.Ouvrir(chemin);
        var doc = e.Jsav.Document;
        var places = new Dictionary<uint, string>();
        using (var r = new StreamReader(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Noms.slots.tsv")!))
        {
            r.ReadLine();
            string? l;
            while ((l = r.ReadLine()) != null) { var c = l.Split('\t'); places[Convert.ToUInt32(c[0], 16)] = c[1]; }
        }
        var invs = Argent.Inventaires(doc);
        for (int k = 0; k < invs.Count; k++)
        {
            var inv = invs[k];
            sb.AppendLine($"=== inventaire {k} : {inv.Lignes.Count} lignes, proprio {CheminCle(inv.Proprio)}");
            foreach (var l in inv.Lignes)
            {
                uint h = unchecked((uint)l.Objet), p = unchecked((uint)l.Place);
                string eq = doc.Texte(inv.Colonnes[Argent.Equipe][l.N]);
                sb.AppendLine($"{l.N,4} par={l.Parent?.ToString() ?? "-",4} {h:x8} {Noms.NomObjet(h) ?? "?"} [{Noms.Objet(h)}] place={places.GetValueOrDefault(p, p.ToString("x8"))} q={l.Quantite} eq={eq} ins={l.Inscrite}");
            }
        }
        File.WriteAllText(journal, sb.ToString());
        return 0;
    }

    private static string CheminCle(NoeudJson n)
    {
        var parts = new List<string>();
        for (var x = n; x?.Parent != null; x = x.Parent) parts.Add(x.Cle != null ? Noms.Cle(x.Cle) ?? x.Cle : $"[{x.Indice}]");
        parts.Reverse();
        return string.Join("/", parts);
    }

    public static int Lancer(string chemin, string journal)
    {
        var sb = new StringBuilder();
        void Log(string s) => sb.AppendLine(s);
        int code = 0;
        try
        {
            var e = Emplacement.Ouvrir(chemin);
            Log($"Ouvert : {e.Asav.Titre} ({e.Asav.EnregistreLe:g}), ASAV v{e.Asav.Version}, JSAV {e.Asav.Jsav.Length} o, blocs {e.Jsav.NombreCode}+{e.Jsav.NombreScript}, conteneur {e.NomConteneur} complet={e.DansConteneur}");
            Log("Avertissement en-tête : " + (e.AvertissementEntete ?? "aucun"));

            // 1. Aller-retour sans modification.
            var a2 = e.Asav.Reconstruire(e.Jsav.Reconstruire());
            Log($"Aller-retour sans modification : {(a2.AsSpan().SequenceEqual(e.Asav.Brut) ? "identique" : "DIFFÉRENT")}");
            var lz = Lz4Bloc.Compresser(e.Asav.Jsav);
            Log($"LZ4 maison : {lz.Length} o, relu {(Lz4Bloc.Decompresser(lz, e.Asav.Jsav.Length).AsSpan().SequenceEqual(e.Asav.Jsav) ? "OK" : "FAUX")}");

            // 2. Lecture.
            var a = Lecture.Analyser(e.Jsav.Document);
            Log($"Histoire {a.Histoire} %, global {a.Global} %, temps {a.TempsJoueMs} ms, stats {a.Stats.Count}, véhicules {a.Vehicules.Count}");
            foreach (var c in a.Champs) Log($"  {c.Libelle} = {e.Jsav.Document.Texte(c.Noeud)}");
            foreach (var v in a.Vehicules) Log($"  {v.Modele} — {v.Plaque}");
            var m = Argent.Lire(e.Jsav.Document);
            Log($"Argent : poche {m.ValeurPoche}, courant {m.ValeurCourant} (capacité {m.CapaciteCourant}), épargne {m.ValeurEpargne} (capacité {m.CapaciteEpargne})");

            // 3. Modifications : une statistique et l'argent au-delà des boîtes existantes.
            var morts = a.Champs.First(c => c.Id == "deaths");
            e.Jsav.Document.Modifier(morts.Noeud, "0");
            Argent.Appliquer(e, 19_999, 1_999_999, 1_000_000);
            var m2 = Argent.Lire(e.Jsav.Document);
            Log($"Après Appliquer (mémoire) : poche {m2.ValeurPoche}, courant {m2.ValeurCourant} (capacité {m2.CapaciteCourant}), épargne {m2.ValeurEpargne} (capacité {m2.CapaciteEpargne})");

            // Inventaire : une quantité modifiée, un objet ajouté. Véhicule : nouvelle plaque.
            var objs = Objets.Lire(e.Jsav.Document);
            foreach (var o in objs) Log($"  inv{o.Inv} {o.Libelle} ({o.Famille}) = {o.Quantite}");
            var biere = objs.First(o => o.Famille == "boissons");
            e.Jsav.Document.Modifier(biere.Noeud, "42");
            var pistolet = Noms.TousLesObjets.First(kv => kv.Value == "ammo_pistol").Key;
            Objets.Ajouter(e, objs.First(o => o.Famille == "munitions").Inv, pistolet, 250);
            Vehicules.ModifierPlaque(e.Jsav.Document, 0, "LEONIDA");
            foreach (var v in Vehicules.Lire(e.Jsav.Document)) Log($"  véhicule {v.Index} {v.Modele} « {v.Plaque} » perso={v.Personnel}");

            string copies = Path.Combine(Path.GetTempPath(), "LeonidaSaveEditor-essai-copies");
            string copie = e.Enregistrer(copies);
            Log($"Enregistré ; copie de sécurité : {copie}");

            var e2 = Emplacement.Ouvrir(chemin);
            var m3 = Argent.Lire(e2.Jsav.Document);
            var a3 = Lecture.Analyser(e2.Jsav.Document);
            Log($"Relu du disque : poche {m3.ValeurPoche}, courant {m3.ValeurCourant}, épargne {m3.ValeurEpargne}, morts {e2.Jsav.Document.Texte(a3.Champs.First(c => c.Id == "deaths").Noeud)}");
            Log("Avertissement en-tête après écriture : " + (e2.AvertissementEntete ?? "aucun"));
            foreach (var o in Objets.Lire(e2.Jsav.Document).Where(o => o.Famille is "munitions" || o.Quantite == 42)) Log($"  relu inv{o.Inv} {o.Libelle} = {o.Quantite}");
            foreach (var v in Vehicules.Lire(e2.Jsav.Document)) Log($"  relu véhicule {v.Index} {v.Modele} « {v.Plaque} »");
            Log($"Taille : {e.Asav.Brut.Length} → fichier 0 = {new FileInfo(e2.Fichier0).Length}");

            // 4. La copie de sécurité se rouvre et redonne l'original.
            var orig = Emplacement.Ouvrir(Path.Combine(copie, "0"));
            Log($"Copie de sécurité relue : poche {Argent.Lire(orig.Jsav.Document).ValeurPoche}");
        }
        catch (Exception ex)
        {
            Log("ÉCHEC : " + ex);
            code = 1;
        }
        File.WriteAllText(journal, sb.ToString());
        return code;
    }
}
