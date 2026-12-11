using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace LeonidaSaveEditor.Format;

/// <summary>
/// Une sauvegarde d'histoire ouverte. Sur Xbox (et sur PC, qui a le même
/// format), elle vit dans un conteneur « SARCnnnn~… » : un dossier de version
/// (« v268 ») qui contient le blob « 0 » (Save Game Data), le blob « 1 »
/// (Save Game Header, 296 octets) et un « manifest ». Le blob « 1 » répète la
/// taille du « 0 » et ses deux tailles internes : on les tient à jour quand la
/// sauvegarde change de longueur.
/// </summary>
internal sealed partial class Emplacement
{
    public string Fichier0 { get; }
    public string Dossier => Path.GetDirectoryName(Fichier0)!;
    public string Fichier1 => Path.Combine(Dossier, "1");
    /// <summary>« SARC0015 » quand le fichier est dans son conteneur, sinon le nom du fichier.</summary>
    public string NomConteneur { get; }
    /// <summary>Vrai quand le « 0 » est dans un vrai dossier de conteneur (avec son « 1 »).</summary>
    public bool DansConteneur => Path.GetFileName(Fichier0) == "0" && File.Exists(Fichier1);

    public Asav Asav { get; private set; }
    public Jsav Jsav { get; private set; }

    /// <summary>Remarque si le blob « 1 » ne correspond pas au « 0 » (sans être bloquant).</summary>
    public string? AvertissementEntete { get; private set; }

    private Emplacement(string fichier0, Asav asav, Jsav jsav)
    {
        Fichier0 = fichier0;
        Asav = asav;
        Jsav = jsav;
        var conteneur = Path.GetFileName(Path.GetDirectoryName(Dossier)) ?? "";
        NomConteneur = conteneur.StartsWith("SARC", StringComparison.OrdinalIgnoreCase)
            ? conteneur.Split('~')[0]
            : Path.GetFileName(fichier0);
    }

    /// <summary>Ouvre une sauvegarde à partir du fichier « 0 » ou de son dossier de version.</summary>
    public static Emplacement Ouvrir(string chemin)
    {
        string f0 = Directory.Exists(chemin) ? Path.Combine(chemin, "0") : chemin;
        var asav = Asav.Lire(File.ReadAllBytes(f0));
        var jsav = Jsav.Lire(asav.Jsav);
        var e = new Emplacement(Path.GetFullPath(f0), asav, jsav);
        e.VerifierEntete();
        return e;
    }

    /// <summary>Des modifications attendent d'être écrites (dans le document ou déjà recomposées).</summary>
    public bool ADesModifications =>
        Jsav.Document.NombreModifs > 0 || !Jsav.Octets.AsSpan().SequenceEqual(Asav.Jsav);

    /// <summary>
    /// Recompose le JSAV avec les modifications en attente et repart de lui,
    /// en mémoire seulement (sert quand on doit agrandir des tableaux).
    /// </summary>
    public void Recomposer()
    {
        if (Jsav.Document.NombreModifs == 0) return;
        Jsav = Jsav.Lire(Jsav.Reconstruire());
    }

    /// <summary>Oublie tout ce qui n'a pas été écrit.</summary>
    public void ToutAnnuler()
    {
        Jsav = Jsav.Lire(Asav.Jsav);
    }

    private void VerifierEntete()
    {
        AvertissementEntete = null;
        if (!DansConteneur) return;
        var b = File.ReadAllBytes(Fichier1);
        var a = Asav.Brut;
        if (b.Length < 0x24 ||
            U32(b, 4) != a.Length || U32(b, 0x1c) != U32(a, 24) || U32(b, 0x20) != U32(a, 28))
            AvertissementEntete = "entete_decale";
    }

    private static uint U32(byte[] a, int i) => BinaryPrimitives.ReadUInt32LittleEndian(a.AsSpan(i));

