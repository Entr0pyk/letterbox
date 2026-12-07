using System.Text;

namespace LetterBox;

internal static class RememberMeStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LetterBox",
        "remember_me.txt");

    internal static string? LoadUsername()
    {
        try
        {
            if (!File.Exists(FilePath)) return null;
            string value = File.ReadAllText(FilePath, Encoding.UTF8).Trim();
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }
        catch
        {
            return null;
        }
    }

    internal static void SaveUsername(string username)
    {
        try
        {
            string? dir = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(FilePath, username.Trim(), Encoding.UTF8);
        }
        catch
        {
            // Continue signing in if the preference cannot be saved.
        }
    }

    internal static void Clear()
    {
        try
        {
            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
        catch
        {
            // A missing or inaccessible preference file can be ignored.
        }
    }
}