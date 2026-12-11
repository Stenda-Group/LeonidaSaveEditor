using System.Text;
using LeonidaSaveEditor.Format;
using LeonidaSaveEditor.Game;

namespace LeonidaSaveEditor;

/// <summary>
/// DevTests sans interface : « LeonidaSaveEditor.exe --essai &lt;dossier vN ou fichier 0&gt; &lt;journal.txt&gt; ».
/// ÉCRIT dans la sauvegarde donnée : ne lui passer qu'une COPIE.
/// </summary>
internal static class DevTests
{
    /// <summary>« --pont &lt;chemin&gt; &lt;journal&gt; » : rejoue les demandes de l'interface, sans rien écrire.</summary>
    public static int Bridge(string chemin, string journal)
    {
        var o = new System.Text.Json.JsonSerializerOptions { WriteIndented = false };
        var p = new Bridge();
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
        var p = new Bridge();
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

    /// <summary>
    /// « --ps5 &lt;fichier 0 Xbox&gt; &lt;dossier&gt; » : fait d'une copie Xbox une sauvegarde PS5 (même chiffré,
    /// version 1, somme et empreinte refaites) en SARC0000 et en memory.dat de 2 Mio, puis vérifie qu'elles se relisent.
    /// </summary>
    public static int VersPs5(string source, string dossier)
    {
        var a = File.ReadAllBytes(source);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(a.AsSpan(4), 1);
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(a.AsSpan(Constants.PositionSommeEntete), Asav.SommeEntete(a));
        Sha256Chain.EmpreinteAsav(a.AsSpan(0, a.Length - 32)).CopyTo(a, a.Length - 32);
        var m = new byte[2 * 1024 * 1024];
        new Random(1).NextBytes(m);   // d'anciens octets après la fin logique, comme sur la console
        a.CopyTo(m, 0);
        Directory.CreateDirectory(dossier);
        File.WriteAllBytes(Path.Combine(dossier, "SARC0000"), a);
        File.WriteAllBytes(Path.Combine(dossier, "memory.dat"), m);
        var x = Asav.Lire(a); var y = Asav.Lire(m);
        if (x.Version != 1 || y.Version != 1 || !x.Jsav.AsSpan().SequenceEqual(y.Jsav)) throw new InvalidOperationException("relecture PS5");
        Console.WriteLine($"ok : v{x.Version}, {a.Length} o et {m.Length} o, JSAV {x.Jsav.Length} o");
        return 0;
    }

    /// <summary>
    /// « --apercu &lt;dossier wwwroot&gt; &lt;fichier&gt; » : sert l'interface depuis le disque sur http://127.0.0.1:8791/
    /// et relaie ses demandes au vrai pont, sur le fichier donné (une COPIE). Pour travailler le design dans un
    /// navigateur : une retouche se voit en rechargeant la page. Jamais lancé par l'application elle-même.
    /// </summary>
    public static int Apercu(string www, string fichier)
    {
        var p = new Bridge { FichierDepart = fichier };
        var o = new System.Text.Json.JsonSerializerOptions { PropertyNamingPolicy = null };
        using var h = new System.Net.HttpListener();
        h.Prefixes.Add("http://127.0.0.1:8791/");
        h.Start();
        Console.WriteLine("Aperçu sur http://127.0.0.1:8791/");
        const string Faux = """
            <script>
            // Aperçu de développement : remplace le WebView2 par des demandes HTTP au vrai pont.
            (() => { const l = [], q = new URLSearchParams(location.search); window.chrome = { webview: {
              addEventListener: (t, f) => l.push(f),
              postMessage: m => fetch('/pont', { method: 'POST', body: JSON.stringify(m) }).then(r => r.json()).then(d => {
                if (m.action === 'demarrer' && d.ok) { if (q.get('langue')) d.donnees.langue = q.get('langue'); if (q.get('demo')) d.donnees.demo = true; }
                l.forEach(f => f({ data: d }));
              }),
              postMessageWithAdditionalObjects: m => {} } }; })();
            </script>
            """;
        while (true)
        {
            var c = h.GetContext();
            try
            {
                byte[] corps; string type;
                if (c.Request.Url!.AbsolutePath == "/pont")
                {
                    var m = (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(new StreamReader(c.Request.InputStream).ReadToEnd())!;
                    var rid = m["rid"]?.GetValue<long>() ?? 0;
                    object rep;
                    try { rep = new { rid, ok = true, donnees = p.Traiter(m["action"]!.GetValue<string>(), m) }; }
                    catch (BridgeError ex) { rep = new { rid, ok = false, code = ex.Code, detail = ex.Detail }; }
                    catch (Exception ex) { rep = new { rid, ok = false, code = "erreur_inattendue", detail = ex.Message }; }
                    corps = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(rep, o); type = "application/json";
                }
                else
                {
                    var rel = Uri.UnescapeDataString(c.Request.Url.AbsolutePath.TrimStart('/'));
                    if (rel == "") rel = "index.html";
                    var f = Path.GetFullPath(Path.Combine(www, rel));
                    if (!f.StartsWith(Path.GetFullPath(www)) || !File.Exists(f)) { c.Response.StatusCode = 404; c.Response.Close(); continue; }
                    corps = File.ReadAllBytes(f);
                    if (rel == "index.html") corps = Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(corps).Replace("<head>", "<head>" + Faux));
                    type = Path.GetExtension(f) switch
                    {
                        ".html" => "text/html; charset=utf-8", ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8",
                        ".svg" => "image/svg+xml", ".png" => "image/png", ".jpg" => "image/jpeg", ".webp" => "image/webp", ".ttf" => "font/ttf",
                        ".json" => "application/json", _ => "application/octet-stream"
                    };
                    c.Response.Headers["Cache-Control"] = "no-store";
                }
                c.Response.ContentType = type;
                c.Response.OutputStream.Write(corps);
            }
            catch (Exception ex) { Console.WriteLine(ex.Message); }
            c.Response.Close();
        }
    }

    /// <summary>Vide tous les inventaires (ligne, parent, objet, emplacement, quantité) pour étude.</summary>
    public static int Inventaires(string chemin, string journal)
    {
        var sb = new StringBuilder();
        var e = SaveSlot.Ouvrir(chemin);
        var doc = e.Jsav.Document;
        var places = new Dictionary<uint, string>();
        using (var r = new StreamReader(System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("Names.slots.tsv")!))
        {
            r.ReadLine();
            string? l;
            while ((l = r.ReadLine()) != null) { var c = l.Split('\t'); places[Convert.ToUInt32(c[0], 16)] = c[1]; }
        }
        var invs = Money.Inventaires(doc);
        for (int k = 0; k < invs.Count; k++)
        {
            var inv = invs[k];
            sb.AppendLine($"=== inventaire {k} : {inv.Lignes.Count} lignes, proprio {CheminCle(inv.Proprio)}");
            foreach (var l in inv.Lignes)
            {
                uint h = unchecked((uint)l.Objet), p = unchecked((uint)l.Place);
                string eq = doc.Texte(inv.Colonnes[Money.Equipe][l.N]);
                sb.AppendLine($"{l.N,4} par={l.Parent?.ToString() ?? "-",4} {h:x8} {Names.NomObjet(h) ?? "?"} [{Names.Objet(h)}] place={places.GetValueOrDefault(p, p.ToString("x8"))} q={l.Quantite} eq={eq} ins={l.Inscrite}");
            }
        }
        File.WriteAllText(journal, sb.ToString());
        return 0;
    }

    private static string CheminCle(JsonTreeNode n)
    {
        var parts = new List<string>();
        for (var x = n; x?.Parent != null; x = x.Parent) parts.Add(x.Cle != null ? Names.Cle(x.Cle) ?? x.Cle : $"[{x.Indice}]");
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
            var e = SaveSlot.Ouvrir(chemin);
            Log($"Ouvert : {e.Asav.Titre} ({e.Asav.EnregistreLe:g}), ASAV v{e.Asav.Version}, JSAV {e.Asav.Jsav.Length} o, blocs {e.Jsav.NombreCode}+{e.Jsav.NombreScript}, conteneur {e.NomConteneur} complet={e.DansConteneur}");
            Log("Avertissement en-tête : " + (e.AvertissementEntete ?? "aucun"));

            // 1. Aller-retour sans modification.
            var a2 = e.Asav.Reconstruire(e.Jsav.Reconstruire());
            Log($"Aller-retour sans modification : {(a2.AsSpan().SequenceEqual(e.Asav.Brut) ? "identique" : "DIFFÉRENT")}");
            var lz = Lz4Block.Compresser(e.Asav.Jsav);
            Log($"LZ4 maison : {lz.Length} o, relu {(Lz4Block.Decompresser(lz, e.Asav.Jsav.Length).AsSpan().SequenceEqual(e.Asav.Jsav) ? "OK" : "FAUX")}");

            // 2. SaveReader.
            var a = SaveReader.Analyser(e.Jsav.Document);
            Log($"Histoire {a.Histoire} %, global {a.Global} %, temps {a.TempsJoueMs} ms, stats {a.Stats.Count}, véhicules {a.Vehicles.Count}");
            foreach (var c in a.Champs) Log($"  {c.Libelle} = {e.Jsav.Document.Texte(c.Noeud)}");
            foreach (var v in a.Vehicles) Log($"  {v.Model} — {v.Plaque}");
            var m = Money.Lire(e.Jsav.Document);
            Log($"Money : poche {m.ValeurPoche}, courant {m.ValeurCourant} (capacité {m.CapaciteCourant}), épargne {m.ValeurEpargne} (capacité {m.CapaciteEpargne})");

            // 3. Modifications : une statistique et l'argent au-delà des boîtes existantes.
            var morts = a.Champs.First(c => c.Id == "deaths");
            e.Jsav.Document.Modifier(morts.Noeud, "0");
            Money.Appliquer(e, 19_999, 1_999_999, 1_000_000);
            var m2 = Money.Lire(e.Jsav.Document);
            Log($"Après Appliquer (mémoire) : poche {m2.ValeurPoche}, courant {m2.ValeurCourant} (capacité {m2.CapaciteCourant}), épargne {m2.ValeurEpargne} (capacité {m2.CapaciteEpargne})");

            // Inventory : une quantité modifiée, un objet ajouté. Véhicule : nouvelle plaque.
            var objs = Items.Lire(e.Jsav.Document);
            foreach (var o in objs) Log($"  inv{o.Inv} {o.Libelle} ({o.Famille}) = {o.Quantite}");
            var biere = objs.First(o => o.Famille == "boissons");
            e.Jsav.Document.Modifier(biere.Noeud, "42");
            var pistolet = Names.TousLesObjets.First(kv => kv.Value == "ammo_pistol").Key;
            Items.Ajouter(e, objs.First(o => o.Famille == "munitions").Inv, pistolet, 250);
            if (Vehicles.Lire(e.Jsav.Document).FirstOrDefault(Vehicles.PlaqueModifiable) is { } range)
                Vehicles.ModifierPlaque(e.Jsav.Document, range.Index, "LEONIDA");
            if (Vehicles.Lire(e.Jsav.Document) is var vs && vs.FirstOrDefault(v => v.Actif) is { } perso && vs.FirstOrDefault(Vehicles.PeutRemplacer) is { } autre)
                Vehicles.RemplacerPersonnel(e, perso.Index, autre.Index);
            foreach (var v in Vehicles.Lire(e.Jsav.Document)) Log($"  véhicule {v.Index} {v.Model} « {v.Plaque} » perso={v.Personnel} actif={v.Actif}");

            string copies = Path.Combine(Path.GetTempPath(), "LeonidaSaveEditor-essai-copies");
            string copie = e.Enregistrer(copies);
            Log($"Enregistré ; copie de sécurité : {copie}");

            var e2 = SaveSlot.Ouvrir(chemin);
            var m3 = Money.Lire(e2.Jsav.Document);
            var a3 = SaveReader.Analyser(e2.Jsav.Document);
            Log($"Relu du disque : poche {m3.ValeurPoche}, courant {m3.ValeurCourant}, épargne {m3.ValeurEpargne}, morts {e2.Jsav.Document.Texte(a3.Champs.First(c => c.Id == "deaths").Noeud)}");
            Log("Avertissement en-tête après écriture : " + (e2.AvertissementEntete ?? "aucun"));
            foreach (var o in Items.Lire(e2.Jsav.Document).Where(o => o.Famille is "munitions" || o.Quantite == 42)) Log($"  relu inv{o.Inv} {o.Libelle} = {o.Quantite}");
            foreach (var v in Vehicles.Lire(e2.Jsav.Document)) Log($"  relu véhicule {v.Index} {v.Model} « {v.Plaque} »");
            Log($"Taille : {e.Asav.Brut.Length} → fichier 0 = {new FileInfo(e2.Fichier0).Length}");

            // 4. La copie de sécurité se rouvre et redonne l'original.
            var orig = SaveSlot.Ouvrir(Path.Combine(copie, "0"));
            Log($"Copie de sécurité relue : poche {Money.Lire(orig.Jsav.Document).ValeurPoche}");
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
