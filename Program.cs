using System.IO;

namespace ExplorerWorkspace;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            Application.Run(new Form1());
        }
        catch (Exception ex)
        {
            var log = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ExplorerWorkspace", "crash.log");
            File.WriteAllText(log, $"{ex.GetType().FullName}\n{ex.Message}\n{ex.StackTrace}");
            MessageBox.Show(
                $"Error: {ex.GetType().Name}\n{ex.Message}\n\n{log}",
                "Explorer Workspace");
        }
    }
}
