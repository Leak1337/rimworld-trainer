using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed record DashboardWidget(string Id, string Title, Action<DashboardCard> Draw,
    int Rows = 3, bool Wide = false, bool Hidden = false, Action<DashboardTile>? Configure = null,
    DashboardShortcut[]? Shortcuts = null);

internal readonly record struct DashboardShortcut(string ActionId, string Label);

internal readonly record struct DashboardCard(Rect Bounds, float RowHeight, DashboardTile Tile)
{
    public int Capacity => Math.Max(0, (int)Math.Round(Bounds.height / RowHeight));
    public Rect Row(int index) => new(Bounds.x, Bounds.y + index * RowHeight, Bounds.width, RowHeight - 2f);

    public void Lines(IEnumerable<string> lines)
    {
        int index = 0;
        foreach (string line in lines.Take(Capacity))
        {
            Rect row = Row(index++);
            TrainerUi.TextAt(row, line, TrainerUi.TextMuted);
            TrainerUi.RegisterTooltip(row, line);
        }
    }
}

internal sealed partial class DashboardPanel
{
    private const float Gap = TrainerUi.Gap;
    private const float HeaderHeight = 36f;
    private static readonly string[] FrontOrder =
        ["minimap", "roster", "alerts", "weather", "score", "stock", "population", "quick", "basic-cheats", "favorites", "saves", "notifications"];
    private readonly DashboardLayout layout = TrainerMod.Instance?.Dashboard ?? new DashboardLayout();
    private readonly DashboardPerformance performance = new();
    private readonly Dictionary<string, DashboardWidget> widgets = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> metricTitles = new(StringComparer.Ordinal);
    private DashboardSnapshot? snapshot;
    private DashboardTile? dragged;
    private Vector2 scroll;
    private double nextRefresh;
    private bool editing;

    public DashboardPanel(Action<Pawn> editColonist, Action<string> openAction, Action<DashboardCard> drawFavorites, Action openBasicCheats)
    {
        this.editColonist = editColonist;
        this.openAction = openAction;
        this.drawFavorites = drawFavorites;
        Add(new("quick", "Quick actions", DrawQuickActions, Rows: 5, Wide: true));
        Add(new("basic-cheats", "Basic cheats", card =>
        {
            int enabled = DashboardSession.CurrentSession is { } session ? BasicCheatPanel.EnabledCount(session) : 0;
            DrawAction(card.Row(0), $"Open Basic cheats  ·  {enabled} active", true, openBasicCheats);
        }, Rows: 2, Wide: true));
        Add(new("roster", "Colonist roster", DrawRoster, Rows: 8));
        AddMetric("population", "Colonists");
        AddMetric("animals", "Animals");
        AddMetric("health", "Health", 2, new DashboardShortcut(ActionIds.Heal, "Heal injuries"));
        metricTitles.Add("needs", "Needs");
        Add(new("needs", "Needs", DrawNeeds, Rows: 4, Shortcuts: [new(ActionIds.RefillNeeds, "Refill needs")]));
        metricTitles.Add("resources", "Resources");
        Add(new("resources", "Resources", card =>
        {
            if (snapshot is not { } current)
            {
                card.Lines(["Open a colony map."]);
                return;
            }

            double depletion = stock.Sum(row => Math.Max(0d, -(row.DailyChange ?? 0d)));
            card.Lines([..current.Metrics["resources"], previousStock is null
                ? "Collecting stock trend…" : $"{depletion:N0} units/day net depletion across stocks"]);
        }));
        AddMetric("food", "Food", shortcuts: [new(ActionIds.SpawnItems, "Spawn items")]);
        AddMetric("power", "Power", shortcuts: [new(ActionIds.RechargeBatteries, "Recharge batteries")]);
        AddMetric("security", "Security",
            shortcuts: [new(ActionIds.KillEnemies, "Kill enemies"), new(ActionIds.CaptureEnemies, "Capture")]);
        metricTitles.Add("research", "Research");
        Add(new("research", "Research", DrawResearch, Rows: 3, Shortcuts: [new(ActionIds.FinishResearch, "Finish project")]));
        AddMetric("buildings", "Buildings", shortcuts: [new(ActionIds.RepairBuildings, "Repair"), new(ActionIds.FinishConstruction, "Finish plans")]);
        AddMetric("production", "Production", 5);
        AddMetric("weather", "Weather", shortcuts: [new(ActionIds.SetWeather, "Set weather"), new(ActionIds.SetTemperature, "Temperature")]);
        AddMetric("storyteller", "Storyteller");
        AddMetric("wealth", "Wealth");
        Add(new("performance", "Performance", card => card.Lines(performance.Rows)));
        AddWidgets();
        foreach (DashboardCustomWidget custom in layout.CustomWidgets) AddCustom(custom);
        layout.Include(widgets.Values);
        layout.UseDefaultOrder(widgets.Keys.ToArray(), FrontOrder);
    }

