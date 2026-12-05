using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace KontoUdtogDesktop;

public partial class Form1 : Form
{
    private const string ManualFileName = "ManuelleKategoriseringer.json";
    private readonly WebView2 webView = new() { Dock = DockStyle.Fill };
    private readonly SemaphoreSlim manualFileLock = new(1, 1);
    private readonly string manualFilePath;
    private readonly string importDirectory;

    public Form1(string dataDirectory, string importDirectory)
    {
        InitializeComponent();
        manualFilePath = Path.Combine(Path.GetFullPath(dataDirectory), ManualFileName);
        this.importDirectory = Path.GetFullPath(importDirectory);
        Text = "Kontoregnskab";
        Width = 1440;
        Height = 960;
        MinimumSize = new Size(900, 650);
        Controls.Add(webView);
        Shown += InitializeWebView;
    }

    private async void InitializeWebView(object? sender, EventArgs e)
    {
        try
        {
            if (!File.Exists(Path.Combine(AppContext.BaseDirectory, "index.html")))
                throw new FileNotFoundException("Appens brugerflade mangler.");
            Directory.CreateDirectory(Path.GetDirectoryName(manualFilePath)!);

            var profilePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Kontoregnskab",
                "WebView2");
            Directory.CreateDirectory(profilePath);

            var environment = await CoreWebView2Environment.CreateAsync(userDataFolder: profilePath);
            await webView.EnsureCoreWebView2Async(environment);
            webView.CoreWebView2.WebMessageReceived += HandleWebMessage;
            webView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "konto.local",
                AppContext.BaseDirectory,
                CoreWebView2HostResourceAccessKind.Allow);
            webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
            webView.Source = new Uri("https://konto.local/index.html");
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Kontoregnskab kunne ikke startes", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Close();
        }
    }

    private async void HandleWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string? requestId = null;
        try
        {
            using var message = JsonDocument.Parse(e.WebMessageAsJson);
            var root = message.RootElement;
            if (root.TryGetProperty("requestId", out var requestIdValue))
                requestId = requestIdValue.GetString();
            var type = root.GetProperty("type").GetString();

            if (type == "load-manual")
            {
                var contents = File.Exists(manualFilePath) ? await File.ReadAllTextAsync(manualFilePath) : null;
                PostMessage(new { type = "manual-data", contents });
            }
            else if (type == "save-manual")
            {
                var contents = root.GetProperty("contents").GetString()
                    ?? throw new InvalidDataException("Den manuelle kategorifil var tom.");
                ValidateManualFile(contents);
                await SaveManualFile(contents);
                PostMessage(new { type = "manual-saved" });
            }
            else if (type == "load-import-files")
            {
                if (!Directory.Exists(importDirectory))
                    throw new DirectoryNotFoundException("Importmappen findes ikke.");
                var files = Directory.EnumerateFiles(importDirectory, "*", SearchOption.AllDirectories)
                    .Where(path => string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase))
                    .Select(path => Path.GetRelativePath(importDirectory, path).Replace('\\', '/'))
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                PostMessage(new { type = "import-files-list", requestId, files });
            }
            else if (type == "read-import-file")
            {
                var relativePath = root.GetProperty("path").GetString()
                    ?? throw new InvalidDataException("PDF-stien mangler.");
                var path = Path.GetFullPath(Path.Combine(importDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar)));
                var importRoot = importDirectory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                if (!path.StartsWith(importRoot, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("PDF-filen ligger uden for importmappen.");
                var contents = await File.ReadAllBytesAsync(path);
                PostMessage(new { type = "import-file-data", requestId, path = relativePath, contents = Convert.ToBase64String(contents) });
            }
        }
        catch (Exception ex)
        {
            PostMessage(new { type = "desktop-error", requestId, message = ex.Message });
        }
    }

    private static void ValidateManualFile(string contents)
    {
        using var document = JsonDocument.Parse(contents);
        if (!document.RootElement.TryGetProperty("categories", out var categories) ||
            categories.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Filen med manuelle kategoriseringer har et ugyldigt format.");
    }

    private async Task SaveManualFile(string contents)
    {
        await manualFileLock.WaitAsync();
        try
        {
            var temporaryPath = manualFilePath + ".tmp";
            await File.WriteAllTextAsync(temporaryPath, contents);
            File.Move(temporaryPath, manualFilePath, overwrite: true);
        }
        finally
        {
            manualFileLock.Release();
        }
    }

    private void PostMessage(object message)
    {
        webView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(message));
    }
}
