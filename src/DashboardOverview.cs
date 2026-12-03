using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed partial class DashboardPanel
{
    private enum DashboardPage { Overview, People, Stock, Operations, System }

    private static readonly DashboardPage[] Pages = Enum.GetValues<DashboardPage>();
    private const float MetricHeight = 85f;
    private DashboardPage page;
    private string? pendingWidget;

    private void DrawOverviewHeader(Rect bounds)
    {
        float buttonWidth = bounds.width < 450f ? 77f : 96f;
        Rect editButton = new(bounds.xMax - buttonWidth, bounds.y + 3f, buttonWidth, 27f);
        if (TrainerUi.Button(editButton, editing ? "Done" : "Edit layout", primary: editing))
        {
            editing = !editing;
            dragged = null;
            scroll = Vector2.zero;
        }

        if (editing)
        {
            if (TrainerUi.Button(new Rect(editButton.x, bounds.y + 34f, buttonWidth, 23f), "Options"))
                ShowOptions();
        }
        else
        {
            bool paused = Find.TickManager.Paused;
            Color signal = snapshot is null ? TrainerUi.TextMuted : paused ? TrainerUi.TextWarning : TrainerUi.Accent;
            Rect status = new(editButton.x, bounds.y + 34f, buttonWidth, 20f);
            Widgets.DrawBoxSolid(new Rect(status.x + 3f, status.y + 7f, 6f, 6f), signal);
            TrainerUi.TextAt(new Rect(status.x + 15f, status.y, status.width - 15f, status.height),
                snapshot is null ? "No map" : paused ? "Paused" : "Live", signal, GameFont.Tiny);
        }

        float width = Math.Max(0f, editButton.x - bounds.x - Gap);
        string title = snapshot?.Map.Parent?.LabelCap.ToString() ?? "Colony dashboard";
        TrainerUi.TextAt(new Rect(bounds.x, bounds.y, width, 33f), title, TrainerUi.Ink, GameFont.Medium);
        string subtitle = editing ? "Drag widget headings to change their order" : snapshot is { } current
            ? string.Join("  ·  ", current.Metrics["weather"])
            : "Open a colony map to view live stats";
        Rect detail = new(bounds.x, bounds.y + 34f, width, 22f);
        TrainerUi.TextAt(detail, subtitle, TrainerUi.TextMuted);
        TrainerUi.RegisterTooltip(detail, subtitle);
    }

    private void DrawTabs(Rect strip)
    {
        TrainerUi.Rule(strip.x, strip.yMax - 1f, strip.width);
        float tabWidth = Math.Min(124f, strip.width / Pages.Length);
        GameFont font = tabWidth >= 91f ? GameFont.Small : GameFont.Tiny;
        for (int i = 0; i < Pages.Length; i++)
        {
            DashboardPage candidate = Pages[i];
            bool selected = candidate == page;
            Rect rect = new(strip.x + i * tabWidth, strip.y, tabWidth - 2f, strip.height);
            bool hovered = Mouse.IsOver(rect);
            if (selected || hovered)
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.y, rect.width, rect.height - 2f),
                    selected ? TrainerUi.AccentSurface : TrainerUi.Surface);
            if (selected)
                Widgets.DrawBoxSolid(new Rect(rect.x, rect.yMax - 2f, rect.width, 2f), TrainerUi.Accent);
            TrainerUi.TextAt(rect, candidate.ToString(), selected ? TrainerUi.Accent : TrainerUi.TextMuted,
                font, TextAnchor.MiddleCenter);
            if (Widgets.ButtonInvisible(rect)) OpenPage(candidate);
        }
    }

    private void OpenPage(DashboardPage target, string? widget = null)
    {
        if (page == target && widget is null) return;
        page = target;
        pendingWidget = widget;
        dragged = null;
        scroll = Vector2.zero;
    }

    private bool VisibleOnPage(string id) => page switch
    {
        DashboardPage.Overview => id is "minimap" or "roster" or "alerts" or "weather" or "score" or "quick" ||
            id.StartsWith("custom-", StringComparison.Ordinal),
        DashboardPage.People => id is "roster" or "population" or "health" or "needs" or "animals",
        DashboardPage.Stock => id is "stock" or "resources" or "food" or "power" or "wealth",
        DashboardPage.Operations => id is "quick" or "basic-cheats" or "favorites" or "profiles" or "research" or "buildings" or
            "production" or "security" or "threat" or "radar" or "analyzer" or "alerts",
        DashboardPage.System => id is "saves" or "comparison" or "notifications" or "undo" or "automation" or
            "performance" or "session" or "counter" or "storyteller" or "connection" or "dlc" or "mods",
        _ => false
    };

    private static float MetricsHeight(float width) => (width < 560f ? 2 : 1) * (MetricHeight + Gap);

    private void DrawOverviewMetrics(float width)
    {
        int columns = width < 560f ? 2 : 4;
        float cardWidth = (width - (columns - 1) * Gap) / columns;
        DashboardSnapshot? data = snapshot;
        DrawMetric(0, "Colonists", data?.Colonists.Length.ToString("N0"),
            data is null ? null : $"{data.Injured:N0} injured", data?.Injured > 0 ? TrainerUi.TextWarning : TrainerUi.Accent,
            DashboardPage.People, "roster");
        DrawMetric(1, "Food reserve", data is not null && float.IsFinite(data.FoodDays) ? $"{data.FoodDays:N1} days" : null,
            "Estimated supply", data?.FoodDays < 2f ? TrainerUi.TextWarning : TrainerUi.Accent, DashboardPage.Stock, "food");
        DrawMetric(2, "Net power", data is null ? null : FormatPower(data.PowerBalance),
            "Connected grid", data?.PowerBalance < 0f ? TrainerUi.Danger : TrainerUi.Accent, DashboardPage.Stock, "power");
        DrawMetric(3, "Hostiles", data?.Hostiles.Length.ToString("N0"), "Visible on this map",
            data?.Hostiles.Length > 0 ? TrainerUi.Danger : TrainerUi.Accent, DashboardPage.Operations, "radar");

        void DrawMetric(int index, string title, string? value, string? detail, Color color, DashboardPage target, string widget)
        {
            Rect box = new(index % columns * (cardWidth + Gap), index / columns * (MetricHeight + Gap),
                cardWidth, MetricHeight);
            bool hover = Mouse.IsOver(box);
            Widgets.DrawBoxSolidWithOutline(box, hover ? TrainerUi.Raised : TrainerUi.Surface,
                hover ? color : TrainerUi.Border);
            Widgets.DrawBoxSolid(new Rect(box.x + 1f, box.y + 1f, box.width - 2f, 2f), color);
            float labelWidth = Math.Max(0f, box.width - 24f);
            TrainerUi.TextAt(new Rect(box.x + 12f, box.y + 8f, labelWidth - 12f, 21f),
                title, TrainerUi.TextMuted, GameFont.Tiny);
            TrainerUi.TextAt(new Rect(box.xMax - 22f, box.y + 8f, 12f, 21f), "›", color);
            TrainerUi.TextAt(new Rect(box.x + 12f, box.y + 27f, labelWidth, 30f),
                value ?? "—", TrainerUi.Ink, GameFont.Medium);
            TrainerUi.TextAt(new Rect(box.x + 12f, box.y + 57f, labelWidth, 19f),
                value is null ? "No data" : detail ?? "", color, GameFont.Tiny);
            if (Widgets.ButtonInvisible(box)) OpenPage(target, widget);
        }
    }

    private static string FormatPower(float watts) => Math.Abs(watts) >= 1000f
        ? $"{watts / 1000f:+0.0;-0.0;0} kW" : $"{watts:+0;-0;0} W";

    private void DrawNeeds(DashboardCard card)
    {
        if (snapshot is not { } current)
        {
            card.Lines(["Open a colony map."]);
            return;
        }

        for (int i = 0; i < Math.Min(card.Capacity, current.Needs.Length); i++)
        {
            var (label, level) = current.Needs[i];
            DrawLevel(card.Row(i), label, level);
        }
    }

    private void DrawResearch(DashboardCard card)
    {
        if (snapshot is not { ResearchProgress: { } progress } current)
        {
            card.Lines(snapshot?.Metrics["research"] ?? ["Open a colony map."]);
            return;
        }

        card.Lines([current.Metrics["research"][0]]);
        if (card.Capacity > 1) DrawLevel(card.Row(1), "Progress", progress);
    }

    private static void DrawLevel(Rect row, string label, float value)
    {
        const float valueWidth = 45f;
        float labelWidth = Math.Min(102f, row.width * 0.45f);
        Color accent = value < 0.35f ? TrainerUi.TextWarning : TrainerUi.Accent;
        TrainerUi.TextAt(new Rect(row.x, row.y, labelWidth, row.height), label, TrainerUi.TextMuted);
        float meterWidth = row.width - labelWidth - valueWidth - 5f;
        if (meterWidth > 8f)
            TrainerUi.Meter(new Rect(row.x + labelWidth, row.center.y - 2f, meterWidth, 5f), value, accent);
        TrainerUi.TextAt(new Rect(row.xMax - valueWidth, row.y, valueWidth, row.height),
            float.IsFinite(value) ? value.ToString("P0") : "—", accent, GameFont.Tiny, TextAnchor.MiddleRight);
    }
}
