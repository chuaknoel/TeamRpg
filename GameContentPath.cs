namespace TeamRpg;

internal static class GameContentPath
{
    // Use the shipped assembly's content when the game is hosted by a test runner.
    internal static string For(string file)
    {
        string location = typeof(GameContentPath).Assembly.Location;
        string root = string.IsNullOrEmpty(location) ? AppContext.BaseDirectory : Path.GetDirectoryName(location)!;
        return Path.Combine(root, "Content", file);
    }
}
