using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class ExpansionPanel
{
    private const int HonorGrant = 5;
    private const float PsyfocusHeight = 109f;
    private const float CertaintyHeight = 109f;
    public const float RoyaltyHeight = 493f;
    public const float IdeologyHeight = 474f;
    public const string HonorHelp = "Adds 5 honor with the Empire. The game applies its usual title and promotion rules.";
    public const string PsyfocusHelp = "Restores psyfocus to 100% for a colonist with a psylink. Neural heat stays the same.";
    public const string CertaintyHelp = "Restores certainty in the colonist's current ideoligion to 100%. Their ideoligion stays the same.";

    private Map? targetMap;
    private Pawn? selectedPawn;
    private readonly RoyaltyTitleOverview titleOverview = new();
    private readonly IdeologyReformOverview reformOverview = new();

    public void DrawRoyalty(Rect panel, ActionControls controls)
    {
        if (TrainerUi.CurrentMap is not { } map)
        {
            DrawBlocked(panel, controls, "Open a colony map to use Royalty tools.");
            return;
        }

        Pawn? pawn = DrawTarget(panel, map, controls, highlightMissingTarget: true);
        if (pawn is null)
        {
            DrawLine(panel, 45f, "Choose a colonist on this map.");
            return;
        }

        Faction? empire = Find.FactionManager.OfEmpire;
        Pawn_RoyaltyTracker? royalty = pawn.royalty;
        bool hasHonor = empire is { defeated: false } && royalty is not null;
        int honor = empire is not null && royalty is not null ? royalty.GetFavor(empire) : 0;
        bool canGrant = hasHonor && honor <= int.MaxValue - HonorGrant;
        float titleHeight = Math.Min(400f, panel.height - 38f - TrainerUi.Gap - PsyfocusHeight);
        Rect titleCard = new(panel.x, panel.y + 38f, panel.width, titleHeight);
        TrainerUi.DrawCard(titleCard);
        Rect titleArea = titleCard.ContractedBy(TrainerUi.Padding);
        float buttonY = titleArea.height - TrainerUi.ControlHeight;
        titleOverview.Draw(new Rect(titleArea.x, titleArea.y, titleArea.width, buttonY - TrainerUi.Gap),
            controls, pawn, empire, honor);
        if (controls.Button(ActionIds.GrantHonor, ActionRect(titleArea, buttonY), $"Grant {HonorGrant} honor", HonorHelp,
                canGrant) && empire is not null && royalty is not null)
        {
            TrainerUi.ConfirmChange(
                $"Grant {HonorGrant} Empire honor to {pawn.LabelShortCap}?\n\n" +
                $"Current unspent honor is {honor}. RimWorld may spend some of the grant on a title.",
                () => GrantHonor(pawn, map, empire, honor));
        }

        Rect psylinkCard = new(panel.x, titleCard.yMax + TrainerUi.Gap, panel.width, PsyfocusHeight);
        TrainerUi.DrawCard(psylinkCard);
        Rect psylinkArea = psylinkCard.ContractedBy(TrainerUi.Padding);
        Pawn_PsychicEntropyTracker? psyfocus = pawn.HasPsylink ? pawn.psychicEntropy : null;
        DrawGroup(psylinkArea, 0f, "Psylink");
        DrawLine(psylinkArea, 29f, psyfocus is null ? "This colonist needs a psylink."
            : psyfocus.CurrentPsyfocus >= 1f ? "Psyfocus is already full." : $"Psyfocus: {psyfocus.CurrentPsyfocus:P0}");
        if (controls.Button(ActionIds.RefillPsyfocus, ActionRect(psylinkArea, psylinkArea.height - TrainerUi.ControlHeight), "Refill psyfocus", PsyfocusHelp,
                psyfocus is { CurrentPsyfocus: < 1f }) && psyfocus is not null)
        {
            psyfocus.RechargePsyfocus();
            DashboardSession.Record($"Refilled psyfocus for {pawn.LabelShortCap}.");
            Messages.Message($"Refilled psyfocus for {pawn.LabelShortCap}.", pawn, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    private static void GrantHonor(Pawn pawn, Map map, Faction empire, int previewedHonor)
    {
        if (TrainerUi.CurrentMap != map || !ColonistActions.IsAvailable(pawn, map)
            || Find.FactionManager.OfEmpire != empire || empire.defeated
            || pawn.royalty is not { } royalty || royalty.GetFavor(empire) != previewedHonor)
        {
            Messages.Message("The colonist or their Empire honor has changed. Review the action again.",
                MessageTypeDefOf.RejectInput, false);
            return;
        }

        royalty.GainFavor(empire, HonorGrant);
        DashboardSession.Record($"Granted {HonorGrant} Empire honor to {pawn.LabelShortCap}.");
        Messages.Message($"{pawn.LabelShortCap} now has {royalty.GetFavor(empire)} unspent Empire honor.",
            pawn, MessageTypeDefOf.PositiveEvent, false);
    }

    public void DrawIdeology(Rect panel, ActionControls controls)
    {
        if (TrainerUi.CurrentMap is not { } map)
        {
            DrawBlocked(panel, controls, "Open a colony map to use Ideology tools.");
            return;
        }

        if (Find.IdeoManager.classicMode)
        {
            DrawBlocked(panel, controls, "Ideoligions are disabled in this game.");
            return;
        }

        Pawn? pawn = DrawTarget(panel, map, controls, controls.IsSelected(ActionIds.RestoreCertainty));
        float reformHeight = Math.Min(408f, panel.height - 38f - TrainerUi.Gap - CertaintyHeight);
        Rect reform = new(panel.x, panel.y + 38f, panel.width, reformHeight);
        reformOverview.Draw(reform, map, controls);

        Rect certainty = new(panel.x, reform.yMax + TrainerUi.Gap, panel.width, CertaintyHeight);
        TrainerUi.DrawCard(certainty);
        Rect area = certainty.ContractedBy(TrainerUi.Padding);
        Pawn_IdeoTracker? belief = pawn is not null && !pawn.DevelopmentalStage.Baby() ? pawn.ideo : null;
        Ideo? personal = belief?.Ideo;
        DrawGroup(area, 0f, "Colonist certainty");
        DrawLine(area, 29f, personal is not null && belief is not null
            ? belief.Certainty >= 1f ? "Certainty is already full." : $"{personal.name}  ·  Certainty: {belief.Certainty:P0}"
            : pawn is null ? "Choose a colonist to restore their certainty." : "This colonist has no active ideoligion.");
        if (controls.Button(ActionIds.RestoreCertainty, ActionRect(area, area.height - TrainerUi.ControlHeight), "Restore certainty", CertaintyHelp,
                personal is not null && belief is { Certainty: < 1f }) && pawn is not null && belief is not null)
        {
            belief.OffsetCertainty(1f);
            DashboardSession.Record($"Restored certainty for {pawn.LabelShortCap}.");
            Messages.Message($"{pawn.LabelShortCap}'s certainty is now {belief.Certainty:P0}.",
                pawn, MessageTypeDefOf.PositiveEvent, false);
        }
    }

    private Pawn? DrawTarget(Rect panel, Map map, ActionControls controls, bool highlightMissingTarget)
    {
        if (targetMap != map)
        {
            targetMap = map;
            selectedPawn = TrainerUi.SelectedColonist(map);
        }

        if (selectedPawn is { } pawn && !ColonistActions.IsAvailable(pawn, map)) selectedPawn = null;
        Rect picker = new(panel.x, panel.y, panel.width, 32f);
        if (selectedPawn is null && highlightMissingTarget) controls.HighlightPrerequisite(picker);
        TrainerUi.DrawColonistPicker(picker, map, selectedPawn, pawn =>
        {
            selectedPawn = pawn;
            controls.RequestReveal();
        });
        return selectedPawn;
    }

    private static void DrawLine(Rect panel, float offset, string text)
    {
        Rect line = new(panel.x, panel.y + offset, panel.width, 28f);
        TrainerUi.StatusLine(line, text);
    }

    private static void DrawBlocked(Rect panel, ActionControls controls, string message)
    {
        Rect reason = TrainerUi.StatusCard(panel, message);
        controls.HighlightPrerequisite(reason);
    }

    private static void DrawGroup(Rect panel, float offset, string heading) =>
        TrainerUi.GroupHeading(new Rect(panel.x, panel.y + offset, panel.width, 23f), heading);

    private static Rect ActionRect(Rect panel, float offset)
    {
        float width = Math.Min(224f, panel.width);
        return new Rect(panel.xMax - width, panel.y + offset, width, TrainerUi.ControlHeight);
    }
}
