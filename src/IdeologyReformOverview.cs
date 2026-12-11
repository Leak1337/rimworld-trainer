using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class IdeologyReformOverview
{
    public const string Action = "Reform progress";
    public const string Help = "Shows the colony's fluid ideoligion, development points and requirements for its next reform.";
    public const string FillAction = "Fill development points";
    public const string FillHelp = "Adds the points needed for the primary fluid ideoligion's next reform. Start the reform in RimWorld's Ideology tab.";

    private Ideo? previousIdeo;
    private int previousReform;
    private Vector2 scroll;

    public void Draw(Rect card, Map map, ActionControls controls)
    {
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(TrainerUi.Padding);
        Rect heading = new(area.x, area.y, area.width, 23f);
        TrainerUi.GroupHeading(heading, Action);
        TrainerUi.RegisterTooltip(heading, Help);
        controls.Highlight(ActionIds.ReformProgress, heading);
        float buttonWidth = Math.Min(224f, area.width);
        Rect button = new(area.xMax - buttonWidth, area.yMax - TrainerUi.ControlHeight, buttonWidth, TrainerUi.ControlHeight);

        FactionIdeosTracker? ideologies = Faction.OfPlayer.ideos;
        Ideo? primary = ideologies?.PrimaryIdeo;
        Ideo? fluid = ideologies?.FluidIdeo;
        if (fluid is null || fluid.development is not { } development)
        {
            string reason = fluid is not null ? "This fluid ideoligion has no development tracker."
                : primary is null ? "The colony has no ideoligion to reform."
                : $"{primary.name} is fixed. Reform requires a fluid ideoligion.";
            TrainerUi.StatusLine(new Rect(area.x, heading.yMax + 6f, area.width, 26f), reason, warning: true);
            controls.Button(ActionIds.FillDevelopment, button, FillAction, FillHelp, enabled: false);
            return;
        }

        if (fluid != previousIdeo || development.reformCount != previousReform)
        {
            scroll = Vector2.zero;
            previousIdeo = fluid;
            previousReform = development.reformCount;
        }

        int points = development.Points;
        int target = development.NextReformationDevelopmentPoints;
        long missing = Math.Max(0L, (long)target - points);
        bool ready = development.CanReformNow;
        bool isPrimary = fluid == primary;
        float y = heading.yMax + 6f;
        TrainerUi.StatusLine(new Rect(area.x, y, area.width, 24f),
            $"{fluid.name}  ·  {(isPrimary ? "Primary fluid ideoligion" : "Minority fluid ideoligion")}");
        TrainerUi.TextAt(new Rect(area.x, y + 24f, area.width, 23f),
            $"{points}/{target} development points  ·  {missing} missing", ready ? TrainerUi.Accent : TrainerUi.Ink);
        TrainerUi.Meter(new Rect(area.x, y + 50f, area.width, 5f), target > 0 ? (float)points / target : 1f, TrainerUi.Accent);
        string reformCount = development.reformCount == 1 ? "1 completed reform" : $"{development.reformCount} completed reforms";
        TrainerUi.StatusLine(new Rect(area.x, y + 60f, area.width, 25f),
            $"{reformCount}  ·  {(ready ? "Ready to reform" : "More points needed")}", warning: !ready);

        var lines = new List<string>();
        if (ready)
            lines.Add("Select this ideoligion and choose Reform in RimWorld's Ideology tab.");
        if (!isPrimary)
            lines.Add("Fill development points requires the fluid ideoligion to be the colony's primary.");
        lines.Add("A reform allows one major change to memes, structure, or styles.");
        if (!ready) AddPointSources(lines, fluid, development);

        float top = y + 92f;
        DrawDetails(new Rect(area.x, top, area.width, button.y - top - TrainerUi.Gap), lines);
        if (controls.Button(ActionIds.FillDevelopment, button, FillAction, FillHelp, isPrimary && missing is > 0 and <= int.MaxValue)
            && TrainerUi.CurrentMap == map && Faction.OfPlayer.ideos?.PrimaryIdeo == fluid
            && fluid.Fluid && fluid.development == development && development.TryAddDevelopmentPoints((int)missing))
        {
            DashboardSession.Record("Filled ideoligion development points.");
            Messages.Message("Ready to reform in the Ideology tab.", MessageTypeDefOf.PositiveEvent, false);
        }
    }

    private static void AddPointSources(List<string> lines, Ideo ideo, IdeoDevelopmentTracker development)
    {
        lines.Add("Convert someone to this ideoligion to gain 1 development point.");
        var rituals = new List<Precept_Ritual>();
        IdeoDevelopmentUtility.GetAllRitualsThatGiveDevelopmentPoints(ideo, rituals);
        if (rituals.Count > 0)
        {
            if (!development.CanBeDevelopedNow)
                lines.Add("Rituals can earn development points once a colonist follows this ideoligion.");
            lines.Add($"Rituals that can earn points  ·  {rituals.Select(ritual => ritual.LabelCap.ToString()).ToCommaList()}");
        }

        var questEvents = new List<HistoryEventDef>();
        IdeoDevelopmentUtility.GetAllQuestSuccessEventsThatGiveDevelopmentPoints(ideo, questEvents);
        if (questEvents.Count > 0)
            lines.Add($"Quest outcomes that can earn points  ·  {questEvents.Select(outcome => outcome.LabelCap.ToString()).ToCommaList()}");
    }

    private void DrawDetails(Rect viewport, List<string> lines)
    {
        float width = Math.Max(1f, viewport.width - TrainerUi.ScrollbarSpace);
        using var text = new TextBlock(GameFont.Small, TextAnchor.UpperLeft, newWordWrap: true);
        float[] heights = lines.Select(line => Math.Max(23f, Text.CalcHeight(line, width) + 6f)).ToArray();
        float height = heights.Sum();
        scroll.y = Math.Clamp(scroll.y, 0f, Math.Max(0f, height - viewport.height));
        Widgets.BeginScrollView(viewport, ref scroll, new Rect(0f, 0f, width, height));
        float y = 0f;
        for (int i = 0; i < lines.Count; i++)
        {
            TrainerUi.TextAt(new Rect(0f, y, width, heights[i]), lines[i], TrainerUi.TextMuted,
                anchor: TextAnchor.UpperLeft, wrap: true);
            y += heights[i];
        }
        TrainerUi.EndScrollView(viewport, scroll, height);
    }
}
