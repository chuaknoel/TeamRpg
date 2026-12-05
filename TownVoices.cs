using System.Text.Json;

namespace TeamRpg;

internal static class TownVoices
{
    private sealed record Question(string Id, string Label, SeasonLine[] Reply);
    private sealed record Resident(string Id, string Name, string Trade, int AfterChapter, string Greeting, Question[] Questions);
    private static readonly Lazy<Resident[]> residents = new(Load);

    internal static void Validate() { _ = residents.Value; _ = RequestCatalog.All; }
    internal static bool Knows(string id) => residents.Value.Any(p => p.Id == id);
    internal static bool Available(string id, int completed) => residents.Value.Any(p => p.Id == id && p.AfterChapter <= completed);
    internal static string NameOf(string id) => residents.Value.First(p => p.Id == id).Name;

    private static Resident[] Load()
    {
        var result = new List<Resident>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var names = new HashSet<string>(StringComparer.Ordinal);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        var books = SeasonCatalog.Load();
        foreach (var file in GameContentPath.Files(Dialogue.Asset("residents"), "*.ko.json").Order(StringComparer.Ordinal))
        {
            using var source = GameContentPath.Open(file);
            var group = JsonSerializer.Deserialize<Resident[]>(source, options);
            if (group is not { Length: > 0 }) throw new InvalidDataException($"{Path.GetFileName(file)} · 주민이 없습니다.");
            foreach (var person in group)
            {
                if (person == null || string.IsNullOrWhiteSpace(person.Id) || !ids.Add(person.Id) ||
                    string.IsNullOrWhiteSpace(person.Name) || !names.Add(person.Name) || string.IsNullOrWhiteSpace(person.Trade) ||
                    string.IsNullOrWhiteSpace(person.Greeting) || person.AfterChapter < 0 || person.AfterChapter > books.Keys.Max() ||
                    person.Questions is not {Length: > 0})
                    throw new InvalidDataException($"{Path.GetFileName(file)} · 주민 이름, 등장 시점과 질문을 확인하세요.");
                var questionIds = new HashSet<string>(StringComparer.Ordinal);
                foreach (var q in person.Questions)
                {
                    if (q == null || string.IsNullOrWhiteSpace(q.Id) || !questionIds.Add(q.Id) || string.IsNullOrWhiteSpace(q.Label) ||
                        q.Reply is not {Length: > 0} || q.Reply.Any(line => line == null || string.IsNullOrWhiteSpace(line.Text) ||
                            line.When == null || line.Unless == null ||
                            line.When.Any(p => !SeasonCatalog.IsConditionDefined(p.Key, p.Value, false)) ||
                            line.Unless.Any(p => !SeasonCatalog.IsConditionDefined(p.Key, p.Value, true))) ||
                        !q.Reply.Any(line => line.When.Count == 0 && line.Unless.Count == 0))
                        throw new InvalidDataException($"{Path.GetFileName(file)} · {person.Name}의 질문과 기본 답을 확인하세요.");
                }
                result.Add(person);
            }
        }
        if (!result.Any(person => person.AfterChapter == 0)) throw new InvalidDataException("정착지에서 처음 만날 주민이 없습니다.");
        return result.ToArray();
    }

    internal static void Open(int completed, IReadOnlyDictionary<string,string> facts)
        => Browse(completed, facts, null, null);

    internal static void Browse(int completed, IReadOnlyDictionary<string,string> facts, RequestJournal? requests, Func<bool>? save)
        => Conversations(completed, facts, requests, save, null);

    internal static void BrowseFrom(int completed, IReadOnlyDictionary<string,string> facts, RequestJournal? requests,
        Func<bool>? save, string firstResident)
        => Conversations(completed, facts, requests, save, firstResident.Trim());

