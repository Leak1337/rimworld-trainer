using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class MechControlGroupsWindow(Map map, Pawn mechanitor) : Window(TrainerUi.WindowDrawing)
{
    private readonly Game game = Current.Game;
    private MechanitorControlGroup? group;
    private Pawn? mech;
    private Vector2 groupScroll;
    private Vector2 mechScroll;

    public override Vector2 InitialSize => new(Math.Min(690, UI.screenWidth), Math.Min(500, UI.screenHeight));

    private Pawn_MechanitorTracker? Tracker =>
        Current.Game == game && TrainerUi.CurrentMap == map && ColonistActions.IsAvailable(mechanitor, map)
        && MechanitorUtility.IsMechanitor(mechanitor) ? mechanitor.mechanitor : null;

    public override void PreOpen()
    {
        base.PreOpen();
        forcePause = true;
        absorbInputAroundWindow = true;
        doCloseX = true;
    }

    public override void DoWindowContents(Rect bounds)
    {
        if (Tracker is not { } tracker)
        {
            Close();
            return;
        }

        TrainerUi.WindowTitle(new Rect(0f, 0f, bounds.width - 30f, 30f), BiotechPanel.ControlGroupsAction);
        TrainerUi.StatusLine(new Rect(0f, 34f, bounds.width, 26f),
            $"{mechanitor.LabelShortCap}  ·  Bandwidth {tracker.UsedBandwidth}/{tracker.TotalBandwidth} used");
        TrainerUi.Rule(0f, 64f, bounds.width);

        if (group is null || !tracker.controlGroups.Contains(group))
            SelectGroup(tracker.controlGroups.FirstOrDefault());
        if (group is null)
        {
            TrainerUi.StatusLine(new Rect(0f, 74f, bounds.width, 26f), "No control groups are available.");
            return;
        }

        const float listY = 103f;
        float leftWidth = Math.Min(245f, (bounds.width - TrainerUi.Gap) * 0.44f);
        float rightX = leftWidth + TrainerUi.Gap;
        float rightWidth = bounds.width - rightX;
        float buttonY = bounds.height - TrainerUi.ControlHeight;
        float listHeight = Math.Max(0f, buttonY - listY - 38f);

        TrainerUi.GroupHeading(new Rect(0f, 72f, leftWidth, 24f), "Groups");
        DrawGroups(new Rect(0f, listY, leftWidth, listHeight), tracker);
        TrainerUi.GroupHeading(new Rect(rightX, 72f, rightWidth, 24f), $"Group {group.Index} mechs");
        DrawMechs(new Rect(rightX, listY, rightWidth, listHeight), group);
        DrawCommands(new Rect(0f, buttonY, bounds.width, TrainerUi.ControlHeight), tracker, group);
    }

    private void SelectGroup(MechanitorControlGroup? next)
    {
        group = next;
        mech = null;
        mechScroll = Vector2.zero;
    }

    private void DrawGroups(Rect area, Pawn_MechanitorTracker tracker)
    {
        const float rowHeight = 32f;
        float height = rowHeight * tracker.controlGroups.Count;
        float width = TrainerUi.ScrollContentWidth(area, height);
        Widgets.BeginScrollView(area, ref groupScroll, new Rect(0f, 0f, width, height));
        for (int i = 0; i < tracker.controlGroups.Count; i++)
        {
            MechanitorControlGroup entry = tracker.controlGroups[i];
            string label = $"Group {entry.LabelIndexWithWorkMode}";
            int count = entry.MechsForReading.Count;
            if (DrawRow(new Rect(0f, i * rowHeight, width, rowHeight - 3f), i, label, count.ToString(), entry == group)
                && entry != group)
                SelectGroup(entry);
        }
        TrainerUi.EndScrollView(area, groupScroll, height);
    }

    private void DrawMechs(Rect area, MechanitorControlGroup selectedGroup)
    {
        const float rowHeight = 32f;
        List<Pawn> members = selectedGroup.MechsForReading;
        if (mech is not null && !members.Contains(mech)) mech = null;
        if (members.Count == 0)
        {
            TrainerUi.StatusLine(new Rect(area.x, area.y, area.width, 26f), "No mechs in this group.");
            return;
        }

        float height = rowHeight * members.Count;
        float width = TrainerUi.ScrollContentWidth(area, height);
        Widgets.BeginScrollView(area, ref mechScroll, new Rect(0f, 0f, width, height));
        for (int i = 0; i < members.Count; i++)
        {
            Pawn entry = members[i];
            string location = entry.Map == map ? "" : "Off map";
            if (DrawRow(new Rect(0f, i * rowHeight, width, rowHeight - 3f), i, entry.LabelShortCap, location, entry == mech))
                mech = entry;
        }
        TrainerUi.EndScrollView(area, mechScroll, height);
    }

    private static bool DrawRow(Rect row, int index, string label, string detail, bool selected)
    {
        TrainerUi.DrawRow(row, index, selected, interactive: true);
        float detailWidth = detail.Length > 0 ? Math.Min(57f, row.width * 0.30f) : 0f;
        TrainerUi.TextAt(new Rect(row.x + 8f, row.y, row.width - detailWidth - 16f, row.height),
            label, selected ? TrainerUi.Accent : TrainerUi.Ink);
        if (detailWidth > 0f)
            TrainerUi.TextAt(new Rect(row.xMax - detailWidth - 4f, row.y, detailWidth, row.height), detail,
                TrainerUi.TextMuted, GameFont.Tiny, TextAnchor.MiddleRight);
        TrainerUi.RegisterTooltip(row, detailWidth > 0f ? $"{label}  ·  {detail}" : label);
        return Widgets.ButtonInvisible(row);
    }

    private void DrawCommands(Rect row, Pawn_MechanitorTracker tracker, MechanitorControlGroup selectedGroup)
    {
        AcceptanceReport canControl = tracker.CanControlMechs;
        Pawn? selectedMech = mech;
        bool canMove = selectedMech is not null && IsMember(selectedMech, selectedGroup, tracker);
        string status = !canControl ? canControl.Reason ?? "The mechanitor cannot control mechs right now."
            : tracker.controlGroups.Count < 2 ? "Moving a mech requires a second group."
            : !canMove ? "Select a mech to move it to another group."
            : $"Selected mech: {selectedMech!.LabelShortCap}";
        TrainerUi.StatusLine(new Rect(row.x, row.y - 30f, row.width, 25f), status, warning: !canControl);

        float width = (row.width - TrainerUi.Gap) / 2f;
        if (TrainerUi.MenuButton(new Rect(row.x, row.y, width, row.height), "Set work mode", canControl))
        {
            TrainerUi.OpenMenu(DefDatabase<MechWorkModeDef>.AllDefsListForReading.OrderBy(mode => mode.uiOrder)
                .Select(mode => new TrainerMenuOption(mode.LabelCap, mode == selectedGroup.WorkMode ? null
                    : () => ConfirmMode(selectedGroup, mode))).ToList());
        }
        if (TrainerUi.MenuButton(new Rect(row.xMax - width, row.y, width, row.height), "Move to group",
                canControl && canMove && tracker.controlGroups.Count > 1) && selectedMech is not null)
        {
            TrainerUi.OpenMenu(tracker.controlGroups.Where(destination => destination != selectedGroup)
                .Select(destination => new TrainerMenuOption($"Group {destination.LabelIndexWithWorkMode}",
                    () => ConfirmMove(selectedMech, selectedGroup, destination))).ToList());
        }
    }

    private bool IsMember(Pawn member, MechanitorControlGroup source, Pawn_MechanitorTracker tracker) =>
        !member.Destroyed && !member.Dead && member.IsColonyMech && !member.IsGestating()
        && member.GetOverseer() == mechanitor && tracker.GetControlGroup(member) == source;

    private void ConfirmMove(Pawn member, MechanitorControlGroup source, MechanitorControlGroup destination)
    {
        TrainerUi.ConfirmChange(
            $"Move {member.LabelShortCap} from group {source.Index} to group {destination.LabelIndexWithWorkMode}?\n\n" +
            "The mech will follow the destination group's work mode.", () =>
            {
                if (Tracker is not { } tracker || !tracker.CanControlMechs || source == destination
                    || !tracker.controlGroups.Contains(source) || !tracker.controlGroups.Contains(destination)
                    || !IsMember(member, source, tracker))
                {
                    Reject("The mech or control group is no longer available.");
                    return;
                }

                destination.Assign(member);
                SelectGroup(destination);
                mech = member;
                DashboardSession.Record($"Moved {member.LabelShortCap} to mech group {destination.Index}.");
            });
    }

    private void ConfirmMode(MechanitorControlGroup selectedGroup, MechWorkModeDef mode)
    {
        MechWorkModeDef previousMode = selectedGroup.WorkMode;
        GlobalTargetInfo previousTarget = selectedGroup.Target;
        TrainerUi.ConfirmChange(
            $"Set group {selectedGroup.Index} to {mode.LabelCap}?\n\nThis changes the work mode for the whole group.", () =>
            {
                if (Tracker is not { } tracker || !tracker.CanControlMechs || !tracker.controlGroups.Contains(selectedGroup)
                    || selectedGroup.WorkMode != previousMode || selectedGroup.Target != previousTarget || mode == previousMode)
                {
                    Reject("The control group or its work mode has changed.");
                    return;
                }

                selectedGroup.SetWorkMode(mode);
                DashboardSession.Record($"Set mech group {selectedGroup.Index} to {mode.LabelCap}.");
            });
    }

    private static void Reject(string reason) => Messages.Message(reason, MessageTypeDefOf.RejectInput, false);
}
