using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class ColonistPanel
{
    public const string EditorHelp = "Edit one or more colonists and save individual profiles in this colony.";
    public const string HealHelp = "Heals temporary injuries on this colonist. Scars, missing body parts, and illnesses remain.";
    public const string NeedsHelp = "Tops up food, rest, recreation, and comfort for this colonist.";
    public const string SkillHelp =
        "Sets the chosen skill's base level from 0 to 20 and resets progress toward the next level. Aptitudes still apply.";
    public const string PassionAction = "Set skill passion";
    public const string PassionHelp = "Changes the chosen skill's passion. Passion affects learning speed. Skill level and XP are preserved.";

    private static readonly Passion[] Passions = [Passion.None, Passion.Minor, Passion.Major];

    private Pawn? selectedPawn;
    private SkillDef? selectedSkill;
    private string levelText = "";
    private Map? targetMap;

    public void Draw(Rect panel, ActionControls controls)
    {
        Map? map = TrainerUi.CurrentMap;
        if (map is null)
        {
            Rect reason = TrainerUi.StatusCard(panel, "Open a colony map to use these actions.");
            controls.HighlightPrerequisite(reason);
            return;
        }

        if (targetMap != map)
        {
            targetMap = map;
            SetPawn(TrainerUi.SelectedColonist(map));
        }

        if (selectedPawn is { } previous && !ColonistActions.IsAvailable(previous, map))
        {
            SetPawn(null);
        }

        float editorWidth = Math.Min(165f, panel.width * 0.50f);
        Rect picker = new(0f, panel.y, panel.width - editorWidth - 8f, 32f);
        if (selectedPawn is null) controls.HighlightPrerequisite(picker);
        TrainerUi.DrawColonistPicker(picker, map, selectedPawn, pawn =>
        {
            SetPawn(pawn);
            controls.RequestReveal();
        });
        Rect editor = new(panel.width - editorWidth, panel.y, editorWidth, 32f);
        if (controls.Button(ActionIds.PawnEditor, editor, "Open colonist editor", EditorHelp, primary: true))
        {
            Find.WindowStack.WindowOfType<TrainerWindow>()?.Close();
            Find.WindowStack.Add(new PawnEditorWindow(map, selectedPawn ?? TrainerUi.SelectedColonist(map)));
        }
        if (selectedPawn is not { } target)
        {
            TrainerUi.StatusCard(new Rect(panel.x, panel.y + 44f, panel.width, 48f), "Choose a colonist on this map.");
            return;
        }

        DrawHealthAndNeeds(panel, map, target, controls);
        DrawSkills(panel, map, target, controls);
    }

    private void SetPawn(Pawn? pawn)
    {
        selectedPawn = pawn;
        selectedSkill = null;
        levelText = "";
    }

    private static void DrawHealthAndNeeds(Rect panel, Map map, Pawn pawn, ActionControls controls)
    {
        Rect card = new(panel.x, panel.y + 41f, panel.width, 105f);
        TrainerUi.DrawCard(card);
        Rect area = card.ContractedBy(TrainerUi.Padding);
        TrainerUi.GroupHeading(new Rect(area.x, area.y, area.width, 20f), "Health and needs");
        float y = area.y + 28f;
        float width = (area.width - 10f) / 2f;
        int injuries = ColonistActions.HealableInjuryCount(pawn);
        int needs = ColonistActions.RefillableNeedCount(pawn);
        if (controls.Button(ActionIds.Heal, new Rect(area.x, y, width, 30f), $"Heal injuries ({injuries})", HealHelp, injuries > 0))
        {
            ColonistActions.HealInjuries(pawn, map);
        }

        if (controls.Button(ActionIds.RefillNeeds, new Rect(area.x + width + 10f, y, width, 30f), $"Refill needs ({needs})", NeedsHelp, needs > 0))
        {
            ColonistActions.RefillNeeds(pawn, map);
        }

        if (injuries == 0)
            TrainerUi.TextAt(new Rect(area.x, y + 35f, width, 21f), "No temporary injuries.", TrainerUi.TextMuted, GameFont.Tiny);
        if (needs == 0)
            TrainerUi.TextAt(new Rect(area.x + width + 10f, y + 35f, width, 21f), "No needs to refill.", TrainerUi.TextMuted, GameFont.Tiny);
    }

    private void DrawSkills(Rect panel, Map map, Pawn pawn, ActionControls controls)
    {
        TrainerUi.GroupHeading(new Rect(0f, panel.y + 152f, panel.width, 23f), "Skills");
        float y = panel.y + 186f;
        SkillRecord? skill = selectedSkill is { } def ? pawn.skills?.GetSkill(def) : null;
        string selection = skill is null ? "Choose skill" : (string)skill.def.LabelCap;
        Rect picker = new(0f, y, panel.width, 32f);
        if (skill is null)
        {
            controls.Highlight(ActionIds.SetSkill, picker);
            controls.Highlight(ActionIds.SetPassion, picker);
        }

        if (TrainerUi.MenuButton(picker, selection))
        {
            var choices = (pawn.skills?.skills ?? [])
                .OrderBy(record => record.def.label, StringComparer.CurrentCultureIgnoreCase)
                .Select(record => new TrainerMenuOption(
                    record.TotallyDisabled ? $"{record.def.LabelCap} (disabled)" : $"{record.def.LabelCap} — {record.GetLevel(false)}",
                    record.TotallyDisabled ? null : () =>
                    {
                        selectedSkill = record.def;
                        levelText = record.GetLevel(false).ToString();
                        controls.RequestReveal();
                    }))
                .ToList();
            if (choices.Count == 0)
            {
                choices.Add(new TrainerMenuOption("This colonist has no skills.", null));
            }

            TrainerUi.OpenMenu(choices);
        }

        if (skill is null)
        {
            return;
        }

        TrainerUi.TextAt(new Rect(0f, y + 45f, 94f, 28f), "Base level", TrainerUi.TextMuted);
        Rect levelField = new(96f, y + 43f, 66f, 31f);
        levelText = TrainerUi.TextField(levelField, levelText, 3);
        bool validLevel = int.TryParse(levelText, out int level) && level is >= SkillRecord.MinLevel and <= SkillRecord.MaxLevel;
        bool canApply = validLevel && !skill.TotallyDisabled && skill.GetLevel(false) != level;
        if (controls.Button(ActionIds.SetSkill, new Rect(panel.width - 138f, y + 43f, 138f, 31f), "Set level", SkillHelp, canApply))
        {
            SkillDef confirmedSkill = skill.def;
            TrainerUi.ConfirmChange(
                $"Change {pawn.LabelShortCap}'s {confirmedSkill.LabelCap} base level from {skill.GetLevel(false)} to {level}?\n\n" +
                "Progress toward the next level will reset.",
                () => ColonistActions.SetSkillLevel(pawn, map, confirmedSkill, level));
        }

        int baseLevel = skill.GetLevel(false);
        string status = skill.TotallyDisabled ? "This skill is disabled for this colonist."
            : !validLevel ? "Enter a whole number from 0 to 20."
            : level == baseLevel ? "This level is already set."
            : "Progress toward the next level will reset.";
        string detail = $"Base: {baseLevel}   Effective: {skill.Level}   ·   {status}";
        TrainerUi.StatusLine(new Rect(panel.x, y + 82f, panel.width, 27f), detail,
            warning: skill.TotallyDisabled || !validLevel);

        DrawPassion(new Rect(0f, y + 122f, panel.width, 34f), pawn, map, skill, controls);
    }

    private static void DrawPassion(Rect row, Pawn pawn, Map map, SkillRecord skill, ActionControls controls)
    {
        const float buttonWidth = 160f;
        TrainerUi.LabelMuted(new Rect(row.x, row.y + 3f, row.width - buttonWidth - 10f, 27f), $"Passion: {skill.passion}");
        if (!controls.Button(ActionIds.SetPassion, new Rect(row.xMax - buttonWidth, row.y, buttonWidth, row.height),
                PassionAction, PassionHelp, !skill.TotallyDisabled)) return;

        SkillDef def = skill.def;
        Passion previous = skill.passion;
        var choices = Passions.Select(passion => new TrainerMenuOption(
            passion == previous ? $"{passion} (current)" : passion.ToString(),
            passion == previous ? null : () =>
                TrainerUi.ConfirmChange(
                    $"Change {pawn.LabelShortCap}'s {def.LabelCap} passion from {previous} to {passion}?",
                    () => ColonistActions.SetSkillPassion(pawn, map, def, passion)))).ToList();
        TrainerUi.OpenMenu(choices);
    }
}
