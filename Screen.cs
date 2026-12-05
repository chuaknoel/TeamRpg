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

    internal static string? ReadChoice(bool escapeAsBack = false, string escapeValue = "0")
    {
        while (true)
        {
            string? input = escapeAsBack ? ReadBackableChoice(escapeValue) : Console.ReadLine();
            if (!string.Equals(input?.Trim(), "s", StringComparison.OrdinalIgnoreCase)) return input;
            PlaySettings.Open();
            Console.Write("원래 선택으로 돌아왔습니다. 번호: ");
        }
    }

    // Only numeric menus with a safe 0/back action use raw keys. Text searches
    // and names keep the terminal's normal line editor and IME.
    internal static string? ReadBackableChoice(string escapeValue = "0")
    {
        if (Console.IsInputRedirected) return Console.ReadLine();
        var input = new System.Text.StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Escape || key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return key.Key == ConsoleKey.Escape ? escapeValue : input.ToString();
            }
            if (key.Key == ConsoleKey.Backspace && input.Length > 0)
            {
                input.Length--;
                Console.Write("\b \b");
            }
            else if (!char.IsControl(key.KeyChar))
            {
                input.Append(key.KeyChar);
                Console.Write(key.KeyChar);
            }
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
