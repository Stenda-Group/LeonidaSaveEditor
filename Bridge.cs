using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using LeonidaSaveEditor.Format;
using LeonidaSaveEditor.Game;

namespace LeonidaSaveEditor;

/// <summary>Erreur rendue à l'interface : un code traduit par elle, et un détail technique.</summary>
internal sealed class BridgeError(string code, string? detail = null) : Exception(detail ?? code)
{
    public string Code { get; } = code;
    public string? Detail { get; } = detail;
}

/// <summary>
/// Tout ce que l'interface web peut demander. Chaque action reçoit l'objet JSON
/// du message et rend un objet sérialisable. Aucune dépendance à WebView2 :
/// ce pont se teste seul (voir DevTests).
/// </summary>
internal sealed class Bridge
{
    private readonly AppSettings _param = AppSettings.Charger();
    private SaveSlot? _e;
    private SaveAnalysis? _analyse;
    private List<GameItem> _objets = [];
    private List<GameWeapon> _armes = [];
    private readonly Dictionary<int, JsonTreeNode> _noeuds = [];
    private readonly Dictionary<JsonTreeNode, int> _ids = [];

    public Func<string?>? ChoisirDossier { get; set; }
    public Func<string?>? ChoisirFichier { get; set; }
    public Func<string, string?>? ChoisirExport { get; set; }

    public object Traiter(string action, JsonObject m) => action switch
    {
        "demarrer" => Demarrer(),
        "langue" => Langue(Txt(m, "langue")),
        "chercherPc" => ChercherPc(),
        "ajouterDossier" => AjouterDossier(),
        "choisirFichier" => ChoisirFichier?.Invoke() is { } f ? Ouvrir(f) : new { annule = true },
        "ouvrir" => Ouvrir(Txt(m, "chemin")),
        "fermer" => Fermer(),
        "etat" => Etat(),
        "argent" => ModifierArgent(m),
        "stat" => ModifierStat(m),
        "enfants" => Enfants(m),
        "objet" => ModifierObjet(m),
        "catalogue" => Items.Catalogue().Select(o => new { h = o.Hash, nom = o.Nom, l = o.Libelle, f = o.Famille, max = Items.Max(o.Famille, o.Nom) }).ToList(),
        "ajouterObjet" => AjouterObjet(m),
        "plaque" => ModifierPlaque(m),
        "personnel" => RemplacerPersonnel(m),
        "accessoires" => Accessoires(m),
        "accessoire" => ChangerAccessoire(m),
        "catalogueArmes" => Weapons.Catalogue().Select(a => new { h = a.Hash, nom = a.Nom, cle = a.Cle, l = a.Libelle }).ToList(),
        "lieuArme" => ChangerLieuArme(m),
        "donnerArme" => DonnerArme(m),
        "garage" => PiecesVehicule(m),
        "piece" => ChangerPiece(m),
        "noeud" => ModifierNoeud(m),
        "annulerUn" => AnnulerUn(m),
        "annuler" => Annuler(),
        "enregistrer" => Enregistrer(),
        "dossierCopies" => OuvrirDansExplorateur(AppSettings.DossierCopies),
        "montrer" => OuvrirDansExplorateur(_e?.Dossier ?? throw new BridgeError("aucune_sauvegarde")),
        "exporterJson" => ExporterJson(),
        _ => throw new BridgeError("action_inconnue", action)
    };

    private static string Txt(JsonObject m, string cle) =>
        m[cle]?.GetValue<string>() ?? throw new BridgeError("parametre_manquant", cle);

