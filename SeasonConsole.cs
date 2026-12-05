namespace TeamRpg;

internal static class SeasonConsole
{
    internal static string RetryLocation(SeasonJourney journey)
    {
        var (state, book) = Current(journey);
        return $"제{book.Number}장 · {book.Nodes[state.Node].Title}";
    }
    public static string CheckpointSummary(SeasonJourney journey) 
    {
        var (state, book) = Current(journey);
        if (MainEnding.For(state) is {} ending) return $"본편 결말 〈{ending.Title}〉을 기록했다.";
        if (state.Node == book.End) return $"제{book.Number}장 〈{book.Title}〉을 마쳤다.";
        return $"제{book.Number}장 〈{book.Title}〉 · {book.Nodes[state.Node].Title}에서 기록을 남겼다.";
    }

    public static string Goal(SeasonJourney journey, int previousStep)
    {
        if (previousStep != 4) return "길잡이에게 전달 범위를 확인하면 후방 진료소로 간다.";
        var (state, book) = Current(journey);
        if (MainEnding.For(state) is {} ending) return $"본편 완료 · 〈{ending.Title}〉. 주민 부탁과 지난 기록을 돌아볼 수 있다.";
        return $"[제{book.Number}장 · {book.Title}] {book.Nodes[state.Node].Goal}";
    }

    private static (SeasonState, SeasonBook) Current(SeasonJourney journey)
    {
        var books = SeasonCatalog.Load();
        var state = journey.State ?? new SeasonState(4, books[4].Start, new());
        return (state, books[state.Chapter]);
    }

    internal static void Speak(SeasonLine[] lines, string prefix, Dictionary<string,string> context, Action<string,string> speak)
    {
        using var passage = Dialogue.BeginPassage();
        for (int i = 0; i < lines.Length; i++)
            if (lines[i].Matches(context)) speak($"{prefix}.{i}", lines[i].Text);
    }

    private static void WriteNumberedChoices(SeasonChoice[] choices, int chapter, SeasonBook? nextBook,
        bool markEnding, bool enterContinues)
    {
        if (nextBook != null)
            Console.WriteLine($"{choices.Length + 1}. 다음 장 · {nextBook.Title}" + (enterContinues ? "  [Enter로 계속]" : ""));
        for (int i = 0; i < choices.Length; i++)
        {
            var choice = choices[i];
            string ending = markEnding && choice.Set.ContainsKey($"c{chapter}.done") ? "  [장 마침]" : "";
            Console.WriteLine($"{i + 1}. {choice.Label}{ending}");
        }
    }

    private static void Preview(string number, SeasonChoice[] choices, int chapter, SeasonBook? nextBook, bool markEnding)
    {
        int count = choices.Length + (nextBook == null ? 0 : 1);
        if (count == 0)
        {
            Console.WriteLine("지금 미리 볼 번호가 없습니다.");
            return;
        }
        int index;
        if (!int.TryParse(number, out index) || index < 1 || index > count)
        {
            Console.WriteLine("[미리 볼 선택]");
            WriteNumberedChoices(choices, chapter, nextBook, markEnding, enterContinues: false);
            while (true)
            {
                Console.Write($"미리 볼 번호 1~{count} (0/Esc/Enter. 현장으로): ");
                string? retry = Screen.ReadChoice(escapeAsBack: true)?.Trim();
                if (string.IsNullOrEmpty(retry) || retry == "0") return;
                if (retry.StartsWith("v", StringComparison.OrdinalIgnoreCase)) retry = retry[1..].Trim();
                if (int.TryParse(retry, out index) && index >= 1 && index <= count) break;
                Console.WriteLine("표시된 번호를 입력하세요.");
            }
        }
        if (index > choices.Length)
        {
            Console.WriteLine($"[미리보기] 다음 장 · {nextBook!.Title}. 완료 기록을 가지고 첫 현장으로 갑니다.");
            return;
        }
        var option = choices[index - 1];
        string effect = option.Preview ?? (option.Battle != null ? "현장 전투에 진입합니다."
            : option.Set.ContainsKey($"c{chapter}.done") ? "이 결정으로 장을 마칩니다."
            : option.Set.Count > 0 ? "선택한 행동이 조사 기록에 남습니다." : "장면을 살펴봅니다.");
        Console.WriteLine($"[미리보기] {option.Label}\n{effect}");
    }

