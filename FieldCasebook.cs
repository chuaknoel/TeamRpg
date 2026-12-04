namespace TeamRpg;

internal sealed record Witness(string Label, string Testimony);
internal sealed record Verdict(string Label, string Outcome, string Echo);
internal sealed record FieldCase(string Id, string Title, int OpeningStage, string Opening,
    Witness[] Witnesses, Verdict[] Verdicts);

internal sealed class FieldCasebook
{
    private readonly Dictionary<string, Verdict> decisions = new();

    public IReadOnlyList<FieldCase> Cases { get; } = new[]
    {
        new FieldCase("bell", "돌아오지 않는 종", 0,
            "종지기 라운은 소리를 세는 대신 밧줄에 매듭을 짓는다. 오늘은 밤을 알리는 종을 두 번만 쳤는데, 장갑에 매듭이 셋 남았다. 마지막 매듭에서는 물이 뚝뚝 떨어진다.",
            new[] {
                new Witness("종탑 아래에서 물소리를 듣는다", "종 아래 통에 귀를 대자, 잠긴 우물 쪽에서 쇠가 돌에 부딪히는 소리가 두 번 난다. 세 번째 소리는 없다. 누군가 대답을 기다리는 간격이다."),
                new Witness("라운에게 매듭을 배운다", "라운은 눈을 감고 첫 매듭을 묶어 준다. 세 번째 매듭만 왼손잡이의 것이다. 작년 겨울, 우물로 내려간 동생이 그렇게 묶었다고 한다.")
            },
            new[] {
                new Verdict("한 번만 답종을 친다", "라운이 종을 한 번 울린다. 통 속에서 돌 하나가 굴러 나온다. 돌에는 '아직'이라는 글자가 새겨져 있다. 라운은 내일도 같은 시각에 여기 서겠다고 한다.", "종지기는 저녁마다 종을 한 번 남겨 둔다. 아래에서 대답할 몫이다."),
                new Verdict("밧줄을 풀어 우물 안으로 내린다", "다음 날 밧줄 끝에 작은 장갑 한 짝이 매달려 있다. 라운은 장갑을 팔지 않고 우물가에 손잡이를 단다. 이제 누구나 줄을 끌어 올릴 수 있다.", "우물가를 지나는 사람들은 종을 치는 대신 밧줄을 한 번씩 잡아 본다.")
            }),
        new FieldCase("ledger", "외상 장부의 빈칸", 2,
            "숙박 장부 뒤쪽에 서로 같은 값이 일곱 번 적혀 있다. 이름을 적는 칸만 비었다. 주방 일꾼 소라는 오늘 안에 이 외상을 지워 달라고 한다. 장부를 넘기면 집에 돌아온 사람마저 도망병이 될 수 있다.",
            new[] {
                new Witness("식자재 자루의 도장을 살핀다", "일곱 장의 납품표에는 모두 같은 치아 자국이 있다. 막사에 도장이 없어, 이 빠진 동전을 눌러 전표를 맞췄다. 위조라기에는 일곱 끼의 양이 한 사람 몫으로 너무 적다."),
                new Witness("닫힌 창고의 식탁을 살핀다", "식탁 밑에는 긁힌 금 여섯 개와 분필로 쓴 이름 하나가 있다. 일곱 사람이 나눠 먹은 한 끼였다. 가장 어린 사람만 자기 이름을 쓸 줄 알았다.")
            },
            new[] {
                new Verdict("정착지 이름으로 외상을 갚는다", "소라는 장부 맨 아래에 '제1정착지'라고 적는다. 사람들은 동전 대신 물을 긷고 장작을 팬 시간을 보탠다. 일곱 이름은 계속 비어 있다.", "여관 문에는 돈 대신 일손으로 갚을 수 있는 하루치 식사표가 걸렸다."),
                new Verdict("이름을 접어 봉하고 식사 기록을 보존한다", "여관 주인은 이름칸을 안으로 접고 밀랍을 바른다. 유가족이 원할 때만 열기로 한다. 날짜만 남은 일곱 끼는 수색대의 마지막 동선을 그리는 점이 된다.", "장부 옆에는 열어 본 사람이 없는 봉투와, 일곱 날짜를 잇는 지도가 놓였다.")
            }),
        new FieldCase("tray", "문밖의 식판", 4,
            "첫 조사가 끝난 밤, 주방에 열세 번째 식판이 돌아왔다. 바닥에 새로 긁힌 글자는 '목요일'이다. 오늘은 월요일이다. 소라는 식판을 내려놓고 아직 살아 있는 사람이 날짜를 세고 있다고 말한다.",
            new[] {
                new Witness("주방 달력에서 사라진 날짜를 찾는다", "선발대 출발 뒤부터 목요일마다 물품 반납란이 비어 있다. 사흘치 식량을 하루로 세는 누군가에게, 오늘은 아직 마지막 목요일이다."),
                new Witness("식판의 아직 따뜻한 부분을 찾는다", "테두리에 엄지손가락 넓이만큼만 온기가 남았다. 음식을 데운 적이 없다. 누군가 놓지 않으려고 식판을 오래 쥐고 있었다.")
            },
            new[] {
                new Verdict("다음 목요일 자리에 등불을 켜 둔다", "소라는 빈자리를 예약석이라 부른다. 사흘 뒤 등불 앞에 젖은 발자국이 멈춘다. 누구도 얼굴을 묻지 않고 의자를 하나 더 밀어 놓는다.", "예약석의 등불은 저녁마다 켜진다. 귀환자는 자기 이름을 말할 시간을 얻었다."),
                new Verdict("식판에 오늘 날짜와 돌아오는 길을 새긴다", "식판은 새벽에 사라진다. 다음 날 바닥에 지도가 되돌아왔다. 막다른 길이라 믿었던 수로 끝에, 어제까지 없던 짧은 선이 생겼다.", "주방 벽 지도의 수로는 매주 한 칸씩 길어진다. 보낸 사람은 여전히 이름 대신 날짜를 쓴다.")
            })
    };

    public int ClosedCount => decisions.Count;
    public Verdict? GetVerdict(string id) => decisions.GetValueOrDefault(id);

    public Dictionary<string, int> Export() => Cases
        .Where(entry => decisions.ContainsKey(entry.Id))
        .ToDictionary(entry => entry.Id, entry => Array.IndexOf(entry.Verdicts, decisions[entry.Id]));

    public void Restore(IReadOnlyDictionary<string, int> saved, CampaignStage stage)
    {
        var restored = new Dictionary<string, Verdict>();
        foreach (var (id, choice) in saved)
        {
            var entry = Cases.FirstOrDefault(c => c.Id == id);
            if (entry == null || (int)stage < entry.OpeningStage || choice < 0 || choice >= entry.Verdicts.Length)
                throw new InvalidDataException("사건 수첩의 판결을 확인할 수 없습니다.");
            restored.Add(id, entry.Verdicts[choice]);
        }
        decisions.Clear();
        foreach (var decision in restored)
            decisions.Add(decision.Key, decision.Value);
    }

    public bool Conclude(string id, int currentStage, int choice)
    {
        var entry = Cases.FirstOrDefault(c => c.Id == id);
        if (entry == null || currentStage < entry.OpeningStage || choice < 0 || choice >= entry.Verdicts.Length)
            return false;
        return decisions.TryAdd(id, entry.Verdicts[choice]);
    }
}