    internal static void Conversations(int completed, IReadOnlyDictionary<string,string> facts, RequestJournal? requests,
        Func<bool>? save, string? direct, RoadJournal? road = null)
    {
        var people = residents.Value.Where(p => p.AfterChapter <= completed)
            .Select((person, index) => (Person: person, Number: index + 1)).ToArray();
        var visible = people;
        while (true)
        {
            string? input;
            Resident? person;
            if (direct != null)
            {
                person = Array.Find(people, e => e.Person.Name.Equals(direct, StringComparison.OrdinalIgnoreCase) ||
                    e.Person.Id.Equals(direct, StringComparison.OrdinalIgnoreCase)).Person;
                if (person == null) { Console.WriteLine("지금 만날 수 있는 이름이 아닙니다. N으로 주민 목록을 확인하세요."); return; }
                direct = null;
            }
            else
            {
                Console.WriteLine("\n[정착지 사람들]");
                if (requests != null) ResidentRequests.WriteActive(requests);
                foreach (var entry in visible) Console.WriteLine($"{entry.Number}. {entry.Person.Name} · {entry.Person.Trade}");
                if (visible.Length == 0) Console.WriteLine("일치하는 주민이 없습니다.");
                Console.WriteLine("F 검색어. 이름·일로 찾기   L. 전체 목록");
                Console.Write("이름 또는 번호 · 0. 원래 장소로: ");
                input = Screen.ReadChoice()?.Trim();
                if (input == null || input == "0") return;
                if (string.Equals(input, "l", StringComparison.OrdinalIgnoreCase)) { visible = people; continue; }
                if (input.StartsWith("f ", StringComparison.OrdinalIgnoreCase))
                {
                    string query = input[2..].Trim();
                    visible = people.Where(e => e.Person.Name.Contains(query) || e.Person.Trade.Contains(query)).ToArray();
                    continue;
                }
                int.TryParse(input, out int index);
                person = Array.Find(visible, e => e.Number == index || e.Person.Name == input).Person;
                if (person == null) { Console.WriteLine("목록의 이름이나 번호를 입력하세요."); continue; }
            }

            Console.WriteLine($"\n[{person.Name} · {person.Trade}]");
            Dialogue.Show($"resident.{person.Id}.hello", person.Greeting);
            bool hasMemories = road?.Memories(person.Id) == true;
            if (requests != null) hasMemories |= ResidentRequests.Echoes(person.Id, requests);
            while (true)
            {
                for (int i = 0; i < person.Questions.Length; i++) Console.WriteLine($"{i + 1}. {person.Questions[i].Label}");
                if (requests != null) Console.WriteLine("R. 주민 부탁과 후일담");
                if (hasMemories) Console.WriteLine("H. 길에서 들은 후일담 다시 읽기");
                Console.Write("L. 다른 사람 찾기   0. 원래 장소로 (Esc): ");
                input = Screen.ReadChoice(escapeAsBack: true)?.Trim();
                if (input == null || input == "0") return;
                if (string.Equals(input, "l", StringComparison.OrdinalIgnoreCase)) { visible = people; break; }
                if (hasMemories && string.Equals(input, "h", StringComparison.OrdinalIgnoreCase))
                {
                    road?.Recall(person.Id);
                    if (requests != null) ResidentRequests.Echoes(person.Id, requests, replayRoad: true);
                    continue;
                }
                if (requests != null && save != null && string.Equals(input, "r", StringComparison.OrdinalIgnoreCase))
                {
                    ResidentRequests.Open(person.Id, completed, facts, requests, save);
                    continue;
                }
                if (!int.TryParse(input, out int q) || q < 1 || q > person.Questions.Length)
                { Console.WriteLine("질문 번호를 입력하세요."); continue; }
                var question = person.Questions[q - 1];
                using var passage = Dialogue.BeginPassage();
                for (int i = 0; i < question.Reply.Length; i++)
                    if (question.Reply[i].Matches(facts))
                        Dialogue.Show($"resident.{person.Id}.{question.Id}.{i}", question.Reply[i].Text);
            }
        }
    }
}