    partial void AddWidgets();
    partial void ReadWidgets(double now);

    private void Add(DashboardWidget widget) => widgets.Add(widget.Id, widget);

    private void AddMetric(string id, string title, int rows = 3, params DashboardShortcut[] shortcuts)
    {
        metricTitles.Add(id, title);
        Add(new(id, title, card =>
            card.Lines(snapshot?.Metrics.GetValueOrDefault(id) ?? ["Open a colony map."]), Rows: rows, Shortcuts: shortcuts));
    }

    public void Dispose()
    {
        performance.Dispose();
        miniMap.Dispose();
    }

    public void Draw(Rect panel)
    {
        Refresh();
        DrawOverviewHeader(new Rect(panel.x, panel.y, panel.width, 57f));
        DrawTabs(new Rect(panel.x, panel.y + 64f, panel.width, 34f));
        Rect viewport = new(panel.x, panel.y + 108f, panel.width, Math.Max(0f, panel.height - 108f));
        if (viewport.height <= 0f) return;

        float rowHeight = layout.Compact ? 23f : 29f;
        float width = Math.Max(0f, viewport.width - TrainerUi.ScrollbarSpace);
        float metricsHeight = page == DashboardPage.Overview && !editing ? MetricsHeight(width) : 0f;
        List<(DashboardTile Tile, Rect Bounds)> cards = Arrange(width, rowHeight, metricsHeight, out float height);
        if (pendingWidget is { } widget)
        {
            int index = cards.FindIndex(entry => entry.Tile.Id == widget);
            if (index >= 0) scroll.y = cards[index].Bounds.y;
            pendingWidget = null;
        }
        scroll.y = Mathf.Clamp(scroll.y, 0f, Math.Max(0f, height - viewport.height));
        Widgets.BeginScrollView(viewport, ref scroll, new Rect(0f, 0f, width, height));
        Rect visible = new(0f, scroll.y, width, viewport.height);
        if (metricsHeight > 0f && visible.y < metricsHeight) DrawOverviewMetrics(width);
        if (cards.Count == 0)
            TrainerUi.TextAt(new Rect(0f, metricsHeight, width, 34f), "Use Edit layout to show widgets on this tab.", TrainerUi.TextMuted);
        foreach (var (tile, bounds) in cards)
        {
            if (bounds.Overlaps(visible)) DrawTile(tile, bounds, rowHeight, editing && visible.Contains(Event.current.mousePosition));
        }

        if (editing) HandleDrag(cards, visible);
        TrainerUi.EndScrollView(viewport, scroll, height);
    }