    /// <summary>
    /// Écrit les modifications : copie de sécurité d'abord (tout le dossier de
    /// version quand on est dans un conteneur), puis nouveau « 0 » et « 1 »
    /// recalé. Rend le dossier de la copie de sécurité.
    /// </summary>
    public string Enregistrer(string dossierCopies)
    {
        var jsav = Jsav.Reconstruire();
        var nouveau = Asav.Reconstruire(jsav);

        // 1. Copie de sécurité avant toute écriture.
        string copie = CopieDeSecurite(dossierCopies);

        // 2. En-tête du conteneur : taille du fichier et tailles internes.
        if (DansConteneur)
        {
            var b = File.ReadAllBytes(Fichier1);
            if (b.Length >= 0x24)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(4), (uint)nouveau.Length);
                BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(0x1c), U32(nouveau, 24));
                BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(0x20), U32(nouveau, 28));
                EcrireSur(Fichier1, b);
            }
        }

        // 3. La sauvegarde elle-même, écrite à côté puis substituée.
        EcrireSur(Fichier0, nouveau);

        // 4. Relecture depuis le disque : l'état affiché est celui du fichier.
        Asav = Asav.Lire(File.ReadAllBytes(Fichier0));
        Jsav = Jsav.Lire(Asav.Jsav);
        VerifierEntete();
        return copie;
    }

    /// <summary>Copie le fichier (ou tout le dossier de version) dans un dossier horodaté.</summary>
    public string CopieDeSecurite(string dossierCopies)
    {
        string nom = DansConteneur ? $"{NomConteneur}_{Path.GetFileName(Dossier)}" : NomConteneur;
        string copie = Path.Combine(dossierCopies, $"{DateTime.Now:yyyy-MM-dd_HH-mm-ss}_{Nettoyer(nom)}");
        Directory.CreateDirectory(copie);
        var fichiers = DansConteneur ? Directory.GetFiles(Dossier) : [Fichier0];
        foreach (var f in fichiers)
            File.Copy(f, Path.Combine(copie, Path.GetFileName(f)), overwrite: false);
        File.WriteAllText(Path.Combine(copie, "origine.txt"), Fichier0);
        return copie;
    }

    private static string Nettoyer(string s) =>
        string.Concat(s.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

    /// <summary>Exporte le JSON tel qu'il serait enregistré.</summary>
    public void ExporterJson(string chemin) => File.WriteAllBytes(chemin, Jsav.Document.Appliquer());

    private static void EcrireSur(string chemin, byte[] octets)
    {
        string tmp = chemin + ".ecriture";
        File.WriteAllBytes(tmp, octets);
        File.Move(tmp, chemin, overwrite: true);
    }

    // ---- Recherche des conteneurs sous un dossier ----

    /// <summary>Tous les conteneurs SARC sous un dossier « saves » : leur version la plus récente.</summary>
    public static List<string> Conteneurs(string racine)
    {
        var liste = new List<string>();
        IEnumerable<string> conteneurs;
        try { conteneurs = Directory.EnumerateDirectories(racine, "SARC*~*", SearchOption.AllDirectories).ToList(); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException) { return liste; }

        foreach (var c in conteneurs)
        {
            var version = Directory.GetDirectories(c)
                .Select(d => (d, m: VersionRegex().Match(Path.GetFileName(d))))
                .Where(x => x.m.Success && File.Exists(Path.Combine(x.d, "0")))
                .OrderByDescending(x => int.Parse(x.m.Groups[1].Value))
                .Select(x => x.d).FirstOrDefault();
            if (version != null) liste.Add(Path.Combine(version, "0"));
        }
        return liste;
    }

    /// <summary>Lecture rapide de l'en-tête seul (titre et date), sans déchiffrer.</summary>
    public static (string Titre, DateTime Date)? LireEntete(string fichier0)
    {
        try
        {
            using var f = File.OpenRead(fichier0);
            var a = new byte[300];
            if (f.Read(a, 0, a.Length) < a.Length || Encoding.ASCII.GetString(a, 0, 4) != "ASAV") return null;
            return (Encoding.Unicode.GetString(a, 40, 256).Split('\0')[0],
                DateTimeOffset.FromUnixTimeSeconds(U32(a, 32)).LocalDateTime);
        }
        catch (IOException) { return null; }
    }

    [GeneratedRegex(@"^v(\d+)$")]
    private static partial Regex VersionRegex();
}
