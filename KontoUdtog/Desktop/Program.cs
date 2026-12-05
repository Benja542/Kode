namespace KontoUdtogDesktop;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main(string[] args)
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        var dataDirectory = GetArgument(args, "--data-directory", AppContext.BaseDirectory);
        var importDirectory = GetArgument(args, "--import-directory", Path.Combine(AppContext.BaseDirectory, "Kontoudskrifter"));
        Application.Run(new Form1(dataDirectory, importDirectory));
    }

    private static string GetArgument(string[] args, string name, string fallback)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
    }
}