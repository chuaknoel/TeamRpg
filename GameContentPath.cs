namespace TeamRpg;

internal static class GameContentPath
{
#if PLAYER_EDITION
    private static readonly Lazy<Dictionary<string, byte[]>> manuscripts = new(() =>
    {
        using var stream = typeof(GameContentPath).Assembly.GetManifestResourceStream("TeamRpg.Manuscripts")
            ?? throw new InvalidDataException("출시판에 원정 원고가 없습니다.");
        using var unpacked = new System.IO.Compression.GZipStream(stream, System.IO.Compression.CompressionMode.Decompress);
        using var archive = new System.IO.Compression.ZipArchive(unpacked);
        var result = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        foreach (var entry in archive.Entries)
        {
            if (entry.Name.Length == 0) continue;
            using var source = entry.Open();
            using var copy = new MemoryStream((int)entry.Length);
            source.CopyTo(copy);
            result.Add(entry.FullName.Replace('\\', '/'), copy.ToArray());
        }
        return result;
    });

    private static string Key(string path) => Path.GetRelativePath(For(""), path).Replace('\\', '/');
#endif

    // Use the shipped assembly's content when the game is hosted by a test runner.
    internal static string For(string file)
    {
        string location = typeof(GameContentPath).Assembly.Location;
        string root = string.IsNullOrEmpty(location) ? AppContext.BaseDirectory : Path.GetDirectoryName(location)!;
        return Path.Combine(root, "Content", file);
    }

    internal static Stream Open(string path)
    {
#if PLAYER_EDITION
        if (!manuscripts.Value.TryGetValue(Key(path), out var bytes))
            throw new FileNotFoundException("내장 원고를 찾을 수 없습니다.", Path.GetFileName(path));
        return new MemoryStream(bytes, writable: false);
#else
        return File.OpenRead(path);
#endif
    }

    internal static bool Exists(string path)
    {
#if PLAYER_EDITION
        return manuscripts.Value.ContainsKey(Key(path));
#else
        return File.Exists(path);
#endif
    }

    internal static IEnumerable<string> Files(string directory, string pattern)
    {
#if PLAYER_EDITION
        string prefix = Key(directory) + "/";
        return manuscripts.Value.Keys.Where(key => key.StartsWith(prefix, StringComparison.Ordinal))
            .Select(key => key[prefix.Length..]).Where(file => !file.Contains('/') &&
                System.IO.Enumeration.FileSystemName.MatchesSimpleExpression(pattern, file))
            .Select(file => Path.Combine(directory, file));
#else
        return Directory.Exists(directory) ? Directory.EnumerateFiles(directory, pattern) : [];
#endif
    }
}
