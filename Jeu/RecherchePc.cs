using System.Diagnostics;

namespace LeonidaSaveEditor.Jeu;

/// <summary>
/// Trouve les sauvegardes sur le PC. Le jeu tourne sur PC dans l'émulateur
/// LarpCity, qui range les données Xbox sous « &lt;Larp&gt;\data\7952987A\saves ».
/// On regarde d'abord les dossiers déjà connus, puis on parcourt les disques
/// fixes sur quelques niveaux, en sautant les dossiers système, avec une limite
/// de temps.
/// </summary>
internal static class RecherchePc
{
    /// <summary>Identifiant du titre GTA VI côté Xbox (dossier de l'émulateur).</summary>
    public const string IdTitre = "7952987A";

    private static readonly HashSet<string> Ignores = new(StringComparer.OrdinalIgnoreCase)
    {
        "Windows", "Program Files", "Program Files (x86)", "ProgramData", "$Recycle.Bin",
        "System Volume Information", "Recovery", "PerfLogs", "AppData", "node_modules", ".git",
        "WinSxS", "Microsoft", "cache", "shadercache", "Config.Msi", "MSOCache", "Intel", "AMD", "NVIDIA"
    };

    /// <summary>Rend les dossiers « saves » trouvés (chemins complets).</summary>
    public static List<string> Chercher(IEnumerable<string> connus, TimeSpan limite)
    {
        var trouves = new List<string>();
        void Retenir(string saves)
        {
            if (Directory.Exists(saves) && !trouves.Contains(saves, StringComparer.OrdinalIgnoreCase))
                trouves.Add(saves);
        }

        // 1. Dossiers mémorisés, et dossiers « saves » donnés tels quels.
        foreach (var c in connus)
        {
            if (!Directory.Exists(c)) continue;
            foreach (var s in SavesSous(c)) Retenir(s);
        }

        // 2. Emplacement d'un émulateur en cours d'exécution.
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                if (!p.ProcessName.Contains("larp", StringComparison.OrdinalIgnoreCase)) continue;
                var exe = p.MainModule?.FileName;
                for (var d = Path.GetDirectoryName(exe); d != null; d = Path.GetDirectoryName(d))
                    Retenir(Path.Combine(d, "data", IdTitre, "saves"));
            }
            catch (Exception) { /* processus protégé : sans importance */ }
            finally { p.Dispose(); }
        }

        // 3. Parcours borné des disques.
        var chrono = Stopwatch.StartNew();
        var file = new Queue<(string Dossier, int Profondeur)>();
        foreach (var lecteur in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady))
            file.Enqueue((lecteur.RootDirectory.FullName, 0));
        var profil = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var d in new[] { "Desktop", "Documents", "Downloads", "Games", "Jeux" })
            file.Enqueue((Path.Combine(profil, d), 1));

        while (file.Count > 0 && chrono.Elapsed < limite)
        {
            var (dossier, prof) = file.Dequeue();
            string[] enfants;
            try { enfants = Directory.GetDirectories(dossier); }
            catch (Exception) { continue; }
            foreach (var e in enfants)
            {
                var nom = Path.GetFileName(e);
                if (nom.Equals(IdTitre, StringComparison.OrdinalIgnoreCase))
                {
                    Retenir(Path.Combine(e, "saves"));
                    continue;
                }
                if (prof >= 6 || Ignores.Contains(nom) || nom.StartsWith('.')) continue;
                try
                {
                    if ((File.GetAttributes(e) & (FileAttributes.ReparsePoint | FileAttributes.System)) != 0) continue;
                }
                catch (Exception) { continue; }
                file.Enqueue((e, prof + 1));
            }
        }
        return trouves;
    }

    /// <summary>Les dossiers « saves » sous un dossier choisi (Larp, data, saves lui-même…).</summary>
    public static IEnumerable<string> SavesSous(string racine)
    {
        if (Path.GetFileName(racine).Equals("saves", StringComparison.OrdinalIgnoreCase))
        {
            yield return racine;
            yield break;
        }
        foreach (var c in new[] { Path.Combine(racine, "data", IdTitre, "saves"), Path.Combine(racine, IdTitre, "saves"), Path.Combine(racine, "saves") })
            if (Directory.Exists(c)) yield return c;
    }

    /// <summary>L'émulateur tourne-t-il ? (écrire pendant une partie serait écrasé ou abîmé)</summary>
    public static bool JeuOuvert()
    {
        foreach (var p in Process.GetProcesses())
        {
            using (p)
                if (p.ProcessName.Equals("larp", StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }
}
