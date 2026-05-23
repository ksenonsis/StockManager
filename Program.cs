using StockManager.Database;
using StockManager.Forms;

namespace StockManager;

internal static class Program
{
    public static DbManager Db { get; private set; } = null!;

    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StockManager", "stock.db");

        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        Db = new DbManager(dbPath);

        Application.Run(new MainForm());
    }
}

