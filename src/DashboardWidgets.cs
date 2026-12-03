using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed partial class DashboardPanel
{
    private readonly Action<Pawn> editColonist;
    private readonly Action openSpawn;
    private readonly Action<DashboardCard> drawFavorites;
    private int rosterPage;
    private int stockPage;
    private StockRow[] stock = [];
    private StockSample? previousStock;

    private sealed record StockRow(ThingDef Def, int Count, double? DailyChange, int Minimum);

    partial void AddWidgets()
    {
        Add(new("stock", "Resource monitor", DrawStock, Rows: 8, Wide: true, Configure: ConfigureStock));
        AddExtraWidgets();
    }

    partial void AddExtraWidgets();
    partial void ReadExtraWidgets(double now);

    partial void ReadWidgets(double now)
    {
        if (snapshot is not { } current)
        {
            stock = [];
            previousStock = null;
        }
        else
        {
            int tick = Find.TickManager.TicksGame;
            previousStock = current.Map.GetComponent<DashboardHistory>().TrendBaseline(tick);
            float days = previousStock is null ? 0f : (tick - previousStock.Tick) / (float)GenDate.TicksPerDay;
            int reserveDays = layout.Tiles.Find(tile => tile.Id == "stock")?.ReserveDays ?? 0;
            stock = current.Resources.Keys.Concat(layout.MinimumStock.Keys
                    .Concat(previousStock?.Counts.Keys ?? Enumerable.Empty<string>())
                    .Select(DefDatabase<ThingDef>.GetNamedSilentFail).OfType<ThingDef>())
                .Distinct().Select(def =>
                {
                    int count = current.Resources.GetValueOrDefault(def);
                    double? change = previousStock is null ? null :
                        (count - previousStock.Counts.GetValueOrDefault(def.defName)) / (double)days;
                    int minimum = layout.MinimumStock.TryGetValue(def.defName, out int manual) ? manual :
                        (int)Math.Ceiling(Math.Clamp(-(change ?? 0d) * reserveDays, 0d, int.MaxValue));
                    return new StockRow(def, count, change, minimum);
                })
                .OrderByDescending(row => row.Count < row.Minimum).ThenByDescending(row => row.Count)
                .ThenBy(row => row.Def.label).ToArray();
        }

        ReadExtraWidgets(now);
    }

    private void DrawQuickActions(DashboardCard card)
    {
        Map? map = snapshot?.Map;
        Pawn? pawn = map is null ? null : TrainerUi.SelectedColonist(map);
        var manager = Find.ResearchManager;
        var project = manager.GetProject();
        Action[] left =
        [
            openSpawn,
            () => ColonistActions.HealInjuries(pawn!, map!),
            () => WithTargets(ColonyPanel.RepairTargets(map!), targets => ColonyPanel.ConfirmRepair(map!, targets)),
            () => WithTargets(ColonyPanel.CleanTargets(map!), targets => ColonyPanel.ConfirmClean(map!, targets))
        ];
        string? checkpointBlocked = Checkpoints.Availability();
        ButtonPair(0, "Spawn items…", map is not null, left[0], Checkpoints.ActionName,
            checkpointBlocked is null, Checkpoints.ConfirmSave, ItemsPanel.SpawnHelp, checkpointBlocked ?? Checkpoints.Help);
        ButtonPair(1, "Heal selected colonist", pawn is not null && ColonistActions.HealableInjuryCount(pawn) > 0, left[1],
            "Refill selected needs", pawn is not null && ColonistActions.RefillableNeedCount(pawn) > 0,
            () => ColonistActions.RefillNeeds(pawn!, map!), ColonistPanel.HealHelp, ColonistPanel.NeedsHelp);
        ButtonPair(2, "Repair selected buildings", map is not null, left[2], "Recharge batteries", map is not null,
            () => WithTargets(ColonyPanel.ChargeTargets(map!), targets => ColonyPanel.ConfirmCharge(map!, targets)),
            ColonyPanel.RepairHelp, ColonyPanel.ChargeHelp);
        ButtonPair(3, "Clean Home area", map is not null, left[3], "Finish research", project is { CanStartNow: true },
            () => ColonyProjectsPanel.ConfirmResearch(manager, project!), ColonyPanel.CleanHelp, ColonyProjectsPanel.ResearchHelp);
        if (card.Capacity > 4)
            DrawAction(card.Row(4), "Finish selected plans",
                map is not null && ColonyProjectsPanel.SelectedPlans(map).Length > 0,
                () =>
                {
                    if (map is null || Construction.FindBuilder(map) is not { } builder)
                    {
                        Messages.Message("No eligible builder is currently available.", MessageTypeDefOf.RejectInput, false);
                        return;
                    }

                    Thing[] plans = ColonyProjectsPanel.SelectedPlans(map);
                    Thing[] ready = plans.Where(plan => Construction.BlockedReason(plan, map, builder) is null).ToArray();
                    WithTargets(ready, targets => ColonyProjectsPanel.ConfirmConstruction(map, builder, targets, plans.Length));
                }, ColonyProjectsPanel.ConstructionHelp);

        void ButtonPair(int index, string first, bool firstReady, Action firstAction, string second, bool secondReady,
            Action secondAction, string firstHelp, string secondHelp)
        {
            if (index >= card.Capacity) return;
            Rect row = card.Row(index);
            float width = (row.width - Gap) / 2f;
            DrawAction(new Rect(row.x, row.y, width, row.height), first, firstReady, firstAction, firstHelp);
            DrawAction(new Rect(row.x + width + Gap, row.y, width, row.height), second, secondReady, secondAction, secondHelp);
        }
    }

    private static void DrawAction(Rect rect, string title, bool enabled, Action action, string? help = null)
    {
        if (TrainerUi.Button(rect, title, enabled)) action();
        TrainerUi.RegisterTooltip(rect, help);
    }

    private static void WithTargets<T>(T[] targets, Action<T[]> confirm)
    {
        if (targets.Length > 0) confirm(targets);
        else Messages.Message("No eligible targets for this action.", MessageTypeDefOf.RejectInput, false);
    }

    private void DrawRoster(DashboardCard card)
    {
        if (snapshot is not { } current)
        {
            card.Lines(["No free colonists on this map."]);
            return;
        }

        Pawn[] available = current.Colonists.Where(pawn => ColonistActions.IsAvailable(pawn, current.Map)).ToArray();
        if (available.Length == 0)
        {
            card.Lines(["No free colonists available to edit on this map."]);
            return;
        }

        bool showHeadings = card.Capacity >= 3;
        int firstRow = showHeadings ? 1 : 0;
        int perPage = card.Capacity - firstRow - 1;
        if (showHeadings)
        {
            Rect heading = card.Row(0);
            TrainerUi.TextAt(new Rect(heading.x + 7f, heading.y, heading.width - 92f, heading.height),
                "Name", TrainerUi.TextMuted, GameFont.Tiny);
            TrainerUi.TextAt(new Rect(heading.xMax - 105f, heading.y, 76f, heading.height),
                "Health", TrainerUi.TextMuted, GameFont.Tiny, TextAnchor.MiddleRight);
        }

        DrawPageControls(card.Row(card.Capacity - 1), available.Length, perPage, ref rosterPage);
        int start = rosterPage * perPage;
        for (int i = start; i < Math.Min(available.Length, start + perPage); i++)
        {
            Pawn pawn = available[i];
            Rect row = card.Row(i - start + firstRow);
            bool injured = DashboardSnapshot.HasInjury(pawn);
            Color signal = pawn.Downed ? TrainerUi.Danger : injured ? TrainerUi.TextWarning : TrainerUi.Accent;
            string status = pawn.Downed ? "Downed" : injured ? "Injured" : "Available";
            DrawTableRow(row, i - start, interactive: true);
            float iconSize = Math.Min(24f, row.height - 2f);
            Widgets.ThingIcon(new Rect(row.x + 5f, row.center.y - iconSize / 2f, iconSize, iconSize), pawn);
            float nameX = row.x + iconSize + 11f;
            TrainerUi.TextAt(new Rect(nameX, row.y, row.xMax - nameX - 84f, row.height),
                pawn.LabelShortCap, TrainerUi.Ink);
            TrainerUi.TextAt(new Rect(row.xMax - 81f, row.y, 52f, row.height),
                $"{pawn.health.summaryHealth.SummaryHealthPercent:P0}", signal, GameFont.Small, TextAnchor.MiddleRight);
            TrainerUi.TextAt(new Rect(row.xMax - 21f, row.y, 12f, row.height), "›", signal);
            TrainerUi.RegisterTooltip(row, $"{pawn.LabelShortCap} · {status} · Open character editor");
            if (Widgets.ButtonInvisible(row)) editColonist(pawn);
        }
    }

    private void DrawStock(DashboardCard card)
    {
        if (stock.Length == 0)
        {
            card.Lines(["No counted stock on this map. Set minimum stock for resources you want to track at zero."]);
            return;
        }

        if (card.Capacity < 3)
        {
            card.Lines(stock.Take(card.Capacity).Select(row => FormatStock(row)));
            return;
        }

        bool showColumns = card.Bounds.width >= 395f && card.Capacity >= 4;
        bool showForecast = showColumns && card.Bounds.width >= 545f;
        int firstEntry = showColumns ? 2 : 1;
        int perPage = card.Capacity - firstEntry - 1;
        Rect toolbar = card.Row(0);
        float buttonWidth = Math.Min(130f, toolbar.width);
        DrawAction(new Rect(toolbar.xMax - buttonWidth, toolbar.y, buttonWidth, toolbar.height), "Stock settings", true,
            () => ConfigureStock(card.Tile),
            "Trends measure net stock change, including hauling, spending and production.");
        if (toolbar.width >= 240f)
            TrainerUi.TextAt(new Rect(toolbar.x + 6f, toolbar.y, toolbar.width - buttonWidth - 10f, toolbar.height),
                previousStock is null ? "Collecting trend data" : "Net stock change per day", TrainerUi.TextMuted, GameFont.Tiny);
        if (showColumns)
            DrawStockColumns(card.Row(1), "Resource", "On hand", "Per day", "Minimum",
                showForecast ? "Days to min." : null, TrainerUi.TextMuted, GameFont.Tiny);

        DrawPageControls(card.Row(card.Capacity - 1), stock.Length, perPage, ref stockPage);
        int start = stockPage * perPage;
        for (int i = start; i < Math.Min(stock.Length, start + perPage); i++)
        {
            StockRow data = stock[i];
            Rect row = card.Row(i - start + firstEntry);
            string text = FormatStock(data);
            Color accent = data.Count < data.Minimum ? TrainerUi.TextWarning : TrainerUi.Ink;
            DrawTableRow(row, i - start);
            if (showColumns)
            {
                string delta = data.DailyChange is { } change ? $"{change:+#,##0.0;-#,##0.0;0}" : "—";
                DrawStockColumns(row, data.Def.LabelCap, $"{data.Count:N0}", delta,
                    data.Minimum == 0 ? "—" : $"{data.Minimum:N0}", showForecast ? $"{DaysToMinimum(data):N1}" : null,
                    accent, GameFont.Small);
            }
            else
            {
                Rect inset = new(row.x + 6f, row.y, row.width - 12f, row.height);
                TrainerUi.TextAt(inset, text, accent);
            }
            TrainerUi.RegisterTooltip(row, text);
        }
    }

    private static void DrawTableRow(Rect row, int index, bool interactive = false)
    {
        if (interactive && Mouse.IsOver(row))
            Widgets.DrawBoxSolid(row, TrainerUi.AccentSurface);
        else if (index % 2 == 0)
            Widgets.DrawBoxSolid(row, TrainerUi.Raised);
    }

    private static void DrawStockColumns(Rect row, string name, string amount, string daily, string minimum,
        string? forecast, Color color, GameFont font)
    {
        float numericWidth = Math.Min(97f, row.width * 0.19f);
        float firstNumber = row.xMax - 8f - (forecast is null ? 3f : 4f) * numericWidth;
        TrainerUi.TextAt(new Rect(row.x + 7f, row.y, firstNumber - row.x - 12f, row.height), name, color, font);
        DrawNumber(0, amount);
        DrawNumber(1, daily);
        DrawNumber(2, minimum);
        if (forecast is not null) DrawNumber(3, forecast.Length > 0 ? forecast : "—");

        void DrawNumber(int column, string value) =>
            TrainerUi.TextAt(new Rect(firstNumber + column * numericWidth, row.y, numericWidth, row.height),
                value, color, font, TextAnchor.MiddleRight);
    }

    private void ConfigureStock(DashboardTile tile) => Find.WindowStack.Add(new FloatMenu(
    [
        new("Set minimum for a resource…", ChooseMinimumStock),
        new($"Automatic reserve  ·  {tile.ReserveDays} days", () => Find.WindowStack.Add(new DashboardNumberDialog(
            "Automatic reserve days (0 disables)", tile.ReserveDays, 0, 60, value =>
            {
                Change(() => tile.ReserveDays = value);
                OnEnter();
            })))
    ]));

    private static string FormatStock(StockRow row)
    {
        string trend = row.DailyChange is { } change ? $"{change:+#,##0.0;-#,##0.0;0}/day" : "collecting trend";
        string forecast = DaysToMinimum(row) is { } days ? $"  ·  {days:N1} days to minimum" : "";
        string minimum = row.Minimum > 0 ? $"  ·  min {row.Minimum:N0}" : "";
        return $"{row.Def.LabelCap}  ·  {row.Count:N0}  ·  {trend}{minimum}{forecast}";
    }

    private static double? DaysToMinimum(StockRow row) => row.DailyChange is < -0.01d && row.Count > row.Minimum
        ? (row.Count - row.Minimum) / -row.DailyChange.Value : null;

    private void ChooseMinimumStock()
    {
        var defs = DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def.CountAsResource)
            .OrderBy(def => def.label).Select(def => new FloatMenuOption(
                $"{def.LabelCap}  ·  {layout.MinimumStock.GetValueOrDefault(def.defName):N0}",
                () => Find.WindowStack.Add(new DashboardNumberDialog($"Minimum stock for {def.LabelCap}",
                    layout.MinimumStock.GetValueOrDefault(def.defName), 0, int.MaxValue, value =>
                    {
                        if (value == 0) layout.MinimumStock.Remove(def.defName);
                        else layout.MinimumStock[def.defName] = value;
                        SaveLayout();
                        OnEnter();
                    })))).ToList();
        if (defs.Count > 0) Find.WindowStack.Add(new FloatMenu(defs));
    }

    private static void DrawPageControls(Rect row, int total, int perPage, ref int page)
    {
        int pages = Math.Max(1, (total + perPage - 1) / perPage);
        page = Math.Clamp(page, 0, pages - 1);
        if (pages == 1)
        {
            TrainerUi.TextAt(row, $"{total:N0} {(total == 1 ? "entry" : "entries")}", TrainerUi.TextMuted,
                GameFont.Tiny, TextAnchor.MiddleRight);
            return;
        }

        const float buttonWidth = 29f;
        float controlsX = row.xMax - buttonWidth * 2f - 5f;
        if (TrainerUi.Button(new Rect(controlsX, row.y, buttonWidth, row.height), "‹", page > 0)) page--;
        if (TrainerUi.Button(new Rect(row.xMax - buttonWidth, row.y, buttonWidth, row.height), "›", page + 1 < pages)) page++;
        TrainerUi.TextAt(new Rect(row.x + 6f, row.y, controlsX - row.x - 16f, row.height),
            $"{page + 1} / {pages}  ·  {total:N0} entries", TrainerUi.TextMuted, GameFont.Tiny, TextAnchor.MiddleRight);
    }
}

internal sealed class DashboardNumberDialog : Window
{
    private readonly string label;
    private readonly int min;
    private readonly int max;
    private readonly Action<int> save;
    private string input;

    public DashboardNumberDialog(string label, int value, int min, int max, Action<int> save)
    {
        this.label = label;
        this.min = min;
        this.max = max;
        this.save = save;
        input = value.ToString();
        doCloseX = true;
        closeOnAccept = false;
        absorbInputAroundWindow = true;
    }

    public override Vector2 InitialSize => new(400f, 151f);

    public override void DoWindowContents(Rect bounds)
    {
        TrainerUi.Label(new Rect(0f, 0f, bounds.width - 25f, 29f), label, Color.white);
        input = Widgets.TextField(new Rect(0f, 39f, bounds.width - 92f, 30f), input, 10);
        bool valid = int.TryParse(input, out int value) && value >= min && value <= max;
        if (!TrainerUi.Button(new Rect(bounds.width - 82f, 39f, 82f, 30f), "Save", valid, true)) return;
        save(value);
        Close();
    }
}
