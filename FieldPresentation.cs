using System.Text.Json;

namespace TeamRpg;

internal sealed record FieldAsset(string Kind, string Label, string? File, string? Description = null);
internal sealed record FieldSet(string? Background, string[]? Portraits, string? Ambience);
internal sealed class FieldVariant : SeasonCondition
{
    public required string Node { get; init; }
    public required FieldSet Set { get; init; }
}
internal sealed record FieldLayout(int Chapter, FieldSet Default, Dictionary<string,FieldSet> Nodes, SeasonLine[] Signals)
{
    public FieldVariant[] Variants { get; init; } = [];
}
internal sealed record FieldView(FieldAsset Background, FieldAsset[] Portraits, FieldAsset? Ambience, string? Signal);
internal sealed record OpeningSite(string Chapter, string Title, string Goal, FieldSet Set);

internal static class FieldPresentation
{
    private sealed record Catalog(Dictionary<int,FieldLayout> Layouts, Dictionary<string,FieldAsset> Assets,
        Dictionary<string,OpeningSite> OpeningSites);
    private static readonly Lazy<Catalog> catalog = new(Load);
    private static readonly JsonSerializerOptions json = new(JsonSerializerDefaults.Web);

    internal static FieldView? Resolve(int chapter, string node, IReadOnlyDictionary<string,string> facts)
    {
        var data = catalog.Value;
        if (!data.Layouts.TryGetValue(chapter, out var layout)) return null;
        var scene = layout.Nodes.GetValueOrDefault(node);
        var variant = layout.Variants.FirstOrDefault(v => v.Node == node && v.Matches(facts))?.Set;
        var portraits = variant?.Portraits ?? scene?.Portraits ?? layout.Default.Portraits ?? [];
        var ambience = variant?.Ambience ?? scene?.Ambience ?? layout.Default.Ambience;
        return new FieldView(data.Assets[variant?.Background ?? scene?.Background ?? layout.Default.Background!],
            portraits.Select(id => data.Assets[id]).ToArray(), ambience == null ? null : data.Assets[ambience],
            layout.Signals.FirstOrDefault(s => s.Matches(facts))?.Text);
    }

    internal static string? MediaPath(FieldAsset asset)
    {
        if (asset.File == null) return null;
        string path = GameContentPath.For(Path.Combine("media",asset.File));
        return File.Exists(path) ? path : null;
    }

    internal static OpeningSite Opening(string key) => catalog.Value.OpeningSites.TryGetValue(key, out var site) ? site
        : throw new InvalidDataException($"장면 표시 원고에서 장소를 찾을 수 없습니다 · {key}");

    internal static FieldView OpeningView(OpeningSite site)
    {
        var assets = catalog.Value.Assets;
        return new FieldView(assets[site.Set.Background!], (site.Set.Portraits ?? []).Select(id => assets[id]).ToArray(),
            site.Set.Ambience == null ? null : assets[site.Set.Ambience], null);
    }

    private static T Read<T>(string path) where T : class
    {
        using var file = GameContentPath.Open(path);
        return JsonSerializer.Deserialize<T>(file, json) ?? throw new InvalidDataException(path);
    }

    private static Catalog Load()
    {
        string root = GameContentPath.For("presentation");
        var layouts = new Dictionary<int,FieldLayout>();
        var assets = Read<Dictionary<string,FieldAsset>>(Path.Combine(root, "assets.json"));
        foreach (var (id, asset) in assets)
        {
            if (string.IsNullOrWhiteSpace(id) || asset == null || string.IsNullOrWhiteSpace(asset.Label) ||
                asset.Kind is not ("background" or "portrait" or "ambience"))
                throw new InvalidDataException($"표시 에셋의 종류 또는 이름을 확인하세요 · {id}");
            if (asset.File == null) continue;
            var allowed = asset.Kind == "ambience" ? new[] {".wav",".mp3",".ogg"} : new[] {".png",".jpg",".jpeg",".webp"};
            if (asset.File.Split('/').Any(part => part.Length == 0 || part is ".." or "." ||
                    part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || part.Contains('\\') || part.Contains(':')) ||
                !allowed.Contains(Path.GetExtension(asset.File),StringComparer.OrdinalIgnoreCase))
                throw new InvalidDataException($"media 안의 상대 경로와 파일 형식을 확인하세요 · {id}");
        }
        var books = SeasonCatalog.Load();
        foreach (var path in GameContentPath.Files(root, "ch*.json").Order())
        {
            var layout = Read<FieldLayout>(path);
            if (!books.TryGetValue(layout.Chapter, out var book) || !layouts.TryAdd(layout.Chapter, layout) ||
                layout.Default?.Background == null || layout.Nodes == null || layout.Signals == null ||
                layout.Nodes.Keys.Any(id => !book.Nodes.ContainsKey(id)))
                throw new InvalidDataException($"장면 표시 원고의 장과 장소를 확인하세요 · {Path.GetFileName(path)}");
            if (layout.Variants == null || layout.Variants.Any(v => v == null || string.IsNullOrWhiteSpace(v.Node) ||
                !book.Nodes.ContainsKey(v.Node) || !ValidCondition(v)))
                throw new InvalidDataException($"현장 표시 분기의 장소와 조건을 확인하세요 · {Path.GetFileName(path)}");
            foreach (var set in layout.Nodes.Values.Append(layout.Default).Concat(layout.Variants.Select(v => v.Set)))
            {
                if (set == null || !IsKind(set.Background, "background") || !IsKind(set.Ambience, "ambience") ||
                    set.Portraits?.Any(id => id == null || !IsKind(id, "portrait")) == true)
                    throw new InvalidDataException($"장면의 배경·초상·환경음 ID를 확인하세요 · {Path.GetFileName(path)}");
            }
            if (layout.Signals.Any(line => line == null || string.IsNullOrWhiteSpace(line.Text) || !ValidCondition(line)))
                throw new InvalidDataException($"장면 표시 조건을 확인하세요 · {Path.GetFileName(path)}");
        }
        string openingFile = Path.Combine(root, "opening.json");
        var openings = GameContentPath.Exists(openingFile) ? Read<Dictionary<string,OpeningSite>>(openingFile) : [];
        foreach (var (id, site) in openings)
        {
            if (site?.Set?.Background == null || string.IsNullOrWhiteSpace(site.Chapter) ||
                string.IsNullOrWhiteSpace(site.Title) || string.IsNullOrWhiteSpace(site.Goal) ||
                !IsKind(site.Set.Background, "background") || !IsKind(site.Set.Ambience, "ambience") ||
                site.Set.Portraits?.Any(p => string.IsNullOrWhiteSpace(p) || !IsKind(p, "portrait")) == true)
                throw new InvalidDataException($"초반 장면 표시 원고를 확인하세요 · {id}");
        }
        return new Catalog(layouts, assets, openings);

        bool IsKind(string? id, string kind) => id == null || assets.TryGetValue(id, out var a) && a.Kind == kind;
        bool ValidCondition(SeasonCondition condition) => condition.When != null && condition.Unless != null &&
            condition.When.All(p => SeasonCatalog.IsConditionDefined(p.Key,p.Value,false)) &&
            condition.Unless.All(p => SeasonCatalog.IsConditionDefined(p.Key,p.Value,true));
    }
}
