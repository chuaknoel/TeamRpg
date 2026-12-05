using System.Text.Json;

namespace TeamRpg;

internal sealed record PlaySettings(bool CompactBattles = false, bool Silent = false, bool Plain = false,
    bool Scroll = false, int TextSpeed = 0)
{
    internal static PlaySettings Current { get; private set; } = Load();
    private static string FileName => Path.Combine(Dialogue.ProfileDirectory(), "preferences.json");

    private static PlaySettings Load()
    {
        try
        {
            if (File.Exists(FileName))
                return JsonSerializer.Deserialize<PlaySettings>(File.ReadAllText(FileName)) ?? new();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return new();
    }

    private static void Change(Func<PlaySettings, PlaySettings> update)
    {
        string temp = FileName + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
            using var access = new FileStream(FileName + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            var value = update(Load());
            File.WriteAllText(temp, JsonSerializer.Serialize(value));
            File.Move(temp, FileName, true);
            Current = value;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine("설정을 저장하지 못했습니다. 다시 시도해 주세요.");
        }
        finally
        {
            try { File.Delete(temp); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    internal static void Open()
    {
        while (true)
        {
            Console.WriteLine($"\n[표시 설정] 1. 익숙한 전투 · {(Current.CompactBattles ? "간결" : "상세")}");
            Console.WriteLine($"2. 소리 · {(Music.Muted ? "무음" : "사용")}");
            Console.WriteLine($"3. 색상 · {(Current.Plain ? "무색" : "사용")}");
            Console.WriteLine($"4. 화면 · {(Current.Scroll ? "누적" : "장면 전환")}");
            string speed = Current.TextSpeed switch { 1 => "빠르게", 2 => "즉시", _ => "기본" };
            Console.WriteLine($"5. 처음 보는 대사 · {speed}");
            if (Program.FastText) Console.WriteLine("실행 옵션 --fast · 이번 실행은 즉시 표시");
            if (Music.ForceMute) Console.WriteLine("실행 옵션 --mute · 이번 실행은 무음");
            Console.WriteLine("0. 돌아가기");
            Console.Write("선택: ");
            switch (Console.ReadLine()?.Trim())
            {
                case null: case "0": return;
                case "1": Change(value => value with { CompactBattles = !value.CompactBattles }); break;
                case "2":
                    Change(value => value with { Silent = !value.Silent });
                    if (Music.Muted) Music.StopMusic();
                    break;
                case "3":
                    if (!Current.Plain) Console.ResetColor();
                    Change(value => value with { Plain = !value.Plain });
                    break;
                case "4": Change(value => value with { Scroll = !value.Scroll }); break;
                case "5": Change(value => value with { TextSpeed = (value.TextSpeed + 1) % 3 }); break;
                default: Console.WriteLine("표시된 번호를 입력하세요."); break;
            }
        }
    }
}
