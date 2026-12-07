using MySql.Data.MySqlClient;

namespace LetterBox;
public static class DatabaseConnection
{
    public static MySqlConnection GetConnection()
    {
        string? settings = Environment.GetEnvironmentVariable("LETTERBOX_DB");
        string path = Path.Combine(AppContext.BaseDirectory, "database.local.txt");
        if (string.IsNullOrWhiteSpace(settings) && File.Exists(path))
            settings = File.ReadAllText(path).Trim();
        if (string.IsNullOrWhiteSpace(settings))
            throw new InvalidOperationException("Set LETTERBOX_DB or configure database.local.txt before signing in.");
        return new MySqlConnection(settings);
    }
}
