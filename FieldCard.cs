using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace TeamRpg;

internal static class FieldCard
{
    internal static int Export(string[] args)
    {
        if (args.Length != 3 || !Path.GetExtension(args[2]).Equals(".html", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("사용법 · --field-card <save.json> <새 파일.html>");
        var slot = SaveStore.Read(args[1]);
        string page = RenderSave(slot.World, slot.Player.Job);
        using var output = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(output, new UTF8Encoding(false));
        writer.Write(page);
        return 0;
    }

    internal static void Open(SeasonState state, IReadOnlyDictionary<string,string> facts)
        => OpenPage(() => Render(state, facts));

    internal static void OpenSave(WorldCheckpoint world, string job) => OpenPage(() => RenderSave(world, job));

    private static string RenderSave(WorldCheckpoint world, string job)
    {
        if (world.Season == null && world.ChapterThreeStep < 4) return RenderOpening(OpeningCards.FromSave(world, job));
        var state = world.Season ?? new SeasonState(4, SeasonCatalog.Load()[4].Start, new());
        var facts = SeasonJourney.Context(state, world.GuideConsent!, world.Recipient!.Value, world.ChapterTwoVerdict!);
        return Render(state, facts);
    }

    internal static void OpenOpening(OpeningCard card) => OpenPage(() => RenderOpening(card));

    private static void OpenPage(Func<string> render)
    {
        try
        {
            string directory = Path.Combine(Path.GetTempPath(),"IntoTheAbyss-FieldCards");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory,$"field-{Environment.ProcessId}.html");
            File.WriteAllText(path, render());
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose(); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            { Console.WriteLine($"브라우저에서 이 파일을 열 수 있습니다 · {path}"); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
        { Console.WriteLine($"장면 카드를 열 수 없습니다 · {ex.Message}"); }
    }

    private static string Render(SeasonState state, IReadOnlyDictionary<string,string> facts)
    {
        var books = SeasonCatalog.Load();
        var book = books[state.Chapter];
        var node = book.Nodes[state.Node];
        var view = FieldPresentation.Resolve(book.Number,state.Node,facts);
        var choices = node.Choices.Where(c => c.Matches(facts)).Select(c => c.Label).ToList();
        var next = new SeasonJourney(state).NextBook;
        if (next != null) choices.Add($"다음 장 · {next.Title}");
        return RenderPage($"제{book.Number}장 · {book.Title}", node.Title, node.Goal,
            node.Lines.Where(l => l.Matches(facts)).Select(l => l.Text), choices, "정착지로 돌아가기", view,
            next == null ? null : $"다음 장 · 제{next.Number}장 {next.Title}");
    }

    private static string RenderOpening(OpeningCard card)
    {
        var site = FieldPresentation.Opening(card.Site);
        return RenderPage(site.Chapter, site.Title, card.Goal ?? site.Goal, card.Lines, card.Choices, card.Back,
            FieldPresentation.OpeningView(site), enter: card.Enter);
    }

    private static string RenderPage(string chapter, string title, string goal, IEnumerable<string> lines,
        IEnumerable<string> choices, string? back, FieldView? view, string? nextGoal = null, string? enter = null)
    {
        string E(string value) => WebUtility.HtmlEncode(value);
        string Media(FieldAsset asset)
        {
            if (FieldPresentation.MediaPath(asset) is not {} source) return "";
            string uri = E(new Uri(source).AbsoluteUri);
            return asset.Kind == "ambience"
                ? $"<audio controls preload=\"none\" aria-label=\"{E(asset.Label)}\" src=\"{uri}\"></audio>"
                : $"<img alt=\"{E(asset.Description ?? asset.Label)}\" src=\"{uri}\">";
        }
        var fields = new Dictionary<string,string>
        {
            ["chapter"] = E(chapter), ["title"] = E(title),
            ["location"] = view == null ? "" : E(view.Background.Label),
            ["backdrop"] = view == null ? "" : Media(view.Background),
            ["people"] = view == null ? "" : string.Concat(view.Portraits.Select(p =>
                $"<figure>{Media(p)}<figcaption>{E(p.Label)}</figcaption></figure>")),
            ["ambience"] = view?.Ambience is {} sound
                ? $"<figure class=\"ambience\"><figcaption>{E(sound.Description ?? sound.Label)}</figcaption>{Media(sound)}</figure>" : "",
            ["signal"] = view?.Signal is {} signal ? E(signal) : "", ["goal"] = E(nextGoal ?? goal),
            ["afterword"] = nextGoal == null ? "" : $"<h2>이곳에서 더 할 일</h2><p>{E(goal)}</p>",
            ["lines"] = string.Concat(lines.Select(line => $"<p>{E(line)}</p>")),
            ["choices"] = string.Concat(choices.Select(choice => $"<li>{E(choice)}</li>")) +
                (enter == null ? "" : $"<li class=\"key\">Enter · {E(enter)}</li>") +
                (back == null ? "" : $"<li value=\"0\">{E(back)}</li>")
        };
        using var source = GameContentPath.Open(GameContentPath.For("presentation/field-card.html"));
        using var reader = new StreamReader(source);
        string template = reader.ReadToEnd();
        return Regex.Replace(template, @"\{\{(\w+)\}\}", match => fields[match.Groups[1].Value]);
    }
}
