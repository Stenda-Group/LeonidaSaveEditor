using LeonidaSaveEditor.Format;
namespace LeonidaSaveEditor;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 3 && args[0] == "--essai")
            return DevTests.Lancer(args[1], args[2]);
        if (args.Length == 3 && args[0] == "--json")
        {
            SaveSlot.Ouvrir(args[1]).ExporterJson(args[2]);
            return 0;
        }
        if (args.Length == 3 && args[0] == "--brut")
        {
            var a = SaveSlot.Ouvrir(args[1]).Asav;
            File.WriteAllBytes(args[2] + ".jsav", a.Jsav);
            File.WriteAllBytes(args[2] + ".lz4", LeonidaSaveEditor.Format.Lz4Block.Compresser(a.Jsav));
            return 0;
        }
        if (args.Length == 3 && args[0] == "--inventaires")
            return DevTests.Inventaires(args[1], args[2]);
        if (args.Length == 3 && args[0] == "--appels")
            return DevTests.Appels(args[1], args[2]);
        if (args.Length == 3 && args[0] == "--apercu")
            return DevTests.Apercu(args[1], args[2]);
        if (args.Length == 3 && args[0] == "--ps5")
            return DevTests.VersPs5(args[1], args[2]);
        if (args.Length == 3 && args[0] == "--pont")
            return DevTests.Bridge(args[1], args[2]);

        // Mode démo (pour filmer le README) : la page fait défiler ses onglets toute seule.
        if (args.Length == 2 && args[0] == "--demo" && File.Exists(args[1]))
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new MainWindow(Path.GetFullPath(args[1]), demo: true));
            return 0;
        }

        ApplicationConfiguration.Initialize();
        // Un fichier passé au lancement (« Ouvrir avec », glisser sur l'icône) s'ouvre d'emblée.
        Application.Run(new MainWindow(args.Length == 1 && File.Exists(args[0]) ? Path.GetFullPath(args[0]) : null));
        return 0;
    }
}
