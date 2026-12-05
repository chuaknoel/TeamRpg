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
                string state = book.GetVerdict(entry.Id) != null ? Dialogue.Text("casebook.01") :
                    campaignStage >= entry.OpeningStage ? Dialogue.Text("casebook.02") : entry.OpeningStage == 2 ? Dialogue.Text("casebook.03") : Dialogue.Text("casebook.04");
                Console.WriteLine($"{i + 1}. {entry.Title} [{state}]");
            }
            if (book.ClosedCount == book.Cases.Count)
                Console.WriteLine(Dialogue.Text("casebook.05"));
            Console.WriteLine(Dialogue.Text("casebook.06"));
            Console.Write("선택: ");
            string? input = Screen.ReadChoice();
            if (input == null || input == "0") return;
            if (!int.TryParse(input, out int number) || number < 1 || number > book.Cases.Count)
            {
                Console.WriteLine("목록에 있는 번호를 입력하세요.");
                continue;
            }

            var selected = book.Cases[number - 1];
            if (campaignStage < selected.OpeningStage)
            {
                Console.WriteLine(Dialogue.Text("casebook.07"));
                continue;
            }
            if (book.GetVerdict(selected.Id) is Verdict finished)
            {
                Dialogue.Show($"case.{selected.Id}.{Array.IndexOf(selected.Verdicts, finished)}.echo", $"\n[남긴 결정] {finished.Label}\n{finished.Echo}");
                continue;
            }
            ReadCase(book, selected, campaignStage, checkpoint);
        }
    }

    private static void ReadCase(FieldCasebook book, FieldCase entry, int stage, Action? checkpoint)
    {
        Dialogue.Show($"case.{entry.Id}.opening", $"\n[사건] {entry.Title}\n{entry.Opening}");
        var heard = new HashSet<int>();
        while (true)
        {
            for (int i = 0; i < entry.Witnesses.Length; i++)
            {
                string read = heard.Contains(i) ? Dialogue.Text("casebook.08") : "";
                Console.WriteLine($"{i + 1}. {entry.Witnesses[i].Label}{read}");
            }
            if (heard.Count > 0) Console.WriteLine(Dialogue.Text("casebook.09"));
            Console.WriteLine(Dialogue.Text("casebook.10"));
            Console.Write("선택: ");
            string? input = Screen.ReadChoice();
            if (input == null || input == "0") return;
            if (!int.TryParse(input, out int number)) continue;
            if (number >= 1 && number <= entry.Witnesses.Length)
            {
                heard.Add(number - 1);
                Dialogue.Show($"case.{entry.Id}.witness.{number}", entry.Witnesses[number - 1].Testimony);
                continue;
            }
            if (number != 3 || heard.Count == 0) continue;

            for (int i = 0; i < entry.Verdicts.Length; i++)
                Console.WriteLine($"{i + 1}. {entry.Verdicts[i].Label}");
            Console.WriteLine(Dialogue.Text("casebook.11"));
            Console.Write(Dialogue.Text("casebook.12"));
            input = Screen.ReadChoice();
            if (input == null) return;
            if (!int.TryParse(input, out number) || number < 1 || number > entry.Verdicts.Length) continue;
            if (book.Conclude(entry.Id, stage, number - 1))
            {
                checkpoint?.Invoke();
                Dialogue.Show($"case.{entry.Id}.{number - 1}.outcome", $"[사건 종결] {entry.Verdicts[number - 1].Outcome}");
                return;
            }
        }
    }
}
