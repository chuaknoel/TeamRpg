namespace TeamRpg;

internal static class Screen
{
    internal static ConsoleColor ForegroundColor
    {
        set { if (!PlaySettings.Current.Plain) Console.ForegroundColor = value; }
    }

    internal static void ResetColor()
    {
        if (!PlaySettings.Current.Plain) Console.ResetColor();
    }

    internal static void Clear()
    {
        if (PlaySettings.Current.Scroll) Console.WriteLine();
        else Console.Clear();
    }

    internal static void Art(string art)
    {
        if (!PlaySettings.Current.Scroll) Console.WriteLine(art);
    }

    internal static string? ReadChoice()
    {
        while (true)
        {
            string? input = Console.ReadLine();
            if (!string.Equals(input?.Trim(), "s", StringComparison.OrdinalIgnoreCase)) return input;
            PlaySettings.Open();
            Console.Write("원래 선택으로 돌아왔습니다. 번호: ");
        }
    }
}
