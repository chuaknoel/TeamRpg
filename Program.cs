using System.Text;

namespace TeamRpg;

internal static class Program
{
    internal static bool FastText { get; private set; }

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        try
        {
#if PLAYER_EDITION
            PlayerProfile.SelectDirectory();
#endif
            if (args.FirstOrDefault() == "--field-card") return FieldCard.Export(args);
            if (Console.IsInputRedirected || Console.IsOutputRedirected)
            {
                Console.Error.WriteLine("이 게임은 대화형 터미널이 필요합니다. Windows Terminal 또는 PowerShell에서 실행하세요.");
                return 2;
            }
            Console.InputEncoding = Encoding.UTF8;
            Console.Title = "Into the Abyss";
            FastText = args.Contains("--fast", StringComparer.OrdinalIgnoreCase);
            Music.Muted = args.Contains("--mute", StringComparer.OrdinalIgnoreCase);
            Dialogue.Validate();
            SeasonCatalog.Load();
            MainEnding.Validate();
            JourneyReview.Validate();
            TownVoices.Validate();
            _ = RoadCatalog.All;
            Game.Instance.Start();
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"게임 실행 중 오류가 발생했습니다: {ex.Message}");
            return 1;
        }
        finally
        {
            Music.StopMusic();
        }
    }
}
