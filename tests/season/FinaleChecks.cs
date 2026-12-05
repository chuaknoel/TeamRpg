using System.Reflection;
using System.Text.Json;
using TeamRpg;

internal static class FinaleChecks
{
    internal sealed class IsolatedProfile : IDisposable
    {
        private readonly string? previous = Environment.GetEnvironmentVariable("TEAMRPG_SAVE_DIR");
        public string DirectoryName { get; } = Directory.CreateTempSubdirectory("teamrpg-ending-").FullName;

        public IsolatedProfile() => Environment.SetEnvironmentVariable("TEAMRPG_SAVE_DIR", DirectoryName);
        public void Dispose()
        {
            Environment.SetEnvironmentVariable("TEAMRPG_SAVE_DIR", previous);
            Directory.Delete(DirectoryName, recursive: true);
        }
    }

    internal static void Run(MethodInfo open, PlayRoute route, ChapterThreeProgress third, ReportTarget who,
        Dictionary<string,string> prior, string root)
    {
        string legacy = route.Expected["c26.legacy"];
        using var data = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", "ending.ko.json")));
        var variant = data.RootElement.GetProperty("variants").GetProperty(legacy);
        string title = variant.GetProperty("title").GetString()!;
        string recap = variant.GetProperty("recap").GetString()!;

        foreach (int schema in new[] { 3, 4 })
        {
            string directory = Path.Combine(root, route.Role, schema.ToString());
            var slot = new SaveStore(directory);
            var hero = new Player("마지막 원정", "검투사");
            var items = ItemManager.CreateCatalog();
            var world = new WorldCheckpoint(CampaignStage.Completed, who, new(), 4, route.Verdict, false, 5,
                4, route.Guide, Requests: schema == 3 ? null : new() { ["quiet-wheel"] = "accepted" });
            var journey = new SeasonJourney(new SeasonState(26, "start", prior));
            int attempts = 0;
            bool Save()
            {
                attempts++;
                return slot.TrySave(hero, items, world with { Season = journey.State }, out _);
            }
            string Field(params string[] commands) => Capture(string.Join("\n", commands),
                () => open.Invoke(null, [journey, third, who, route.Verdict, (Func<bool>)Save,
                    (Func<string,bool>)(_ => throw new Exception("결말에서 전투가 열림")),
                    (Action<string,string>)((_, line) => Console.WriteLine(line))]));
            void Check(bool ok, string message)
            {
                if (!ok) throw new Exception($"{legacy}/v{schema} · {message}");
            }
            void CheckEnding(string output, int count)
            {
                Check(Occurrences(output, $"[본편 결말 · {title}]") == count &&
                    Occurrences(output, "[본편 결말 · ") == count && Occurrences(output, "[크레디트]") == count &&
                    Occurrences(output, "본편 끝.") == count && Occurrences(output, recap) == count &&
                    !output.Contains("여울"), "결말·크레디트·회고 또는 공개 범위 불일치");
            }

            Field(route.Commands[0].ToString(), "0");
            Check(attempts == 1 && File.Exists(slot.FilePath), "마지막 선택 직전 저장 실패");
            byte[] before = File.ReadAllBytes(slot.FilePath);
            string choice = route.Commands[1].ToString();
            using (File.Open(Path.Combine(directory, ".save.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                string failed = Field(choice, "E", "0");
                CheckEnding(failed, 0);
                Check(failed.Contains("선택을 저장하지 못했습니다") && !failed.Contains("E. 결말") &&
                    journey.State?.Node != "done" && !journey.State!.Facts.ContainsKey("c26.legacy") &&
                    before.SequenceEqual(File.ReadAllBytes(slot.FilePath)), "실패 후 결말 노출 또는 기억·파일 변경");
            }

            CheckEnding(Field(choice, "E", "0"), 2);
            Check(attempts == 3 && journey.State?.Node == "done", "재시도 또는 읽기 전용 E 실패");
            byte[] saved = File.ReadAllBytes(slot.FilePath);
            using var json = JsonDocument.Parse(saved);
            Check(json.RootElement.GetProperty("version").GetInt32() == schema, "저장 버전 변경");
            var fresh = new SaveStore(directory);
            Check(fresh.TryLoad(out var restored, out string message) && restored != null, message);
            var loaded = restored!.World;
            Check(loaded.GuideConsent == route.Guide && loaded.SecretCodeCount == 5 &&
                loaded.Season?.Facts["c26.legacy"] == legacy &&
                (schema == 3 ? loaded.Requests == null : loaded.Requests?["quiet-wheel"] == "accepted"),
                "재개 후 결말·동의·비밀 입력·의뢰 기록 손실");
            journey = new SeasonJourney(loaded.Season);
            CheckEnding(Field("0"), 0);
            CheckEnding(Field("e", "0"), 1);
            Check(attempts == 3 && saved.SequenceEqual(File.ReadAllBytes(slot.FilePath)), "재생이 저장본을 바꿈");

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var game = (Game)Activator.CreateInstance(typeof(Game), nonPublic: true)!;
            Capture("", () => typeof(Game).GetMethod("InitializeGameObjects", flags)!.Invoke(game, [restored]));
            var choose = typeof(Game).GetMethod("ProcessMainMenuChoice", flags)!;
            string Town(string key, string input) => Capture(input, () => choose.Invoke(game, [key]));
            CheckEnding(Town("E", "\n"), 1);
            string postgame = Town("10", "0\n") + Town("12", "0\n") + Town("14", "26\n0\n");
            Check(postgame.Contains("E. 결말과 크레디트") && postgame.Contains("[현장 주민 부탁]") &&
                postgame.Contains($"기록한 결말 · 〈{title}〉") && postgame.Contains(recap) &&
                !postgame.Contains("다음 장 ·") && !postgame.Contains("여울"), "정착지 현장·의뢰·회고 행선지 오류");
            string morning = Field("1", "0");
            CheckEnding(morning, 0);
            Check(attempts == 4 && journey.State?.Facts["c26.morning"] == "seen" &&
                journey.State.Facts["c26.legacy"] == legacy, "후일담이 결말을 교체하거나 중복 재생");
        }
        Console.WriteLine($"본편 결말 · {title} · v3/v4 파일 잠금, 재시도, 재개, 현장·정착지 E, 의뢰·회고 통과");
    }

    private static int Occurrences(string text, string phrase) => text.Split(phrase, StringSplitOptions.None).Length - 1;

    private static string Capture(string input, Action action)
    {
        var originalIn = Console.In;
        var originalOut = Console.Out;
        using var reader = new StringReader(input);
        using var output = new StringWriter();
        try
        {
            Console.SetIn(reader);
            Console.SetOut(output);
            action();
            return output.ToString();
        }
        finally { Console.SetIn(originalIn); Console.SetOut(originalOut); }
    }
}