    private static long Lng(JsonObject m, string cle)
    {
        var n = m[cle] ?? throw new BridgeError("parametre_manquant", cle);
        if (n.GetValueKind() == JsonValueKind.Number && long.TryParse(n.ToJsonString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var e)) return e;
        return long.TryParse(n.GetValue<string>().Replace(" ", ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out var v)
            ? v : throw new BridgeError("nombre_invalide", cle);
    }

    // ---- Démarrage et réglages ----

    /// <summary>Fichier donné au lancement, ouvert par la page dès qu'elle est prête.</summary>
    public string? FichierDepart { get; set; }
    public bool Demo { get; set; }

    private object Demarrer() => new
    {
        fichier = FichierDepart,
        demo = Demo,
        version = typeof(Bridge).Assembly.GetName().Version?.ToString(3),
        langue = _param.Langue,
        langueSysteme = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName,
        copies = AppSettings.DossierCopies
    };

    private object Langue(string langue)
    {
        _param.Langue = langue;
        _param.Enregistrer();
        return new { ok = true };
    }

    // ---- PC : recherche automatique ----

    private object ChercherPc()
    {
        var dossiers = PcSearch.Chercher(_param.Dossiers, TimeSpan.FromSeconds(12));
        foreach (var d in dossiers)
            if (!_param.Dossiers.Contains(d, StringComparer.OrdinalIgnoreCase)) _param.Dossiers.Add(d);
        _param.Dossiers.RemoveAll(d => !Directory.Exists(d));
        _param.Enregistrer();

        var slots = new List<object>();
        foreach (var saves in dossiers)
            foreach (var f in SaveSlot.Conteneurs(saves))
            {
                try
                {
                    var e = SaveSlot.Ouvrir(f);
                    slots.Add(Resume(e, SaveReader.Analyser(e.Jsav.Document)));
                }
                catch (Exception ex)
                {
                    slots.Add(new { chemin = f, conteneur = Path.GetFileName(Path.GetDirectoryName(Path.GetDirectoryName(f))), erreur = ex.Message });
                }
            }
        return new { dossiers, slots, jeuOuvert = PcSearch.JeuOuvert() };
    }

    private object AjouterDossier()
    {
        var d = ChoisirDossier?.Invoke();
        if (d == null) return new { annule = true };
        var saves = PcSearch.SavesSous(d).ToList();
        if (saves.Count == 0 && SaveSlot.Conteneurs(d).Count > 0) saves.Add(d);
        if (saves.Count == 0) throw new BridgeError("dossier_sans_sauvegarde", d);
        foreach (var s in saves)
            if (!_param.Dossiers.Contains(s, StringComparer.OrdinalIgnoreCase)) _param.Dossiers.Add(s);
        _param.Enregistrer();
        return ChercherPc();
    }

    /// <summary>Ce qu'on montre d'un slot dans la liste, comme le menu de chargement du jeu.</summary>
    private static object Resume(SaveSlot e, SaveAnalysis a)
    {
        string titre = e.Asav.Titre;
        bool auto = titre.StartsWith("(Auto)", StringComparison.OrdinalIgnoreCase);
        string mission = auto ? titre[6..].Trim() : titre;
        return new
        {
            chemin = e.Fichier0,
            conteneur = e.NomConteneur,
            titre,
            mission,
            auto,
            date = e.Asav.EnregistreLe.ToString("o"),
            histoire = a.Histoire,
            global = a.Global,
            tempsMs = a.TempsJoueMs,
            argent = a.Money,
            plateforme = e.Asav.Version == 2 ? "xbox" : "ps5"
        };
    }

    // ---- Ouverture d'une sauvegarde ----

    private object Ouvrir(string chemin)
    {
        try
        {
            _e = SaveSlot.Ouvrir(chemin);
        }
        catch (FormatException ex) { throw new BridgeError("fichier_invalide", ex.Message); }
        catch (IOException ex) { throw new BridgeError("fichier_illisible", ex.Message); }
        catch (UnauthorizedAccessException ex) { throw new BridgeError("fichier_illisible", ex.Message); }
        Rafraichir();
        return Etat();
    }

    private object Fermer()
    {
        _e = null; _analyse = null; _noeuds.Clear(); _ids.Clear();
        return new { ok = true };
    }

    /// <summary>Relit l'analyse : après un changement de structure, les nœuds d'avant ne valent plus.</summary>
    private void Rafraichir()
    {
        _analyse = SaveReader.Analyser(Doc);
        try { _objets = Items.Lire(Doc); } catch (FormatException) { _objets = []; }
        try { _armes = Weapons.Lire(Doc); } catch (FormatException) { _armes = []; }
        _noeuds.Clear();
        _ids.Clear();
    }

    private SaveSlot E => _e ?? throw new BridgeError("aucune_sauvegarde");
    private JsonTree Doc => E.Jsav.Document;

    private int Id(JsonTreeNode n)
    {
        if (_ids.TryGetValue(n, out var id)) return id;
        id = _ids.Count + 1;
        _ids[n] = id;
        _noeuds[id] = n;
        return id;
    }

    private object Etat()
    {
        var e = E;
        var a = _analyse ??= SaveReader.Analyser(Doc);
        object argent;
        try
        {
            var m = Money.Lire(Doc);
            argent = new
            {
                ok = true,
                poche = m.ValeurPoche, courant = m.ValeurCourant, epargne = m.ValeurEpargne,
                maxPoche = Money.MaxPoche, maxCourant = Money.MaxCourant, maxEpargne = Money.MaxEpargne,
                capaciteCourant = m.CapaciteCourant, capaciteEpargne = m.CapaciteEpargne
            };
        }
        catch (FormatException ex) { argent = new { ok = false, detail = ex.Message }; }

        return new
        {
            resume = Resume(e, a),
            fichier = e.Fichier0,
            conteneurComplet = e.DansConteneur,
            avertissement = e.AvertissementEntete,
            argent,
            activite = a.Champs.Select(c => new { id = c.Id, stat = a.Stats.FindIndex(s => s.Noeud == c.Noeud), valeur = Doc.Texte(c.Noeud) }),
            stats = a.Stats.Select((s, i) => new
            {
                i,
                l = s.Libelle,
                p = s.Personnage,
                v = Doc.Texte(s.Noeud),
                g = Genre(s.Noeud),
                m = Doc.EstModifie(s.Noeud),
                e = s.Ecran,
                n = s.Ecran ? Favori(s.Noeud) : null
            }),
            vehicules = a.Vehicles.Select(v => new
            {
                i = v.Index, modele = v.Model, plaque = v.Plaque, plaqueModifiable = Vehicles.PlaqueModifiable(v), perso = v.Personnel,
                actif = v.Actif, remplace = Vehicles.PeutRemplacer(v),
                h = Garage.ModeleDe(v.ModeleHash).ToString("x8"), cle = Garage.Model(v.ModeleHash)
            }),
            objets = _objets.Select((o, i) => new
            {
                i, inv = o.Inv, nom = o.Nom, l = o.Libelle, f = o.Famille, q = Doc.Texte(o.Noeud), max = Items.Max(o.Famille, o.Nom), m = Doc.EstModifie(o.Noeud)
            }),
            inventaires = _objets.Select(o => o.Inv).Concat(_armes.Select(x => x.Inv)).Distinct().Order().ToList(),
            persos = PersosInventaires(),
            armes = _armes.Select((x, i) => new
            {
                i, inv = x.Inv, h = x.Hash, nom = x.Nom, cle = x.Cle, l = x.Libelle, lieu = x.Lieu, porte = Weapons.PortableSurSoi(x.Cle),
                mods = x.Mods.Select(md =>
                {
                    uint h = uint.Parse(Doc.Texte(md.Noeud), CultureInfo.InvariantCulture);
                    var n = Names.NomObjet(h);
                    return new { ligne = md.Line, partie = md.Partie, h, l = Weapons.LibellePiece(h, n, x.Cle), m = Doc.EstModifie(md.Noeud) };
                })
            }),
            perso = Perso(),
            meta = Meta(e),
            racine = Id(Doc.Racine),
            modifs = Modifs(),
            enAttente = e.ADesModifications,
            jeuOuvert = e.DansConteneur && PcSearch.JeuOuvert()
        };
    }

    /// <summary>
    /// Les « préférés » du menu (arme, boisson, boutique…) sont rangés sous le hachage de
    /// l'objet : on le nomme quand on le connaît.
    /// </summary>
    private string? Favori(JsonTreeNode n)
    {
        if (n.Genre != JsonKind.Nombre || Doc.Entier(n) is not long v || v < 65536 || v > uint.MaxValue) return null;
        uint h = (uint)v;
        return Names.Casse(Names.Objet(h) ?? Names.Libelle(h) ?? Names.Vehicule(h));
    }

    /// <summary>Fiche du fichier, pour le Résumé (lecture seule).</summary>
    private static object Meta(SaveSlot e)
    {
        int copies = 0;
        try
        {
            if (Directory.Exists(AppSettings.DossierCopies))
                copies = Directory.GetDirectories(AppSettings.DossierCopies).Count(d => Path.GetFileName(d).Contains("_" + e.NomConteneur + "_"));
        }
        catch (IOException) { }
        long taille = 0;
        try { taille = new FileInfo(e.Fichier0).Length; } catch (IOException) { }
        return new
        {
            taille,
            jsav = e.Asav.Jsav.Length,
            blocs = e.Jsav.NombreCode + e.Jsav.NombreScript,
            asav = e.Asav.Version,
            version = Path.GetFileName(e.Dossier),
            copies,
            dossierCopies = AppSettings.DossierCopies
        };
    }

    private static string Genre(JsonTreeNode n) => n.Genre switch
    {
        JsonKind.Vrai or JsonKind.Faux => "bool",
        JsonKind.Texte => "texte",
        JsonKind.Nombre => "nombre",
        JsonKind.Objet => "objet",
        JsonKind.Tableau => "tableau",
        _ => "nul"
    };

    private object Modifs() => Doc.Modifs
        .Where(kv => kv.Key.EstPrimitif)
        .Select(kv => new
        {
            id = Id(kv.Key),
            chemin = CheminLisible(kv.Key),
            avant = Doc.TexteOriginal(kv.Key),
            apres = Doc.Texte(kv.Key)
        }).ToList();

    private static string CheminLisible(JsonTreeNode n)
    {
        var parts = new List<string>();
        for (var x = n; x?.Parent != null; x = x.Parent)
            parts.Add(x.Cle != null ? Names.Cle(x.Cle) ?? x.Cle : $"[{x.Indice}]");
        parts.Reverse();
        return string.Join(" › ", parts.Skip(Math.Max(0, parts.Count - 4)));
    }

    // ---- Modifications ----

    private object ModifierArgent(JsonObject m)
    {
        long poche = Lng(m, "poche"), courant = Lng(m, "courant"), epargne = Lng(m, "epargne");
        try
        {
            Money.Appliquer(E, poche, courant, epargne);
        }
        catch (ArgumentOutOfRangeException ex) { throw new BridgeError("montant_hors_limite", ex.ParamName); }
        catch (FormatException ex) { throw new BridgeError("argent_non_reconnu", ex.Message); }
        catch (InvalidOperationException ex) { throw new BridgeError(ex.Message == "poche_ambigue" ? ex.Message : "argent_refuse", ex.Message); }
        Rafraichir();
        return Etat();
    }

    private object ModifierStat(JsonObject m)
    {
        var a = _analyse ?? throw new BridgeError("aucune_sauvegarde");
        int i = (int)Lng(m, "i");
        if (i < 0 || i >= a.Stats.Count) throw new BridgeError("parametre_manquant", "i");
        return Modifier(a.Stats[i].Noeud, Txt(m, "valeur"));
    }

    private object ModifierNoeud(JsonObject m)
    {
        if (!_noeuds.TryGetValue((int)Lng(m, "id"), out var n)) throw new BridgeError("noeud_inconnu");
        return Modifier(n, Txt(m, "valeur"));
    }

    private object Modifier(JsonTreeNode n, string valeur)
    {
        try { Doc.Modifier(n, valeur); }
        catch (FormatException ex) { throw new BridgeError("valeur_invalide", ex.Message); }
        catch (InvalidOperationException ex) { throw new BridgeError("valeur_invalide", ex.Message); }
        return new { valeur = Doc.Texte(n), modifie = Doc.EstModifie(n), modifs = Modifs(), enAttente = E.ADesModifications };
    }

    private object AnnulerUn(JsonObject m)
    {
        if (!_noeuds.TryGetValue((int)Lng(m, "id"), out var n)) throw new BridgeError("noeud_inconnu");
        Doc.Annuler(n);
        return Etat();
    }

    private object Annuler()
    {
        E.ToutAnnuler();
        Rafraichir();
        return Etat();
    }

    private object Enfants(JsonObject m)
    {
        if (!_noeuds.TryGetValue((int)Lng(m, "id"), out var n)) throw new BridgeError("noeud_inconnu");
        int debut = m["debut"] == null ? 0 : (int)Lng(m, "debut");
        var enfants = n.Enfants ?? [];
        return new
        {
            total = enfants.Count,
            debut,
            enfants = enfants.Skip(debut).Take(200).Select(c => new
            {
                id = Id(c),
                cle = c.Cle ?? $"[{c.Indice}]",
                nom = Names.Cle(c.Cle),
                g = Genre(c),
                v = c.EstPrimitif ? Doc.Texte(c) : null,
                n = c.Enfants?.Count ?? 0,
                m = Doc.EstModifie(c)
            })
        };
    }

    // ---- Inventory, personnages, véhicules ----

    private object ModifierObjet(JsonObject m)
    {
        int i = (int)Lng(m, "i");
        if (i < 0 || i >= _objets.Count) throw new BridgeError("parametre_manquant", "i");
        var o = _objets[i];
        long q = Lng(m, "valeur");
        if (q < 0 || q > Items.Max(o.Famille, o.Nom)) throw new BridgeError("montant_hors_limite", o.Nom);
        return Modifier(o.Noeud, q.ToString(CultureInfo.InvariantCulture));
    }

    private object AjouterObjet(JsonObject m)
    {
        try { Items.Ajouter(E, (int)Lng(m, "inv"), (uint)Lng(m, "h"), Lng(m, "quantite")); }
        catch (ArgumentOutOfRangeException) { throw new BridgeError("montant_hors_limite"); }
        catch (ArgumentException ex) { throw new BridgeError("objet_refuse", ex.Message); }
        catch (InvalidOperationException ex) { throw new BridgeError("objet_" + ex.Message); }
        catch (FormatException ex) { throw new BridgeError("objet_refuse", ex.Message); }
        Rafraichir();
        return Etat();
    }

    private object Accessoires(JsonObject m)
    {
        int i = (int)Lng(m, "i");
        if (i < 0 || i >= _armes.Count) throw new BridgeError("parametre_manquant", "i");
        return Weapons.Accessoires(_armes[i].Cle, Txt(m, "partie")).Select(a => new { h = a.Hash, l = a.Libelle }).ToList();
    }

    private object ChangerAccessoire(JsonObject m)
    {
        int i = (int)Lng(m, "i");
        if (i < 0 || i >= _armes.Count) throw new BridgeError("parametre_manquant", "i");
        JsonTreeNode n;
        try { n = Weapons.AccessoireAChanger(Doc, _armes[i].Inv, (int)Lng(m, "ligne"), (uint)Lng(m, "h")); }
        catch (ArgumentException ex) { throw new BridgeError("objet_refuse", ex.Message); }
        return Modifier(n, ((uint)Lng(m, "h")).ToString(CultureInfo.InvariantCulture));
    }

    private Dictionary<int, string> PersosInventaires()
    {
        try
        {
            var invs = Money.Inventaires(Doc);
            return Enumerable.Range(0, invs.Count).Select(i => (i, n: Weapons.Personnage(Doc, invs[i])))
                .Where(x => x.n != null).ToDictionary(x => x.i, x => x.n!);
        }
        catch (FormatException) { return []; }
    }

    private object ChangerLieuArme(JsonObject m)
    {
        int i = (int)Lng(m, "i");
        if (i < 0 || i >= _armes.Count) throw new BridgeError("parametre_manquant", "i");
        string lieu = Txt(m, "lieu");
        JsonTreeNode n;
        try { n = Weapons.LieuAChanger(Doc, _armes[i].Inv, _armes[i].Line, lieu); }
        catch (ArgumentException ex) { throw new BridgeError("objet_refuse", ex.Message); }
        catch (InvalidOperationException ex) { throw new BridgeError("objet_" + ex.Message); }
        return Modifier(n, Weapons.ValeurLieu(Doc, _armes[i].Inv, lieu));
    }

    private object DonnerArme(JsonObject m)
    {
        try { Weapons.Donner(E, (int)Lng(m, "inv"), (uint)Lng(m, "h"), m["lieu"]?.GetValue<string>() ?? "soi"); }
        catch (ArgumentException ex) { throw new BridgeError("objet_refuse", ex.Message); }
        catch (InvalidOperationException ex) { throw new BridgeError("objet_" + ex.Message); }
        catch (FormatException ex) { throw new BridgeError("objet_refuse", ex.Message); }
        Rafraichir();
        return Etat();
    }

    private string ModeleDe(JsonObject m)
    {
        var v = (_analyse ?? throw new BridgeError("aucune_sauvegarde")).Vehicles.ElementAtOrDefault((int)Lng(m, "i")) ?? throw new BridgeError("parametre_manquant", "i");
        return Garage.Model(v.ModeleHash) ?? throw new BridgeError("objet_refuse", "modele");
    }

    private object PiecesVehicule(JsonObject m)
    {
        var modele = ModeleDe(m);
        return Garage.Lire(Doc, modele).Select(x => new
        {
            partie = x.Piece.Partie, h = x.Piece.Objet, l = x.Piece.Libelle, pose = x.Piece.Noeud != null,
            m = x.Piece.Noeud != null && Doc.EstModifie(x.Piece.Noeud),
            choix = x.Choix ? Garage.Choix(modele, x.Piece.Partie).Select(c => new { h = c.Hash, l = c.Libelle }) : null
        }).ToList();
    }

    private object ChangerPiece(JsonObject m)
    {
        var modele = ModeleDe(m);
        string partie = Txt(m, "partie");
        uint h = (uint)Lng(m, "h");
        var posee = Garage.Lire(Doc, modele).FirstOrDefault(x => x.Piece.Partie == partie).Piece;
        if (posee?.Noeud != null)
        {
            JsonTreeNode n;
            try { n = Garage.PieceAChanger(Doc, modele, partie, h); }
            catch (ArgumentException ex) { throw new BridgeError("objet_refuse", ex.Message); }
            return Modifier(n, h.ToString(CultureInfo.InvariantCulture));
        }
        try { Garage.Poser(E, modele, partie, h); }
        catch (ArgumentException ex) { throw new BridgeError("objet_refuse", ex.Message); }
        catch (InvalidOperationException ex) { throw new BridgeError("objet_" + ex.Message); }
        catch (FormatException ex) { throw new BridgeError("objet_refuse", ex.Message); }
        Rafraichir();
        return Etat();
    }

    private object ModifierPlaque(JsonObject m)
    {
        try { Vehicles.ModifierPlaque(Doc, (int)Lng(m, "i"), Txt(m, "plaque")); }
        catch (FormatException) { throw new BridgeError("plaque_invalide"); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { throw new BridgeError("valeur_invalide", ex.Message); }
        Rafraichir();
        return Etat();
    }

    private object RemplacerPersonnel(JsonObject m)
    {
        try { Vehicles.RemplacerPersonnel(E, (int)Lng(m, "i"), (int)Lng(m, "source")); }
        catch (FormatException ex) { throw new BridgeError("ecriture_refusee", ex.Message); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException) { throw new BridgeError("veh_" + ex.Message); }
        Rafraichir();
        return Etat();
    }

    /// <summary>Santé du joueur et relation entre Jason et Lucia : des nœuds édités par l'action « noeud ».</summary>
    private List<object> Perso()
    {
        var r = new List<object>();
        var code = SaveReader.Blocs(Doc, "CodeSaveBlocks");
        void Ajouter(string bloc, string cle, string id, double min, double max)
        {
            if (!code.TryGetValue(bloc, out var b) || b[cle] is not { EstPrimitif: true } n) return;
            r.Add(new { id = Id(n), cle = id, v = Doc.Texte(n), g = Genre(n), min, max, m = Doc.EstModifie(n) });
        }
        Ajouter("$0xe528fe31", "$0x0834e1d0", "sante", 0, 500);
        Ajouter("$0xe528fe31", "$0x4802abf7", "santeMax", 1, 500);
        Ajouter("$0x22a87829", "$0xab1347a3", "relation", 0, 100);
        Ajouter("$0x22a87829", "$0x4dd72bd6", "relationJason", 0, 100);
        Ajouter("$0x22a87829", "$0x3ad16e12", "relationLucia", 0, 100);
        Ajouter("$0x22a87829", "$0x650b110b", "niveauRelation", 0, 10);
        return r;
    }

    // ---- Écriture ----

    private object Enregistrer()
    {
        var e = E;
        if (!e.ADesModifications) throw new BridgeError("rien_a_enregistrer");
        if (e.DansConteneur && PcSearch.JeuOuvert()) throw new BridgeError("jeu_ouvert");
        string copie;
        try { copie = e.Enregistrer(AppSettings.DossierCopies); }
        catch (InvalidOperationException ex) { throw new BridgeError(ex.Message == "trop_gros_ps5" ? ex.Message : "ecriture_refusee", ex.Message); }
        catch (IOException ex) { throw new BridgeError("ecriture_impossible", ex.Message); }
        Rafraichir();
        return new { copie, etat = Etat() };
    }

    private object ExporterJson()
    {
        var chemin = ChoisirExport?.Invoke(E.NomConteneur + ".json");
        if (chemin == null) return new { annule = true };
        E.ExporterJson(chemin);
        return new { chemin };
    }

    private static object OuvrirDansExplorateur(string dossier)
    {
        Directory.CreateDirectory(dossier);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"\"{dossier}\"") { UseShellExecute = true });
        return new { ok = true };
    }
}
