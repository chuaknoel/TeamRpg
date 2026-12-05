using System.Reflection;
using TeamRpg;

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
