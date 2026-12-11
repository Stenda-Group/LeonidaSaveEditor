namespace LeonidaSaveEditor;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--essai")
            return Essais.Lancer(args[1], args[2]);
        if (args.Length == 3 && args[0] == "--inventaires")
            return Essais.Inventaires(args[1], args[2]);
        if (args.Length == 3 && args[0] == "--appels")
            return Essais.Appels(args[1], args[2]);
        if (args.Length == 3 && args[0] == "--pont")
            return Essais.Pont(args[1], args[2]);

        // Mode démo (pour filmer le README) : la page fait défiler ses onglets toute seule.
        if (args.Length == 2 && args[0] == "--demo" && File.Exists(args[1]))
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new FenetrePrincipale(Path.GetFullPath(args[1]), demo: true));
            return 0;
        }

        ApplicationConfiguration.Initialize();
        // Un fichier passé au lancement (« Ouvrir avec », glisser sur l'icône) s'ouvre d'emblée.
        Application.Run(new FenetrePrincipale(args.Length == 1 && File.Exists(args[0]) ? Path.GetFullPath(args[0]) : null));
        return 0;
    }
}
