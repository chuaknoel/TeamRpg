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
        var world = SaveStore.Read(args[1]).World;
        if (world.Season is not {} state || world.GuideConsent == null ||
            world.Recipient == null || world.ChapterTwoVerdict == null)
            throw new InvalidDataException("후속 원정 현장이 있는 저장 파일을 선택하세요.");
        var facts = SeasonJourney.Context(state, world.GuideConsent, world.Recipient.Value, world.ChapterTwoVerdict);
        string page = Render(state, facts);
        using var output = new FileStream(args[2], FileMode.CreateNew, FileAccess.Write, FileShare.None);
        using var writer = new StreamWriter(output, new UTF8Encoding(false));
        writer.Write(page);
        return 0;
    }

    internal static void Open(SeasonState state, IReadOnlyDictionary<string,string> facts)
    {
        try
        {
            string directory = Path.Combine(Path.GetTempPath(),"IntoTheAbyss-FieldCards");
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory,$"field-{Environment.ProcessId}.html");
            File.WriteAllText(path, Render(state, facts));
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })?.Dispose(); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            { Console.WriteLine($"브라우저에서 이 파일을 열 수 있습니다 · {path}"); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { Console.WriteLine($"장면 카드를 열 수 없습니다 · {ex.Message}"); }
    }

    private static string Render(SeasonState state, IReadOnlyDictionary<string,string> facts)
    {
        var books = SeasonCatalog.Load();
        var book = books[state.Chapter];
        var node = book.Nodes[state.Node];
        var view = FieldPresentation.Resolve(book.Number,state.Node,facts);
        string E(string value) => WebUtility.HtmlEncode(value);
        string Media(FieldAsset asset)
        {
            if (FieldPresentation.MediaPath(asset) is not {} source) return "";
            string uri = E(new Uri(source).AbsoluteUri);
            return asset.Kind == "ambience"
                ? $"<audio controls preload=\"none\" aria-label=\"{E(asset.Label)}\" src=\"{uri}\"></audio>"
                : $"<img alt=\"{E(asset.Description ?? asset.Label)}\" src=\"{uri}\">";
        }
        var choices = node.Choices.Where(c => c.Matches(facts)).Select(c => $"<li>{E(c.Label)}</li>").ToList();
        if (new SeasonJourney(state).NextBook is {} next)
            choices.Add($"<li>다음 장 · {E(next.Title)}</li>");
        var fields = new Dictionary<string,string>
        {
            ["chapter"] = $"제{book.Number}장 · {E(book.Title)}", ["title"] = E(node.Title),
            ["location"] = view == null ? "" : E(view.Background.Label),
            ["backdrop"] = view == null ? "" : Media(view.Background),
            ["people"] = view == null ? "" : string.Concat(view.Portraits.Select(p =>
                $"<figure>{Media(p)}<figcaption>{E(p.Label)}</figcaption></figure>")),
            ["ambience"] = view?.Ambience is {} sound
                ? $"<figure class=\"ambience\"><figcaption>{E(sound.Description ?? sound.Label)}</figcaption>{Media(sound)}</figure>" : "",
            ["signal"] = view?.Signal is {} signal ? E(signal) : "", ["goal"] = E(node.Goal),
            ["lines"] = string.Concat(node.Lines.Where(l => l.Matches(facts)).Select(l => $"<p>{E(l.Text)}</p>")),
            ["choices"] = string.Concat(choices)
        };
        string template = File.ReadAllText(GameContentPath.For("presentation/field-card.html"));
        return Regex.Replace(template, @"\{\{(\w+)\}\}", match => fields[match.Groups[1].Value]);
    }
}
