using System.Reflection;
using TeamRpg;

using var profile = new FinaleChecks.IsolatedProfile();
var open = typeof(SeasonJourney).Assembly.GetType("TeamRpg.SeasonConsole", true)!.GetMethod("Open")!;
int passed = 0;
foreach (var recipient in new[] { ReportTarget.Crown, ReportTarget.Family })
foreach (var testimony in new[] { "public", "sealed" })
foreach (var report in new[] { "rollcall", "sealed" })
{
    var journey = new SeasonJourney();
    var third = new ChapterThreeProgress();
    string consent = ChapterThreeProgress.ConsentFor(recipient, testimony)!;
    third.Restore(4, consent, 4, testimony, recipient);
    string expected = consent == "family" ? "family" :
        consent == "public" && report == "rollcall" ? "call" : "none";
    string[] input = ["1","1","1","1","1","1","1",report == "rollcall" ? "1" : "2","1","1","0"];
    var output = new List<string>();
    var originalIn = Console.In;
    var originalOut = Console.Out;
    try
    {
        Console.SetIn(new StringReader(string.Join("\n", input)));
        Console.SetOut(TextWriter.Null);
        open.Invoke(null, [journey, third, recipient, testimony, (Func<bool>)(() => true),
            (Func<string,bool>)(_ => throw new Exception("선택 전투가 강제로 열림")),
            (Action<string,string>)((_, line) => output.Add(line))]);
        var state = journey.State ?? throw new Exception("결말 저장 누락");
        if (state.Node != "done" || state.Facts["c4.report"] != report ||
            state.Facts["c4.contact"] != expected || state.Facts["c4.done"] != "yes" ||
            output.Count(x => x.Contains("여울")) != (expected == "call" ? 1 : 0))
            throw new Exception($"최종 보고 또는 공개 범위 불일치 · {recipient}/{testimony}/{report}");
        output.Clear();
        Console.SetIn(new StringReader("0\n"));
        open.Invoke(null, [journey, third, recipient, testimony, (Func<bool>)(() => throw new Exception("재방문 기록 중복")),
            (Func<string,bool>)(_ => false), (Action<string,string>)((_, line) => output.Add(line))]);
        if (output.Any(x => x.Contains("여울"))) throw new Exception("재방문에서 중복 호명");
        passed++;
    }
    finally { Console.SetIn(originalIn); Console.SetOut(originalOut); }
}
Console.WriteLine($"4장 실제 콘솔 핸들러 · 공개 범위와 재방문 {passed}/8");

var paths = Path.Combine(AppContext.BaseDirectory, "paths");
var previousRoutes = new Dictionary<string,Dictionary<string,string>>();
if (Directory.Exists(paths))
foreach (string path in Directory.GetFiles(paths, "ch*.json").Order())
{
    int chapter = int.Parse(Path.GetFileNameWithoutExtension(path).Substring(2));
    var options = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
    var cases = System.Text.Json.JsonSerializer.Deserialize<PlayRoute[]>(File.ReadAllText(path), options)!;
    foreach (var route in cases)
    {
        var third = new ChapterThreeProgress();
        var who = route.Recipient == "crown" ? ReportTarget.Crown : ReportTarget.Family;
        third.Restore(4, route.Guide, 4, route.Verdict, who);
        var prior = route.Prior ?? previousRoutes[route.Role];
        var expectedState = route.Prior != null ? route.Expected : new Dictionary<string,string>(prior);
        if (route.Prior == null)
            foreach (var (key, value) in route.Expected) expectedState[key] = value;
        var journey = new SeasonJourney(new SeasonState(chapter, "start", prior));
        var calls = new List<string>();
        var originalIn = Console.In;
        var originalOut = Console.Out;
        try
        {
            var input = string.Join("\n", route.Commands.Append(0));
            Console.SetIn(new StringReader((chapter == 7 ? "J\n" : "") + input));
            Console.SetOut(TextWriter.Null);
            open.Invoke(null, [journey, third, who, route.Verdict, (Func<bool>)(() => true),
                (Func<string,bool>)(encounter => { calls.Add(encounter); return true; }),
                (Action<string,string>)((_, line) => {
                    if (line.Contains("여울")) throw new Exception("후속 원정에서 선택명 노출");
                })]);
        }
        finally { Console.SetIn(originalIn); Console.SetOut(originalOut); }
        if (journey.State?.Node != "done" || !calls.SequenceEqual(route.Battles) ||
            !expectedState.OrderBy(p => p.Key).SequenceEqual(journey.State.Facts.OrderBy(p => p.Key)))
            throw new Exception($"{chapter}장 {route.Role} · 경로 또는 저장 결과 불일치");
        if (chapter == 26)
            FinaleChecks.Run(open, route, third, who, prior, profile.DirectoryName);
        previousRoutes[route.Role] = journey.State.Facts;
    }
    Console.WriteLine($"제{chapter}장 · 콘솔 선택 재생과 이전 장 기록 대조 {cases.Length}/{cases.Length}");
}

record PlayRoute(string Role, Dictionary<string,string>? Prior, string Recipient, string Verdict, string Guide,
    int[] Commands, string[] Battles, Dictionary<string,string> Expected);
