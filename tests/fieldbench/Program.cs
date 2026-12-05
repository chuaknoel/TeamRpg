using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using TeamRpg;

const BindingFlags StaticPrivate = BindingFlags.NonPublic | BindingFlags.Static;
var assembly = typeof(SeasonJourney).Assembly;
var dialogue = assembly.GetType("TeamRpg.Dialogue", true)!;
var show = dialogue.GetMethod("Show")!.CreateDelegate<Func<string,string,int,int,bool>>();
var begin = dialogue.GetMethod("BeginPassage", StaticPrivate);
var validate = typeof(SeasonJourney).GetMethod("Validate", StaticPrivate)!
    .CreateDelegate<Action<SeasonState?,int,string?>>();
string originalCwd = Directory.GetCurrentDirectory();
string? oldProfile = Environment.GetEnvironmentVariable("TEAMRPG_SAVE_DIR");
string temporary = Directory.CreateTempSubdirectory("teamrpg-fieldbench-").FullName;
string profile = Path.Combine(temporary, "profile");
string path = Path.Combine(profile, "read-lines.v1");
var screen = Console.Out;
try
{
    Directory.SetCurrentDirectory(temporary);
    Environment.SetEnvironmentVariable("TEAMRPG_SAVE_DIR", "profile");
    var captured = new StringWriter();
    Console.SetOut(captured);
    // 프리뷰에서 실제로 쓰이는 구조와 같이 한 장면의 인접한 즉시 출력만 묶는다.
    using var definitions = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "fixture.json")));
    var expected = definitions.RootElement[0].GetProperty("expected").Deserialize<Dictionary<string,string>>()!;
    var state = new SeasonState(10, "done", expected);
    const int count = 64;
    int growths = 0;
    long length = 0;
    void ObserveGrowth()
    {
        long observed = File.Exists(path) ? new FileInfo(path).Length : 0;
        if (observed != length) growths++;
        length = observed;
    }
    IDisposable? Start() => (IDisposable?)begin?.Invoke(null, null);
    using (Start())
    {
        for (int i = 0; i < count; i++)
        {
            Assert(show("probe." + i, $"대사 {i}", 0, 1), "첫 읽기 누락");
            ObserveGrowth();
        }
        Assert(!show("probe.0", "대사 0", 0, 1), "묶음 안의 중복이 초독으로 표시됨");
    }
    ObserveGrowth();
    Assert(growths == (begin == null ? count : 1), "파일 크기 증가 지점");
    Assert(File.ReadLines(path).Count() == count && captured.ToString().Contains("대사 63"), "화면/디스크 누락");
    captured.GetStringBuilder().Clear();
    using (Start())
    {
        for (int i = 0; i < count; i++) Assert(!show("probe." + i, $"대사 {i}", 0, 1), "재독에서 초독");
    }
    ObserveGrowth();
    Assert(captured.ToString().Contains("대사 63") && File.ReadLines(path).Count() == count, "재독 출력 또는 쓰기");
    Assert(show("solo","선택 전 문장",0,1) && File.ReadLines(path).Count() == count+1, "단독 대사 즉시 보존");

    if (begin != null)
    {
        using (var guard = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
            using (Start()) Assert(show("locked","잠긴 파일",0,1),"초독 표시");
        File.AppendAllText(path, "깨진마지막", Encoding.UTF8);
        Directory.SetCurrentDirectory(originalCwd);
        using (Start()) Assert(show("fresh","새 줄",0,1),"프로필 경로 이동");
        var reopen = Activator.CreateInstance(assembly.GetType("TeamRpg.ReadHistory",true)!, profile)!;
        var seen = reopen.GetType().GetMethod("Contains")!;
        string Hash(string id, string text) => (string)dialogue.GetMethod("ReadKey",StaticPrivate)!.Invoke(null,[id,text,1])!;
        foreach(var (id, line) in new[] { ("solo","선택 전 문장"), ("locked","잠긴 파일"), ("fresh","새 줄") })
            Assert((bool)seen.Invoke(reopen,[Hash(id,line)])!, "다시 연 프로필에서 키 누락 · " + id);
    }

    void MustReject(SeasonState invalid)
    {
        try { validate(invalid,4,"public"); } catch (InvalidDataException) { return; }
        throw new Exception("잘못된 사실을 허용했습니다.");
    }
    var foreign = new SeasonState(4,"start",new() { ["c5.gear"]="cloth" });
    MustReject(foreign);
    var wrong = new Dictionary<string,string>(expected) {["c7.facility"]="unknown"};
    MustReject(state with { Facts = wrong });
    var external = new Dictionary<string,string>(expected) {["guide"]="public"};
    MustReject(state with { Facts = external });

    for(int i=0;i<500;i++) validate(state,4,"public");
    var times = new List<double>();
    var bytes = new List<long>();
    const int iterations = 2000;
    for (int run=0;run<5;run++)
    {
        var watch = Stopwatch.StartNew();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for(int i=0;i<iterations;i++) validate(state,4,"public");
        bytes.Add(GC.GetAllocatedBytesForCurrentThread() - before);
        times.Add(watch.Elapsed.TotalMilliseconds);
    }
    Console.SetOut(screen);
    Console.WriteLine($"즉시 출력 {count}줄 · 파일 크기 증가 {growths}회 · 이력 키 {count}개");
    Console.WriteLine($"완료 상태 {expected.Count}개 사실 · {iterations}회 × 5, 중앙값 {times.Order().ElementAt(2):F2} ms · {bytes.Order().ElementAt(2)} allocated B");
}
finally
{
    Console.SetOut(screen);
    Directory.SetCurrentDirectory(originalCwd);
    Environment.SetEnvironmentVariable("TEAMRPG_SAVE_DIR", oldProfile);
    if (File.Exists(path)) File.Delete(path);
    if (Directory.Exists(profile)) Directory.Delete(profile);
    Directory.Delete(temporary);
}
static void Assert(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}
