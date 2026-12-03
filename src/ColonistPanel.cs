using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class ColonistPanel
{
    public const string HealHelp = "Heals temporary injuries on this colonist. Scars, missing body parts, and illnesses remain.";
    public const string NeedsHelp = "Tops up food, rest, recreation, and comfort for this colonist.";
    public const string SkillHelp =
        "Sets the chosen skill's base level from 0 to 20 and resets progress toward the next level. Aptitudes still apply.";

    private Pawn? selectedPawn;
    private SkillDef? selectedSkill;
    private string levelText = "";
    private bool initializedTarget;

    public void Draw(Rect panel)
    {
        Map? map = TrainerUi.CurrentMap;
        if (map is null)
        {
            Widgets.Label(new Rect(0f, panel.y, panel.width, 28f), "Open a colony map to use these actions.");
            return;
        }

        if (!initializedTarget)
        {
            initializedTarget = true;
            SetPawn(Find.Selector.SingleSelectedThing is Pawn pawn && ColonistActions.IsAvailable(pawn, map)
                ? pawn : null);
        }

        if (selectedPawn is { } previous && !ColonistActions.IsAvailable(previous, map))
        {
            SetPawn(null);
        }

        DrawPawnPicker(panel, map);
        if (selectedPawn is not { } target)
        {
            Widgets.Label(new Rect(0f, panel.y + 44f, panel.width, 28f), "Choose a colonist on this map.");
            return;
        }

        DrawHealthAndNeeds(panel, map, target);
        DrawSkills(panel, map, target);
    }

    private void DrawPawnPicker(Rect panel, Map map)
    {
        string selected = selectedPawn is { } pawn ? $"Colonist: {pawn.LabelShortCap}" : "Choose colonist";
        if (!TrainerUi.ActionButton(new Rect(0f, panel.y, panel.width, 32f), selected,
                "Choose which free colonist on the current map receives these actions."))
        {
            return;
        }

        var choices = map.mapPawns.FreeColonistsSpawned
            .Where(pawn => ColonistActions.IsAvailable(pawn, map))
            .OrderBy(pawn => pawn.LabelShort, StringComparer.CurrentCultureIgnoreCase)
            .Select(pawn => new FloatMenuOption(pawn.LabelShortCap, () => SetPawn(pawn)))
            .ToList();
        if (choices.Count == 0)
        {
            choices.Add(new FloatMenuOption("No available colonists on this map.", null));
        }

        Find.WindowStack.Add(new FloatMenu(choices));
    }

    private void SetPawn(Pawn? pawn)
    {
        selectedPawn = pawn;
        selectedSkill = null;
        levelText = "";
    }

    private static void DrawHealthAndNeeds(Rect panel, Map map, Pawn pawn)
    {
        float y = panel.y + 52f;
        float width = (panel.width - 12f) / 2f;
        int injuries = ColonistActions.HealableInjuryCount(pawn);
        int needs = ColonistActions.RefillableNeedCount(pawn);
        if (TrainerUi.ActionButton(new Rect(0f, y, width, 32f), $"Heal injuries ({injuries})", HealHelp, injuries > 0))
        {
            ColonistActions.HealInjuries(pawn, map);
        }

        if (TrainerUi.ActionButton(new Rect(width + 12f, y, width, 32f), $"Refill needs ({needs})", NeedsHelp, needs > 0))
        {
            ColonistActions.RefillNeeds(pawn, map);
        }

        Widgets.LabelEllipses(new Rect(0f, y + 37f, panel.width, 27f),
            "Heal temporary injuries or refill food, rest, recreation, and comfort.");
    }

    private void DrawSkills(Rect panel, Map map, Pawn pawn)
    {
        float y = panel.y + 133f;
        SkillRecord? skill = selectedSkill is { } def ? pawn.skills?.GetSkill(def) : null;
        string selection = skill is null ? "Choose skill" : (string)skill.def.LabelCap;
        if (TrainerUi.ActionButton(new Rect(0f, y, panel.width, 32f), selection,
                "Choose one enabled skill to edit for this colonist."))
        {
            var choices = (pawn.skills?.skills ?? [])
                .OrderBy(record => record.def.label, StringComparer.CurrentCultureIgnoreCase)
                .Select(record => new FloatMenuOption(
                    record.TotallyDisabled ? $"{record.def.LabelCap} (disabled)" : $"{record.def.LabelCap} — {record.GetLevel(false)}",
                    record.TotallyDisabled ? null : () =>
                    {
                        selectedSkill = record.def;
                        levelText = record.GetLevel(false).ToString();
                    }))
                .ToList();
            if (choices.Count == 0)
            {
                choices.Add(new FloatMenuOption("This colonist has no skills.", null));
            }

            Find.WindowStack.Add(new FloatMenu(choices));
        }

        if (skill is null)
        {
            return;
        }

        Widgets.Label(new Rect(0f, y + 45f, 94f, 28f), "Base level");
        Rect levelField = new(96f, y + 43f, 66f, 31f);
        levelText = Widgets.TextField(levelField, levelText, 3);
        TooltipHandler.TipRegion(levelField, "Enter a whole number from 0 to 20.");
        bool validLevel = int.TryParse(levelText, out int level) && level is >= SkillRecord.MinLevel and <= SkillRecord.MaxLevel;
        bool canApply = validLevel && !skill.TotallyDisabled && skill.GetLevel(false) != level;
        if (TrainerUi.ActionButton(new Rect(panel.width - 138f, y + 43f, 138f, 31f), "Set level", SkillHelp, canApply))
        {
            ColonistActions.SetSkillLevel(pawn, map, skill.def, level);
        }

        string detail = skill.TotallyDisabled
            ? "This skill is disabled for this colonist."
            : $"Base: {skill.GetLevel(false)}   Effective: {skill.Level}   Enter a base level from 0 to 20.";
        Widgets.LabelEllipses(new Rect(0f, y + 82f, panel.width, 27f), detail);
    }
}
