using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class BiotechPanel
{
    public const string ControlGroupsAction = "Control groups";
    public const string BandwidthAction = "Grant +20 bandwidth";
    public const string AddAction = "Add xenogene";
    public const string RemoveAction = "Remove xenogene";
    public const string ControlGroupsHelp = "View a mechanitor's groups, move their mechs between groups, and change each group's work mode.";
    public const string BandwidthHelp = "Adds a one-time +20 mech bandwidth bonus to a colonist who already has a mechlink. The bonus is saved with the colony.";
    public const string AddHelp = "Adds the selected in-game gene as a xenogene. The trainer checks for duplicates and conflicts.";
    public const string RemoveHelp = "Removes the selected supported xenogene. Inherited genes and genes required by another gene stay in place.";

    private readonly GeneDef[] catalog = DefDatabase<GeneDef>.AllDefsListForReading
        .Where(IsSupported)
        .OrderBy(gene => gene.label, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(gene => gene.defName, StringComparer.Ordinal)
        .ToArray();

    private Map? targetMap;
    private Pawn? selectedPawn;
    private GeneDef? selectedGene;
    private string query = "";
    private GeneDef[]? matches;
    private Vector2 geneScroll;

    public void Draw(Rect panel, ActionControls controls)
    {
        if (TrainerUi.CurrentMap is not { } map)
        {
            Rect reason = TrainerUi.StatusCard(panel, "Open a colony map to use Biotech tools.");
            controls.HighlightPrerequisite(reason);
            return;
        }

        if (targetMap != map)
        {
            targetMap = map;
            selectedPawn = TrainerUi.SelectedColonist(map);
            selectedGene = null;
        }

        if (selectedPawn is { } previous && !ColonistActions.IsAvailable(previous, map)) selectedPawn = null;
        Rect picker = new(panel.x, panel.y, panel.width, 32f);
        if (selectedPawn is null) controls.HighlightPrerequisite(picker);
        TrainerUi.DrawColonistPicker(picker, map, selectedPawn, pawn =>
        {
            selectedPawn = pawn;
            selectedGene = null;
            controls.RequestReveal();
        });
        if (selectedPawn is not { } target)
        {
            Rect reason = TrainerUi.StatusCard(new Rect(panel.x, picker.yMax + TrainerUi.Gap, panel.width, 48f),
                "Choose a colonist on this map.");
            controls.HighlightPrerequisite(reason);
            return;
        }

        TrainerUi.DrawCard(new Rect(panel.x, panel.y + 38f, panel.width, 108f));
        TrainerUi.DrawCard(new Rect(panel.x, panel.y + 151f, panel.width, panel.height - 151f));
        panel = new Rect(panel.x + 12f, panel.y, panel.width - 24f, panel.height - 8f);
        DrawMechControl(panel, target, map, controls);
        TrainerUi.GroupHeading(new Rect(panel.x, panel.y + 155f, panel.width, 22f), "Gene editor");
        if (target.genes is { } genes)
        {
            DrawGenes(panel, target, map, genes, controls);
        }
        else
        {
            Rect reason = new(panel.x, panel.y + 179f, panel.width, 28f);
            controls.Highlight(ActionIds.AddXenogene, reason);
            controls.Highlight(ActionIds.RemoveXenogene, reason);
            TrainerUi.TextAt(reason, "This colonist does not have a gene tracker.", TrainerUi.TextMuted);
        }
    }

    private static void DrawMechControl(Rect panel, Pawn pawn, Map map, ActionControls controls)
    {
        Pawn_MechanitorTracker? tracker = MechanitorUtility.IsMechanitor(pawn) ? pawn.mechanitor : null;
        HediffDef? boost = DefDatabase<HediffDef>.GetNamedSilentFail("RimWorldTrainer_BandwidthBoost");
        bool granted = boost is not null && pawn.health.hediffSet.HasHediff(boost);
        bool hasGroups = tracker is not null && tracker.controlGroups.Count > 0;
        string status = tracker is null ? "This colonist needs a mechlink."
            : $"Bandwidth: {tracker.UsedBandwidth}/{tracker.TotalBandwidth} used  ·  {tracker.controlGroups.Count} control groups";
        if (tracker is not null)
        {
            if (controls.IsSelected(ActionIds.MechControlGroups) && !hasGroups) status = "No control groups are available.";
            if (granted) status += "  ·  Bonus already active";
            if (boost is null && controls.IsSelected(ActionIds.GrantBandwidth)) status = "The bandwidth bonus definition could not be loaded.";
        }
        TrainerUi.GroupHeading(new Rect(panel.x, panel.y + 44f, panel.width, 23f), "Mech control");
        DrawLine(panel, 73f, status);
        float button = Math.Min(218f, (panel.width - TrainerUi.Gap) / 2f);
        if (controls.Button(ActionIds.MechControlGroups, new Rect(panel.x, panel.y + 104f, button, 34f),
                ControlGroupsAction, ControlGroupsHelp, hasGroups))
        {
            Find.WindowStack.Add(new MechControlGroupsWindow(map, pawn));
        }
        if (controls.Button(ActionIds.GrantBandwidth, new Rect(panel.xMax - button, panel.y + 104f, button, 34f), BandwidthAction, BandwidthHelp,
                tracker is not null && boost is not null && !granted) && tracker is not null && boost is not null)
        {
            TrainerUi.ConfirmChange(
                $"Grant {pawn.LabelShortCap} +20 mech bandwidth?\n\n" +
                $"Current use: {tracker.UsedBandwidth}/{tracker.TotalBandwidth}. The bonus is saved with the colony.",
                () => GrantBandwidth(pawn, map, boost));
        }
    }

    private static void GrantBandwidth(Pawn pawn, Map map, HediffDef boost)
    {
        if (TrainerUi.CurrentMap != map || !ColonistActions.IsAvailable(pawn, map)
            || !MechanitorUtility.IsMechanitor(pawn) || pawn.mechanitor is not { } tracker
            || pawn.health.hediffSet.HasHediff(boost))
        {
            Messages.Message("The bandwidth bonus is no longer available for that colonist.",
                MessageTypeDefOf.RejectInput, false);
            return;
        }

        pawn.health.AddHediff(boost);
        tracker.Notify_BandwidthChanged();
        DashboardSession.Record($"Granted mech bandwidth to {pawn.LabelShortCap}.");
        Messages.Message($"{pawn.LabelShortCap} now has {tracker.TotalBandwidth} total mech bandwidth.",
            pawn, MessageTypeDefOf.PositiveEvent, false);
    }

    private void DrawGenes(Rect panel, Pawn pawn, Map map, Pawn_GeneTracker genes, ActionControls controls)
    {
        TrainerUi.TextAt(new Rect(panel.x, panel.y + 186f, 103f, 28f), "Find a gene", TrainerUi.TextMuted);
        string nextQuery = TrainerUi.TextField(new Rect(panel.x + 106f, panel.y + 185f, panel.width - 106f, 30f), query, 80);
        if (nextQuery != query || matches is null)
        {
            query = nextQuery;
            string term = query.Trim();
            matches = catalog.Where(gene => gene.label.Contains(term, StringComparison.OrdinalIgnoreCase)
                || gene.defName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (!matches.Contains(selectedGene)) selectedGene = null;
            geneScroll = Vector2.zero;
        }

        float footer = panel.height - 90f;
        DrawGeneList(new Rect(panel.x, panel.y + 218f, panel.width, Math.Max(0f, footer - 224f)), genes, matches, controls);

        GeneDef? gene = selectedGene;
        string? addBlocked = gene is null ? null : WhyAddIsBlocked(genes, gene);
        string? removeBlocked = gene is null ? null : WhyRemoveIsBlocked(genes, gene);
        DrawLine(panel, footer, gene is null ? "Choose a gene." : (string)gene.LabelCap);

        float width = Math.Min(190f, (panel.width - 10f) / 2f);
        float removeX = panel.x + panel.width / 2f + 5f;
        bool add = controls.Button(ActionIds.AddXenogene, new Rect(panel.x, panel.y + footer + 26f, width, 32f), AddAction, AddHelp,
            gene is not null && addBlocked is null);
        bool remove = controls.Button(ActionIds.RemoveXenogene, new Rect(removeX, panel.y + footer + 26f, width, 32f),
            RemoveAction, RemoveHelp, gene is not null && removeBlocked is null, destructive: true);
        float reasonWidth = (panel.width - 10f) / 2f;
        if (addBlocked is not null)
            TrainerUi.StatusLine(new Rect(panel.x, panel.y + footer + 62f, reasonWidth, 24f), addBlocked,
                warning: true, font: GameFont.Tiny);
        if (removeBlocked is not null)
            TrainerUi.StatusLine(new Rect(removeX, panel.y + footer + 62f, reasonWidth, 24f), removeBlocked,
                warning: true, font: GameFont.Tiny);
        if ((add || remove) && gene is not null)
        {
            string verb = add ? "Add" : "Remove";
            string effect = add ? "This installs it as a xenogene." : "This removes the installed xenogene.";
            TrainerUi.ConfirmChange($"{verb} {gene.LabelCap} for {pawn.LabelShortCap}?\n\n{effect}",
                () => EditGene(pawn, map, gene, add), destructive: !add);
        }
    }

    private void DrawGeneList(Rect viewport, Pawn_GeneTracker genes, GeneDef[] found, ActionControls controls)
    {
        if (found.Length == 0)
        {
            TrainerUi.TextAt(new Rect(viewport.x, viewport.y, viewport.width, 28f), "No matching supported genes.", TrainerUi.TextMuted);
            return;
        }

        const float rowHeight = 28f;
        float width = TrainerUi.ScrollContentWidth(viewport, found.Length * rowHeight);
        Widgets.BeginScrollView(viewport, ref geneScroll, new Rect(0f, 0f, width, rowHeight * found.Length));
        int first = Math.Max(0, (int)(geneScroll.y / rowHeight));
        int end = Math.Min(found.Length, first + (int)Math.Ceiling(viewport.height / rowHeight) + 1);
        for (int i = first; i < end; i++)
        {
            GeneDef gene = found[i];
            Rect row = new(0f, i * rowHeight, width, rowHeight);
            TrainerUi.DrawRow(row, i, selected: gene == selectedGene, interactive: true);
            string status = genes.HasXenogene(gene) ? "Xenogene" : genes.HasEndogene(gene) ? "Inherited" : "";
            TrainerUi.TextAt(new Rect(9f, row.y, row.width - 102f, row.height), gene.LabelCap,
                gene == selectedGene ? TrainerUi.Accent : TrainerUi.Ink);
            TrainerUi.TextAt(new Rect(row.xMax - 89f, row.y, 81f, row.height), status,
                TrainerUi.TextMuted, GameFont.Tiny, TextAnchor.MiddleRight);
            if (Widgets.ButtonInvisible(row))
            {
                selectedGene = gene;
                controls.RequestReveal();
            }
        }

        TrainerUi.EndScrollView(viewport, geneScroll, rowHeight * found.Length);
    }

    private static void EditGene(Pawn pawn, Map map, GeneDef gene, bool add)
    {
        if (TrainerUi.CurrentMap != map || !ColonistActions.IsAvailable(pawn, map) || pawn.genes is not { } genes)
        {
            Messages.Message("That colonist is no longer available on this map.", MessageTypeDefOf.RejectInput, false);
            return;
        }

        string? blocked = add ? WhyAddIsBlocked(genes, gene) : WhyRemoveIsBlocked(genes, gene);
        if (blocked is not null)
        {
            Messages.Message(blocked, MessageTypeDefOf.RejectInput, false);
            return;
        }

        if (add) genes.AddGene(gene, xenogene: true);
        else genes.RemoveGene(genes.Xenogenes.First(existing => existing.def == gene));
        DashboardSession.Record($"{(add ? "Added" : "Removed")} {gene.LabelCap} for {pawn.LabelShortCap}.");
        Messages.Message($"Updated {gene.LabelCap} for {pawn.LabelShortCap}.", pawn, MessageTypeDefOf.PositiveEvent, false);
    }

    private static bool IsSupported(GeneDef gene) =>
        string.Equals(gene.modContentPack?.PackageId, ModContentPack.BiotechModPackageId, StringComparison.OrdinalIgnoreCase)
        && gene.canGenerateInGeneSet && gene.geneClass == typeof(Gene) && gene.prerequisite is null && gene.biostatArc == 0;

    private static string? WhyAddIsBlocked(Pawn_GeneTracker genes, GeneDef gene)
    {
        if (genes.HasEndogene(gene) || genes.HasXenogene(gene)) return "This gene is already present.";
        Gene? conflict = genes.GenesListForReading.FirstOrDefault(existing => gene.ConflictsWith(existing.def) || existing.def.ConflictsWith(gene));
        return conflict is null ? null : $"Conflicts with {conflict.def.LabelCap}.";
    }

    private static string? WhyRemoveIsBlocked(Pawn_GeneTracker genes, GeneDef gene)
    {
        if (!genes.HasXenogene(gene)) return "Only installed xenogenes can be removed.";
        Gene? dependent = genes.GenesListForReading.FirstOrDefault(existing => existing.def.prerequisite == gene);
        return dependent is null ? null : $"Required by {dependent.def.LabelCap}.";
    }

    private static void DrawLine(Rect panel, float offset, string text) =>
        TrainerUi.StatusLine(new Rect(panel.x, panel.y + offset, panel.width, 28f), text);
}
