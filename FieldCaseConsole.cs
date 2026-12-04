namespace TeamRpg;

internal static class FieldCaseConsole
{
    public static void Open(FieldCasebook book, int campaignStage) => Browse(book, campaignStage, null);

    internal static void Browse(FieldCasebook book, int campaignStage, Action? checkpoint)
    {
        while (true)
        {
            Console.WriteLine($"\n[원정대 사건철] 종결 {book.ClosedCount}/{book.Cases.Count}");
            for (int i = 0; i < book.Cases.Count; i++)
            {
                var entry = book.Cases[i];
                string state = book.GetVerdict(entry.Id) != null ? "종결" :
                    campaignStage >= entry.OpeningStage ? "조사 가능" : entry.OpeningStage == 2 ? "여관 장부 확인 후" : "첫 의뢰 완료 후";
                Console.WriteLine($"{i + 1}. {entry.Title} [{state}]");
            }
            if (book.ClosedCount == book.Cases.Count)
                Console.WriteLine("세 사건에 모두 답을 남겼다. 정착지는 이제 구조를 기다리는 사람들의 이름으로 기억될 것이다.");
            Console.WriteLine("0. 수첩으로 돌아가기");
            Console.Write("선택: ");
            string? input = Console.ReadLine();
            if (input == null || input == "0") return;
            if (!int.TryParse(input, out int number) || number < 1 || number > book.Cases.Count)
            {
                Console.WriteLine("목록에 있는 번호를 입력하세요.");
                continue;
            }

            var selected = book.Cases[number - 1];
            if (campaignStage < selected.OpeningStage)
            {
                Console.WriteLine("주 의뢰를 더 진행하면 이 사건의 기록을 열 수 있다.");
                continue;
            }
            if (book.GetVerdict(selected.Id) is Verdict finished)
            {
                Console.WriteLine($"\n[남긴 결정] {finished.Label}\n{finished.Echo}");
                continue;
            }
            ReadCase(book, selected, campaignStage, checkpoint);
        }
    }

    private static void ReadCase(FieldCasebook book, FieldCase entry, int stage, Action? checkpoint)
    {
        Console.WriteLine($"\n[사건] {entry.Title}\n{entry.Opening}");
        var heard = new HashSet<int>();
        while (true)
        {
            for (int i = 0; i < entry.Witnesses.Length; i++)
            {
                string read = heard.Contains(i) ? " [확인]" : "";
                Console.WriteLine($"{i + 1}. {entry.Witnesses[i].Label}{read}");
            }
            if (heard.Count > 0) Console.WriteLine("3. 조사 결과를 결정한다");
            Console.WriteLine("0. 사건 목록");
            Console.Write("선택: ");
            string? input = Console.ReadLine();
            if (input == null || input == "0") return;
            if (!int.TryParse(input, out int number)) continue;
            if (number >= 1 && number <= entry.Witnesses.Length)
            {
                heard.Add(number - 1);
                Console.WriteLine(entry.Witnesses[number - 1].Testimony);
                continue;
            }
            if (number != 3 || heard.Count == 0) continue;

            for (int i = 0; i < entry.Verdicts.Length; i++)
                Console.WriteLine($"{i + 1}. {entry.Verdicts[i].Label}");
            Console.WriteLine("0. 증언을 다시 살핀다");
            Console.Write("결정 (선택하면 기록됩니다): ");
            input = Console.ReadLine();
            if (input == null) return;
            if (!int.TryParse(input, out number) || number < 1 || number > entry.Verdicts.Length) continue;
            if (book.Conclude(entry.Id, stage, number - 1))
            {
                checkpoint?.Invoke();
                Console.WriteLine($"[사건 종결] {entry.Verdicts[number - 1].Outcome}");
                return;
            }
        }
    }
}