    private void Refresh()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        Map? map = TrainerUi.CurrentMap;
        if (now < nextRefresh && snapshot?.Map == map) return;
        nextRefresh = now + 1d;
        snapshot = map is { Disposed: false } ? DashboardSnapshot.Read(map) : null;
        performance.Read(now);
        ReadWidgets(now);
    }

    public void OnEnter()
    {
        nextRefresh = 0d;
        performance.ResetSample();
    }

    private List<(DashboardTile Tile, Rect Bounds)> Arrange(float width, float rowHeight, float startY, out float height)
    {
        var cards = new List<(DashboardTile, Rect)>();
        float y = startY;
        float rowBottom = startY;
        float half = (width - Gap) / 2f;
        bool right = false;
        foreach (DashboardTile tile in layout.Tiles)
        {
            if (!widgets.ContainsKey(tile.Id) || !VisibleOnPage(tile.Id) || tile.Hidden && !editing) continue;
            bool wide = tile.Wide || width < 480f;
            if (wide && right)
            {
                y = rowBottom;
                right = false;
            }

            float cardHeight = HeaderHeight + (tile.Hidden ? 0f : tile.Rows * rowHeight + 11f);
            Rect rect = new(right ? half + Gap : 0f, y, wide ? width : half, cardHeight);
            cards.Add((tile, rect));
            rowBottom = Math.Max(rowBottom, rect.yMax + Gap);
            if (wide || right) y = rowBottom;
            right = !wide && !right;
        }

        height = Math.Max(rowBottom, startY + 36f);
        return cards;
    }

    private void DrawTile(DashboardTile tile, Rect bounds, float rowHeight, bool pointerInView)
    {
        DashboardWidget widget = widgets[tile.Id];
        bool target = dragged is not null && dragged != tile && pointerInView && Mouse.IsOver(bounds);
        TrainerUi.DrawCard(bounds, hovered: target, selected: dragged == tile);
        Rect header = new(bounds.x + TrainerUi.Padding, bounds.y + 4f, bounds.width - TrainerUi.Padding * 2f, 28f);
        float innerWidth = header.width;
        if (editing) header.width -= 42f;
        else if (widget.Shortcuts is { Length: > 0 } shortcuts)
            header.width -= DrawHeaderShortcuts(header, shortcuts);
        string title = editing ? $"≡  {widget.Title}" : widget.Title;
        TrainerUi.TextAt(header, tile.Hidden ? $"{title}  ·  Hidden" : title,
            tile.Hidden ? TrainerUi.TextMuted : TrainerUi.Ink);
        if (editing)
        {
            TrainerUi.RegisterTooltip(header, "Drag this title onto another widget to move it.");
            if (TrainerUi.Button(new Rect(bounds.xMax - 48f, header.y, 36f, 25f), "•••")) Configure(tile, widget);
        }

        if (!tile.Hidden)
        {
            TrainerUi.Rule(header.x, bounds.y + HeaderHeight - 3f, innerWidth);
            widget.Draw(new DashboardCard(new Rect(header.x, bounds.y + HeaderHeight + 4f, innerWidth,
                tile.Rows * rowHeight), rowHeight, tile));
        }
    }

    private float DrawHeaderShortcuts(Rect header, DashboardShortcut[] shortcuts)
    {
        const float gap = 4f;
        float width = Math.Clamp((header.width * 0.66f - gap * shortcuts.Length) / shortcuts.Length, 0f, 148f);
        if (width <= 0f) return 0f;
        for (int i = 0; i < shortcuts.Length; i++)
        {
            float x = header.xMax - width - (shortcuts.Length - i - 1) * (width + gap);
            DrawShortcut(new Rect(x, header.y + 1f, width, header.height - 2f), shortcuts[i]);
        }
        return (width + gap) * shortcuts.Length;
    }

    private void DrawShortcut(Rect rect, DashboardShortcut shortcut)
    {
        TrainerUi.RegisterTooltip(rect, $"Open {shortcut.Label} in the trainer.");
        if (TrainerUi.Button(rect, $"{shortcut.Label}  ›"))
            openAction(shortcut.ActionId);
    }

    private void HandleDrag(List<(DashboardTile Tile, Rect Bounds)> cards, Rect visible)
    {
        Event input = Event.current;
        if (input.type == EventType.MouseDown && input.button == 0 && Mouse.IsOver(visible))
        {
            foreach (var (tile, bounds) in cards)
            {
                if (!Mouse.IsOver(new Rect(bounds.x, bounds.y, bounds.width - 52f, HeaderHeight))) continue;
                dragged = tile;
                input.Use();
                return;
            }
        }

        if (dragged is not { } moved || input.type != EventType.MouseUp || input.button != 0) return;
        dragged = null;
        if (!Mouse.IsOver(visible)) return;
        foreach (var (tile, bounds) in cards)
        {
            if (!Mouse.IsOver(bounds)) continue;
            layout.Move(moved, tile);
            SaveLayout();
            input.Use();
            return;
        }
    }

    private void Configure(DashboardTile tile, DashboardWidget widget)
    {
        var choices = new List<TrainerMenuOption>
        {
            new(tile.Hidden ? "Show widget" : "Hide widget", () => Change(() => tile.Hidden = !tile.Hidden)),
            new(tile.Wide ? "Use half width" : "Use full width", () => Change(() => tile.Wide = !tile.Wide)),
            new("Increase height", tile.Rows < 20 ? () => Change(() => tile.Rows++) : null),
            new("Decrease height", tile.Rows > 2 ? () => Change(() => tile.Rows--) : null),
            new("Restore default size", () => Change(() => (tile.Rows, tile.Wide) = (widget.Rows, widget.Wide)))
        };
        if (widget.Configure is { } configure)
            choices.Add(new TrainerMenuOption("Configure widget", () => configure(tile)));
        TrainerUi.OpenMenu(choices);
    }

    private void ShowOptions() => TrainerUi.OpenMenu(
    [
        new(layout.Compact ? "Normal spacing" : "Compact mode", () => Change(() => layout.Compact = !layout.Compact)),
        new(layout.Pinned ? "Unpin on next open" : "Keep above game UI on next open",
            () => Change(() => layout.Pinned = !layout.Pinned)),
        new("Add custom widget…", CreateCustom),
        new("Restore widget layout", () =>
        {
            var tiles = layout.Tiles.ToDictionary(tile => tile.Id, StringComparer.Ordinal);
            layout.Tiles = widgets.Values.Select(widget =>
            {
                DashboardTile tile = tiles.GetValueOrDefault(widget.Id) ?? new DashboardTile { Id = widget.Id };
                (tile.Rows, tile.Wide, tile.Hidden) = (widget.Rows, widget.Wide, widget.Hidden);
                return tile;
            }).ToList();
            layout.DefaultOrderVersion = 0;
            layout.UseDefaultOrder(widgets.Keys.ToArray(), FrontOrder);
            scroll = Vector2.zero;
            SaveLayout();
        })
    ]);

    private static void Change(Action change)
    {
        change();
        SaveLayout();
    }

    private static void SaveLayout() => TrainerMod.Instance?.WriteSettings();

    private void CreateCustom() => Find.WindowStack.Add(new DashboardTextDialog("Name the custom widget", "", title =>
    {
        var custom = new DashboardCustomWidget { Id = $"custom-{Guid.NewGuid():N}", Title = title };
        layout.CustomWidgets.Add(custom);
        AddCustom(custom);
        layout.Include(widgets.Values);
        SaveLayout();
        ConfigureCustom(custom);
    }));

    private void AddCustom(DashboardCustomWidget custom) =>
        Add(new(custom.Id, custom.Title, card =>
        {
            if (custom.Metrics.Count == 0)
                card.Lines(["Select metrics from Configure widget."]);
            else
                card.Lines(custom.Metrics.Where(metricTitles.ContainsKey).Select(id =>
                    $"{metricTitles[id]}  ·  {snapshot?.Metrics.GetValueOrDefault(id)?.FirstOrDefault() ?? "—"}"));
        }, Rows: 5, Wide: true, Configure: _ => ConfigureCustom(custom)));

    private void ConfigureCustom(DashboardCustomWidget custom)
    {
        var options = metricTitles.Select(pair => new TrainerMenuOption(
            custom.Metrics.Contains(pair.Key) ? $"Remove {pair.Value}" : $"Add {pair.Value}", () =>
            {
                if (!custom.Metrics.Remove(pair.Key)) custom.Metrics.Add(pair.Key);
                SaveLayout();
            })).ToList();
        options.Add(new TrainerMenuOption("Delete custom widget…", () => TrainerUi.ConfirmChange($"Delete {custom.Title}?", () =>
        {
            layout.CustomWidgets.Remove(custom);
            layout.Tiles.RemoveAll(tile => tile.Id == custom.Id);
            widgets.Remove(custom.Id);
            SaveLayout();
        }, destructive: true), destructive: true));
        TrainerUi.OpenMenu(options);
    }
}

internal sealed class DashboardTextDialog : Window
{
    private readonly string label;
    private readonly Action<string> save;
    private string input;

    public DashboardTextDialog(string label, string value, Action<string> save)
        : base(TrainerUi.WindowDrawing)
    {
        this.label = label;
        this.save = save;
        input = value;
        doCloseX = true;
        closeOnAccept = false;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => TrainerUi.FormSize;

    public override void DoWindowContents(Rect bounds)
    {
        input = TrainerUi.DrawFormField(bounds, label, input, 36, out Rect submit);
        if (!TrainerUi.Button(submit, "Save", !string.IsNullOrWhiteSpace(input), primary: true)) return;
        Close();
        save(input.Trim());
    }
}