    public static void Open(SeasonJourney journey, ChapterThreeProgress previous, ReportTarget? recipient,
        string? verdict, Func<bool> checkpoint, Func<string,bool> battle, Action<string,string> speak)
        => OpenWithResidents(journey, previous, recipient, verdict, checkpoint, battle, speak,
            (completed,facts,name) =>
            {
                if (name == null) TownVoices.Open(completed,facts);
                else TownVoices.BrowseFrom(completed,facts,null,null,name);
            });

    internal static void OpenWithResidents(SeasonJourney journey, ChapterThreeProgress previous, ReportTarget? recipient,
        string? verdict, Func<bool> checkpoint, Func<string,bool> battle, Action<string,string> speak,
        Action<int,IReadOnlyDictionary<string,string>,string?> visitResidents,
        Action<int,IReadOnlyDictionary<string,string>>? visitRequests = null,
        Func<int,string?>? roadHint = null, Action<int>? visitRoad = null,
        Func<int,int,string?>? requestNotice = null)
    {
        if (previous.Step != 4 || previous.GuideConsent == null || recipient == null || verdict == null)
        {
            Console.WriteLine(Goal(journey, previous.Step));
            return;
        }
        string consent = previous.GuideConsent;
        bool showNewEnding = false;
        while (true)
        {
            var (state, book) = Current(journey);
            var node = book.Nodes[state.Node];
            var context = SeasonJourney.Context(state, consent, recipient.Value, verdict);
            string key = $"season.{book.Number}.{state.Node}";
            var ending = MainEnding.For(state);
            var nextBook = journey.NextBook;
            string fieldGoal = nextBook == null ? $"지금 할 일 · {node.Goal}" : $"이곳에서 더 할 일 · {node.Goal}";
            var view = FieldPresentation.Resolve(book.Number, state.Node, context);
            Console.WriteLine($"\n[제{book.Number}장 · {book.Title}] {node.Title}");
            if (view != null)
            {
                Console.WriteLine(view.Signal ?? view.Background.Label);
                if (view.Portraits.Length > 0)
                    Console.WriteLine("함께 있는 주민 · " + string.Join(" / ", view.Portraits.Select(a => a.Label)));
                Console.WriteLine(fieldGoal);
            }
            if (ending == null)
                Speak(node.Lines, key, context, speak);
            else if (showNewEnding)
            {
                MainEnding.Show(state, context, speak);
                showNewEnding = false;
            }
            var choices = node.Choices.Where(c => c.Matches(context)).ToArray();
            void ShowChoices(bool showGoal = true)
            {
                if (showGoal) Console.WriteLine(fieldGoal);
                WriteNumberedChoices(choices, book.Number, nextBook, view != null, enterContinues: true);
                if (ending != null) Console.WriteLine($"E. 결말과 크레디트 다시 보기 · {ending.Title}");
                if (choices.Length > 0 || nextBook != null)
                    Console.WriteLine(book.Notes.Length > 0
                        ? "J. 현장 수첩 펼치기   V 번호. 선택 미리보기"
                        : "V 번호. 선택 미리보기");
                else if (book.Notes.Length > 0) Console.WriteLine("J. 현장 수첩 펼치기");
                if (view != null) Console.WriteLine("N 이름. 바로 대화   P. 장면 카드 열기");
                if (roadHint?.Invoke(book.Number) is string hint) Console.WriteLine($"T. 길에서 만난 일 · {hint}");
                string? notice = requestNotice?.Invoke(book.Number,
                    state.Facts.GetValueOrDefault($"c{book.Number}.done") == "yes" ? book.Number : book.Number - 1);
                if (notice != null) Console.WriteLine($"길에서 이어진 부탁 · {notice} (R)");
                Console.WriteLine("0. 정착지로 돌아가기   N. 주민과 대화" +
                    (visitRequests == null ? "" : "   R. 주민 부탁") + "   S. 표시·소리 설정");
            }
            ShowChoices(view == null);
            int selected;
            while (true)
            {
                Console.Write("선택: ");
                string? input = Screen.ReadChoice();
                if (input == null || input.Trim() == "0") return;
                input = input.Trim();
                if (input.Length == 0 && nextBook != null)
                {
                    selected = choices.Length + 1;
                    break;
                }
                if (ending != null && input.Equals("e", StringComparison.OrdinalIgnoreCase))
                {
                    MainEnding.Show(state, context, speak);
                    ShowChoices();
                    continue;
                }
                if (input.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                {
                    Preview(input[1..].Trim(), choices, book.Number, nextBook, view != null);
                    continue;
                }
                if (view != null && input.Equals("p", StringComparison.OrdinalIgnoreCase))
                {
                    FieldCard.Open(state, context);
                    continue;
                }
                if (visitRoad != null && input.Equals("t", StringComparison.OrdinalIgnoreCase) && roadHint?.Invoke(book.Number) != null)
                {
                    visitRoad(book.Number);
                    Console.WriteLine($"현장으로 · {node.Title}");
                    ShowChoices();
                    continue;
                }
                bool requests = visitRequests != null && input.Equals("r", StringComparison.OrdinalIgnoreCase);
                string? name = input.StartsWith("n ", StringComparison.OrdinalIgnoreCase) ? input[2..].Trim() : null;
                if (requests || name != null || input.Equals("n", StringComparison.OrdinalIgnoreCase))
                {
                    int complete = state.Facts.GetValueOrDefault($"c{state.Chapter}.done") == "yes"
                        ? state.Chapter : state.Chapter - 1;
                    if (requests) visitRequests!(complete, context);
                    else visitResidents(complete, context, name);
                    Console.WriteLine($"현장으로 · {node.Title}");
                    ShowChoices();
                    continue;
                }
                if (book.Notes.Length > 0 && string.Equals(input.Trim(), "j", StringComparison.OrdinalIgnoreCase))
                {
                    Console.WriteLine($"[현장 수첩 · {node.Title}]");
                    Speak(book.Notes, $"season.{book.Number}.notes", context, speak);
                    ShowChoices();
                    continue;
                }
                if (int.TryParse(input, out selected) && selected >= 1 && selected <= choices.Length + (nextBook != null ? 1 : 0)) break;
                Console.WriteLine("화면에 표시된 번호를 입력하세요.");
            }
            if (selected > choices.Length)
            {
                if (!journey.StartNext(nextBook!, checkpoint))
                    Console.WriteLine("다음 장을 저장하지 못했습니다. 현재 현장에서 다시 선택하세요.");
                continue;
            }
            var choice = choices[selected - 1];
            if (choice.Battle != null && !battle(choice.Battle))
            {
                Console.WriteLine("현장을 확보하지 못했다.");
                return;
            }
            var updated = SeasonJourney.Follow(state, choice, consent);
            if ((choice.Battle != null || choice.Set.Count != 0 || choice.To != state.Node) && !journey.Checkpoint(updated, checkpoint))
            {
                if (choice.Battle != null) return;
                Console.WriteLine("선택을 저장하지 못했습니다. 현재 현장에서 다시 선택하세요.");
                continue;
            }
            showNewEnding = ending == null && MainEnding.For(updated) != null;
            Speak(choice.Result, $"{key}.{choice.Id}", SeasonJourney.Context(updated, consent, recipient.Value, verdict), speak);
        }
    }
}
