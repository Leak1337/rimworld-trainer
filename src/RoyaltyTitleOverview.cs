using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class RoyaltyTitleOverview
{
    public const string Action = "Royal title progress";
    public const string Help = "Shows the current Empire title, missing honor and requirements for the next rank.";

    private enum RowKind { Note, Heading, Met, Needed }
    private readonly record struct Row(string Label, RowKind Kind = RowKind.Note);

    private Vector2 scroll;
    private Pawn? previousPawn;
    private RoyalTitleDef? previousTarget;

    public void Draw(Rect area, ActionControls controls, Pawn pawn, Faction? empire, int honor)
    {
        Rect heading = new(area.x, area.y, area.width, 23f);
        TrainerUi.GroupHeading(heading, "Empire title");
        TrainerUi.RegisterTooltip(heading, Help);
        controls.Highlight(ActionIds.RoyalTitleProgress, heading);
        if (empire is null || pawn.royalty is not { } royalty)
        {
            string reason = empire is null ? "The Empire faction is unavailable in this game."
                : "This colonist cannot earn Empire titles.";
            TrainerUi.StatusLine(new Rect(area.x, heading.yMax + 6f, area.width, 26f), reason, warning: true);
            return;
        }

        RoyalTitleDef? current = royalty.GetCurrentTitle(empire);
        RoyalTitleDef? next = current.GetNextTitle(empire);
        float y = heading.yMax + 5f;
        TrainerUi.StatusLine(new Rect(area.x, y, area.width, 23f), $"Current title  ·  {current?.GetLabelCapFor(pawn) ?? "None"}");
        y += 24f;
        if (empire.defeated || pawn.IsMutant && pawn.mutant.Def.disableTitles || next is null)
        {
            string reason = empire.defeated ? "The Empire is defeated. Advancement is unavailable."
                : pawn.IsMutant && pawn.mutant.Def.disableTitles ? "This colonist's mutant type disables titles."
                : "No higher Empire title available through honor.";
            TrainerUi.StatusLine(new Rect(area.x, y, area.width, 23f), reason, warning: empire.defeated || next is not null);
            TrainerUi.StatusLine(new Rect(area.x, y + 24f, area.width, 23f), $"{honor} unspent Empire honor");
            return;
        }

        long missing = Math.Max(0L, (long)next.favorCost - honor);
        TrainerUi.TextAt(new Rect(area.x, y, area.width, 23f), $"Next title  ·  {next.GetLabelCapFor(pawn)}", TrainerUi.Ink);
        TrainerUi.StatusLine(new Rect(area.x, y + 24f, area.width, 23f),
            $"{honor}/{next.favorCost} honor  ·  {missing} missing", warning: missing > 0);

        RoyalTitleDef? earned = missing == 0 ? royalty.GetTitleAwardedWhenUpdating(empire, honor) : null;
        RoyalTitleDef ceremonyTitle = earned ?? next;
        if (pawn != previousPawn || ceremonyTitle != previousTarget)
        {
            scroll = Vector2.zero;
            previousPawn = pawn;
            previousTarget = ceremonyTitle;
        }

        var rows = new List<Row>();
        AddPromotion(rows, pawn, empire, ceremonyTitle, earned is not null);
        if (ceremonyTitle != next && !next.throneRoomRequirements.NullOrEmpty())
        {
            rows.Add(new($"Throne room for {next.GetLabelCapFor(pawn)}", RowKind.Heading));
            AddThroneRoom(rows, pawn, next);
        }
        AddLivingRequirements(rows, pawn, royalty, next);
        float listY = y + 54f;
        DrawRows(new Rect(area.x, listY, area.width, area.yMax - listY), rows);
    }

    private static void AddPromotion(List<Row> rows, Pawn pawn, Faction empire, RoyalTitleDef title, bool earned)
    {
        rows.Add(new($"Promotion to {title.GetLabelCapFor(pawn)}", RowKind.Heading));
        if (title.AwardWorker is RoyalTitleAwardWorker_Instant)
        {
            rows.Add(new("RimWorld awards this title automatically when enough honor is gained."));
            return;
        }

        Quest? quest = earned ? RoyalTitleUtility.GetCurrentBestowingCeremonyQuest(pawn, empire) : null;
        string status = quest?.State == QuestState.Ongoing ? "Bestowing ceremony in progress."
            : quest is not null ? "Bestowing quest offered. Check the quest to arrange the ceremony."
            : earned ? "Enough honor for a bestowing ceremony."
            : "Complete an Empire bestowing ceremony after earning enough honor.";
        rows.Add(new(status));
        if (empire.HostileTo(Faction.OfPlayer))
            rows.Add(new("Restore non-hostile relations with the Empire for a bestowing quest.", RowKind.Needed));
        if (pawn.Map is { IsPlayerHome: false })
            rows.Add(new("Bring this colonist to a colony map to accept the ceremony quest.", RowKind.Needed));
        if (quest is { State: not QuestState.Ongoing })
        {
            foreach (QuestPart_RequirementsToAccept part in quest.PartsListForReading.OfType<QuestPart_RequirementsToAccept>())
            {
                if (part is QuestPart_RequirementsToAcceptThroneRoom or QuestPart_RequirementsToAcceptPawnOnColonyMap)
                    continue;
                AcceptanceReport report = part.CanAccept();
                if (!report.Accepted && !report.Reason.NullOrEmpty()) rows.Add(new(report.Reason, RowKind.Needed));
            }
        }
        if (!title.throneRoomRequirements.NullOrEmpty())
        {
            rows.Add(new("Throne room", RowKind.Heading));
            AddThroneRoom(rows, pawn, title);
        }
    }

    private static void AddThroneRoom(List<Row> rows, Pawn pawn, RoyalTitleDef title)
    {
        Building_Throne? throne = pawn.ownership?.AssignedThrone;
        Room? room = throne is { Spawned: true } && throne.Map == pawn.Map ? throne.GetRoom() : null;
        if (room is null)
            rows.Add(new("Assign a throne to this colonist on the current map.", RowKind.Needed));
        else if (RoomRoleWorker_ThroneRoom.Validate(room) is { } problem)
        {
            rows.Add(new(problem, RowKind.Needed));
            room = null;
        }

        AddRoomChecks(rows, title.throneRoomRequirements, room, pawn);
    }

    private static void AddLivingRequirements(List<Row> rows, Pawn pawn, Pawn_RoyaltyTracker royalty, RoyalTitleDef title)
    {
        var bedroom = new List<Row>();
        if (royalty.CanRequireBedroom() && !title.bedroomRequirements.NullOrEmpty())
        {
            IEnumerable<RoomRequirement>? requirements = pawn.story is not null
                ? title.GetBedroomRequirements(pawn) : title.bedroomRequirements;
            if (requirements is null)
                bedroom.Add(new("The Ascetic trait waives bedroom requirements."));
            else
            {
                Room? room = pawn.ownership is not null && royalty.HasPersonalBedroom() ? pawn.ownership.OwnedRoom : null;
                if (room is null) bedroom.Add(new("Assign a personal bedroom to this colonist.", RowKind.Needed));
                AddRoomChecks(bedroom, requirements, room, pawn);
            }
        }

        var apparel = new List<Row>();
        if (royalty.allowApparelRequirements && pawn.apparel is not null)
        {
            foreach (ApparelRequirement requirement in title.requiredApparel.OrElseEmptyEnumerable())
            {
                string bodyParts = requirement.bodyPartGroupsMatchAny.OrElseEmptyEnumerable().Select(group => group.label).ToCommaList();
                string label = bodyParts.NullOrEmpty() ? "Required apparel" : $"Apparel for {bodyParts}";
                if (!ApparelUtility.IsRequirementActive(requirement, ApparelRequirementSource.Title, pawn, out var waived))
                {
                    apparel.Add(new($"{label}  ·  Waived by {waived}"));
                    continue;
                }

                string options = requirement.AllRequiredApparelForPawn(pawn, includeWorn: true).Distinct()
                    .Select(def => def.label).ToCommaList();
                if (!options.NullOrEmpty()) label += $"  ·  Examples: {options}";
                apparel.Add(new(label, requirement.IsMet(pawn) ? RowKind.Met : RowKind.Needed));
            }
            if (title.requiredMinimumApparelQuality > QualityCategory.Awful)
                apparel.Add(new($"Minimum apparel quality  ·  {title.requiredMinimumApparelQuality.GetLabel()}"));
        }

        string meals = title.foodRequirement.Defined && RoyalTitleUtility.ShouldBecomeConceitedOnNewTitle(pawn)
            ? title.SatisfyingMeals(includeDrugs: false).Take(5).Select(def => def.label).ToCommaList() : "";
        if (bedroom.Count == 0 && apparel.Count == 0 && meals.NullOrEmpty()) return;

        rows.Add(new($"After promotion to {title.GetLabelCapFor(pawn)}", RowKind.Heading));
        if (bedroom.Count > 0)
        {
            rows.Add(new("Bedroom", RowKind.Heading));
            rows.AddRange(bedroom);
        }
        if (apparel.Count > 0)
        {
            rows.Add(new("Apparel", RowKind.Heading));
            rows.AddRange(apparel);
        }
        if (!meals.NullOrEmpty()) rows.Add(new($"Meal examples  ·  {meals}"));
    }

    private static void AddRoomChecks(List<Row> rows, IEnumerable<RoomRequirement> requirements, Room? room, Pawn pawn)
    {
        foreach (RoomRequirement requirement in requirements)
        {
            string label = requirement.LabelCap(room);
            if (requirement.Disabled(room, pawn))
                rows.Add(new($"{label}  ·  Waived"));
            else
                rows.Add(new(label, room is not null && requirement.Met(room, pawn) ? RowKind.Met : RowKind.Needed));
        }
    }

    private void DrawRows(Rect viewport, List<Row> rows)
    {
        float width = Math.Max(1f, viewport.width - TrainerUi.ScrollbarSpace);
        using var text = new TextBlock(GameFont.Small, TextAnchor.UpperLeft, newWordWrap: true);
        string[] labels = rows.Select(row => row.Kind switch
        {
            RowKind.Met => $"{row.Label}  ·  Met",
            RowKind.Needed => $"{row.Label}  ·  Needed",
            _ => row.Label
        }).ToArray();
        float[] heights = labels.Select(label => Math.Max(23f, Text.CalcHeight(label, width) + 4f)).ToArray();
        float height = heights.Sum();
        scroll.y = Math.Clamp(scroll.y, 0f, Math.Max(0f, height - viewport.height));
        Widgets.BeginScrollView(viewport, ref scroll, new Rect(0f, 0f, width, height));
        float y = 0f;
        for (int i = 0; i < rows.Count; i++)
        {
            Rect line = new(0f, y, width, heights[i]);
            if (rows[i].Kind == RowKind.Heading)
                TrainerUi.GroupHeading(line, labels[i]);
            else
                TrainerUi.TextAt(line, labels[i], rows[i].Kind == RowKind.Needed ? TrainerUi.TextWarning : TrainerUi.TextMuted,
                    anchor: TextAnchor.UpperLeft, wrap: true);
            y += heights[i];
        }
        TrainerUi.EndScrollView(viewport, scroll, height);
    }
}
