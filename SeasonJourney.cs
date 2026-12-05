using System.Text.Json.Serialization;

namespace TeamRpg;

public sealed record SeasonState(
    [property: JsonRequired] int Chapter,
    [property: JsonRequired] string Node,
    [property: JsonRequired] Dictionary<string, string> Facts);

public sealed class SeasonJourney
{
    public SeasonState? State { get; private set; }
    public SeasonJourney(SeasonState? state = null) => State = state;

    internal SeasonBook? NextBook
    {
        get
        {
            var books = SeasonCatalog.Load();
            return State is {} state && state.Node == books[state.Chapter].End &&
                state.Facts.GetValueOrDefault($"c{state.Chapter}.done") == "yes"
                ? books.GetValueOrDefault(state.Chapter + 1) : null;
        }
    }

    internal bool StartNext(SeasonBook book, Func<bool> save) =>
        Checkpoint(State! with { Chapter = book.Number, Node = book.Start }, save);

    // Checkpoint is authoritative. Output and one-time notifications follow only after a successful write.
    internal bool Checkpoint(SeasonState proposed, Func<bool> save)
    {
        var previous = State;
        State = proposed;
        try
        {
            if (save()) return true;
        }
        catch
        {
            State = previous;
            throw;
        }
        State = previous;
        return false;
    }

    internal static Dictionary<string, string> Context(SeasonState state, string consent, ReportTarget recipient, string verdict) =>
        new(state.Facts, StringComparer.Ordinal)
        {
            ["guide"] = consent, ["first"] = recipient == ReportTarget.Crown ? "crown" : "family", ["verdict"] = verdict
        };

    internal static SeasonState Follow(SeasonState current, SeasonChoice choice, string consent)
    {
        var facts = new Dictionary<string, string>(current.Facts, StringComparer.Ordinal);
        foreach (var (key, value) in choice.Set) facts[key] = value;
        if (choice.Set.TryGetValue("c4.report", out var report))
        {
            facts["c4.contact"] = consent switch
            {
                "public" when report == "rollcall" => "call",
                "family" => "family",
                _ => "none"
            };
        }
        return new SeasonState(current.Chapter, choice.To, facts);
    }

    internal static void Validate(SeasonState? state, int previousChapterStep, string? consent)
    {
        if (state == null) return;
        var chapters = SeasonCatalog.Load();
        if (previousChapterStep != 4 || string.IsNullOrEmpty(consent) || state.Facts == null ||
            string.IsNullOrEmpty(state.Node) || !chapters.TryGetValue(state.Chapter, out var chapter) ||
            !chapter.Nodes.ContainsKey(state.Node) || !SeasonCatalog.AcceptsFacts(state))
            throw new InvalidDataException("후속 장의 현장 또는 조사 기록이 올바르지 않습니다.");
        for (int i = 4; i <= state.Chapter; i++)
        {
            bool finished = state.Facts.GetValueOrDefault($"c{i}.done") == "yes";
            if ((i < state.Chapter || state.Node == chapters[i].End) && !finished)
                throw new InvalidDataException("앞 장의 종결 기록이 없습니다.");
            if (finished && !chapters[i].CompletionFacts.All(state.Facts.ContainsKey))
                throw new InvalidDataException($"{i}장 종결에 필요한 조사 또는 결정 기록이 없습니다.");
        }
        bool signed = state.Facts.TryGetValue("c4.report", out var report);
        bool contacted = state.Facts.TryGetValue("c4.contact", out var contact);
        if (signed != contacted ||
            (signed && (contact != (consent == "public" && report == "rollcall" ? "call" :
                consent == "family" ? "family" : "none") ||
                !new[] { "c4.clinic", "c4.tags", "c4.echo" }.All(key => state.Facts.ContainsKey(key)))) ||
            (state.Facts.ContainsKey("c4.done") && !signed))
            throw new InvalidDataException("4장 확인 자료와 전달 범위가 맞지 않습니다.");
        if (state.Chapter == 4)
        {
            bool needsProof = state.Node is "archive" or "format" or "previewRoll" or "previewSeal";
            bool needsEcho = state.Node is "format" or "previewRoll" or "previewSeal";
            if (needsProof && (!state.Facts.ContainsKey("c4.clinic") || !state.Facts.ContainsKey("c4.tags")) ||
                needsEcho && !state.Facts.ContainsKey("c4.echo") ||
                state.Node == "king" && !signed ||
                signed && state.Node is "start" or "clinic" or "tags" or "tags2" or "archive" or "format" or "previewRoll" or "previewSeal")
                throw new InvalidDataException("4장 현장과 확인한 자료가 맞지 않습니다.");
        }
    }
}
