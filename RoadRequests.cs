using System.Text.Json;

namespace TeamRpg;

internal static class RoadRequests
{
    private sealed record Variant(string Title, string Offer, string Close);
    private sealed record Sheet(string Scene, Dictionary<string,Variant> Options, RequestRoute[] Routes);

    private static string Id(string scene, string choice) => $"road-{scene}-{choice}";
    internal static VillageRequest? For(RoadVisit visit) => visit.Choice == null ? null :
        RequestCatalog.All.GetValueOrDefault(Id(visit.Event, visit.Choice));

    internal static VillageRequest[] Load(JsonSerializerOptions options)
    {
        using var stream = GameContentPath.Open(Dialogue.Asset("road-requests.ko.json"));
        var sheets = JsonSerializer.Deserialize<Sheet[]>(stream, options);
        if (sheets is not { Length: > 0 }) throw new InvalidDataException("길에서 이어지는 주민 부탁이 없습니다.");
        var result = new List<VillageRequest>();
        foreach (var s in sheets)
        {
            if (s == null || string.IsNullOrWhiteSpace(s.Scene) || !RoadCatalog.All.TryGetValue(s.Scene, out var scene) ||
                s.Options == null || !s.Options.Keys.ToHashSet().SetEquals(scene.Options.Select(o => o.Id)) ||
                s.Routes is not { Length: >= 2 } || s.Routes.Any(r => r?.Echoes == null || string.IsNullOrWhiteSpace(r.Delivered) ||
                    string.IsNullOrWhiteSpace(r.Echoes.GetValueOrDefault(scene.Resident))))
                throw new InvalidDataException($"길 상황, 행동별 부탁과 전달 방법을 확인하세요 · {s?.Scene}");
            foreach (var (choice, v) in s.Options)
            {
                if (v == null || string.IsNullOrWhiteSpace(v.Title) || string.IsNullOrWhiteSpace(v.Offer) || string.IsNullOrWhiteSpace(v.Close))
                    throw new InvalidDataException($"선택에서 이어지는 부탁과 결말이 필요합니다 · {s.Scene}/{choice}");
                var routes = s.Routes.Select(r => r with
                {
                    Delivered = r.Delivered + " " + v.Close,
                    Echoes = new Dictionary<string,string>(r.Echoes) { [scene.Resident] = r.Echoes[scene.Resident] + " " + v.Close }
                }).ToArray();
                result.Add(new VillageRequest(Id(scene.Id, choice), v.Title, scene.Resident, v.Offer, routes)
                    { AfterChapter = scene.FromChapter - 1, AfterRoad = new(scene.Id, choice) });
            }
        }
        return result.ToArray();
    }

    private static bool Mature(int helped, int current, int completed) =>
        helped < current || helped == current && completed == current && current == SeasonCatalog.Load().Keys.Max();

    internal static bool Unlocked(VillageRequest request, IReadOnlyDictionary<int,RoadVisit>? visits, int current, int completed)
    {
        if (request.AfterRoad is not {} need) return true;
        return visits?.Any(v => v.Value.Event == need.Event && v.Value.Choice == need.Choice &&
            Mature(v.Value.HelpedIn ?? v.Key, current, completed)) == true;
    }

    internal static string? Notice(RoadJournal road, RequestJournal requests, int current, int completed)
    {
        foreach (var (offered, visit) in road.Entries.Reverse())
        {
            int helped = visit.HelpedIn ?? offered;
            if ((helped + 1 == current || helped == current && completed == current) &&
                Mature(helped, current, completed) && For(visit) is {} q && requests.Stage(q.Id) == null)
                return $"{TownVoices.NameOf(q.Issuer)} · {q.Title}";
        }
        return null;
    }
}
