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

    internal static bool ContinueToChapter(string destination, Action? openCard = null)
    {
        Console.WriteLine($"Enter. 다음 장 · {destination}");
        if (openCard != null) Console.WriteLine("P. 장면 카드 열기");
        Console.WriteLine("0. 정착지로 돌아가기");
        while (true)
        {
            Console.Write("선택: ");
            string? line = ReadChoice()?.Trim();
            if (line == null || line == "0") return false;
            if (line.Length == 0) return true;
            if (openCard != null && line.Equals("p", StringComparison.OrdinalIgnoreCase))
            {
                openCard();
                continue;
            }
            Console.WriteLine("Enter로 다음 장에 가거나 0으로 정착지에 돌아갈 수 있습니다.");
        }
    }
}
