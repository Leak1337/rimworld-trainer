using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class BiotechPanel
{
    public const string BandwidthAction = "Grant +20 bandwidth";
    public const string AddAction = "Add xenogene";
    public const string RemoveAction = "Remove xenogene";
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

    public void Draw(Rect panel)
    {
        if (TrainerUi.CurrentMap is not { } map)
        {
            DrawLine(panel, 0f, "Open a colony map to use Biotech tools.");
            return;
        }

        if (targetMap != map)
        {
            targetMap = map;
            selectedPawn = TrainerUi.SelectedColonist(map);
            selectedGene = null;
        }

        if (selectedPawn is { } previous && !ColonistActions.IsAvailable(previous, map)) selectedPawn = null;
        TrainerUi.DrawColonistPicker(new Rect(panel.x, panel.y, panel.width, 32f), map, selectedPawn, pawn =>
        {
            selectedPawn = pawn;
            selectedGene = null;
        });
        if (selectedPawn is not { } target)
        {
            DrawLine(panel, 43f, "Choose a colonist on this map.");
            return;
        }

        DrawBandwidth(panel, target, map);
        if (target.genes is { } genes)
        {
            DrawGenes(panel, target, map, genes);
        }
        else
        {
            DrawLine(panel, 104f, "This colonist does not have a gene tracker.");
        }
    }

    private static void DrawBandwidth(Rect panel, Pawn pawn, Map map)
    {
        Pawn_MechanitorTracker? tracker = MechanitorUtility.IsMechanitor(pawn) ? pawn.mechanitor : null;
        HediffDef? boost = DefDatabase<HediffDef>.GetNamedSilentFail("RimWorldTrainer_BandwidthBoost");
        bool granted = boost is not null && pawn.health.hediffSet.HasHediff(boost);
        string status = tracker is null ? "This colonist needs a mechlink."
            : $"Bandwidth: {tracker.UsedBandwidth}/{tracker.TotalBandwidth} used{(granted ? "  ·  Bonus active" : "")}";
        Widgets.LabelEllipses(new Rect(panel.x, panel.y + 46f, panel.width - 224f, 28f), status);
        if (TrainerUi.ActionButton(new Rect(panel.xMax - 218f, panel.y + 43f, 218f, 34f), BandwidthAction, BandwidthHelp,
                tracker is not null && boost is not null && !granted) && tracker is not null && boost is not null)
        {
            TrainerUi.ConfirmChange(
                $"Grant {pawn.LabelShortCap} +20 mech bandwidth?\n\n" +
                $"Current use: {tracker.UsedBandwidth}/{tracker.TotalBandwidth}. The bonus is saved with the colony.",
                () => GrantBandwidth(pawn, map, boost));
        }

        Widgets.DrawLineHorizontal(panel.x, panel.y + 91f, panel.width);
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
        Messages.Message($"{pawn.LabelShortCap} now has {tracker.TotalBandwidth} total mech bandwidth.",
            pawn, MessageTypeDefOf.PositiveEvent, false);
    }

    private void DrawGenes(Rect panel, Pawn pawn, Map map, Pawn_GeneTracker genes)
    {
        DrawLine(panel, 104f, "Find an in-game gene");
        string nextQuery = Widgets.TextField(new Rect(panel.x, panel.y + 133f, panel.width, 30f), query, 80);
        if (nextQuery != query || matches is null)
        {
            query = nextQuery;
            string term = query.Trim();
            matches = catalog.Where(gene => gene.label.Contains(term, StringComparison.OrdinalIgnoreCase)
                || gene.defName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (!matches.Contains(selectedGene)) selectedGene = null;
            geneScroll = Vector2.zero;
        }

        float footer = Math.Max(170f, panel.height - 70f);
        DrawGeneList(new Rect(panel.x, panel.y + 171f, panel.width, Math.Max(0f, footer - 177f)), genes, matches);

        GeneDef? gene = selectedGene;
        string? addBlocked = gene is null ? null : WhyAddIsBlocked(genes, gene);
        string? removeBlocked = gene is null ? null : WhyRemoveIsBlocked(genes, gene);
        string detail = gene is null ? "Choose a gene."
            : $"{gene.LabelCap}  ·  {(genes.HasGene(gene) ? removeBlocked ?? "Xenogene installed" : addBlocked ?? "Available")}";
        DrawLine(panel, footer, detail);

        float width = Math.Min(190f, (panel.width - 10f) / 2f);
        bool add = TrainerUi.ActionButton(new Rect(panel.x, panel.y + footer + 28f, width, 34f), AddAction, AddHelp,
            gene is not null && addBlocked is null);
        bool remove = TrainerUi.ActionButton(new Rect(panel.x + width + 10f, panel.y + footer + 28f, width, 34f),
            RemoveAction, RemoveHelp, gene is not null && removeBlocked is null);
        if ((add || remove) && gene is not null)
        {
            string verb = add ? "Add" : "Remove";
            string effect = add ? "This installs it as a xenogene." : "This removes the installed xenogene.";
            TrainerUi.ConfirmChange($"{verb} {gene.LabelCap} for {pawn.LabelShortCap}?\n\n{effect}",
                () => EditGene(pawn, map, gene, add));
        }
    }

    private void DrawGeneList(Rect viewport, Pawn_GeneTracker genes, GeneDef[] found)
    {
        if (found.Length == 0)
        {
            Widgets.Label(new Rect(viewport.x, viewport.y, viewport.width, 28f), "No matching supported genes.");
            return;
        }

        const float rowHeight = 28f;
        float width = viewport.width - 18f;
        Widgets.BeginScrollView(viewport, ref geneScroll, new Rect(0f, 0f, width, rowHeight * found.Length));
        int first = Math.Max(0, (int)(geneScroll.y / rowHeight));
        int end = Math.Min(found.Length, first + (int)Math.Ceiling(viewport.height / rowHeight) + 1);
        for (int i = first; i < end; i++)
        {
            GeneDef gene = found[i];
            Rect row = new(0f, i * rowHeight, width, rowHeight);
            if (gene == selectedGene) Widgets.DrawHighlightSelected(row);
            Widgets.DrawHighlightIfMouseover(row);
            string status = genes.HasXenogene(gene) ? "  ·  Xenogene" : genes.HasEndogene(gene) ? "  ·  Inherited" : "";
            Widgets.LabelEllipses(new Rect(6f, row.y, row.width - 8f, row.height), $"{gene.LabelCap}{status}");
            if (Widgets.ButtonInvisible(row)) selectedGene = gene;
        }

        Widgets.EndScrollView();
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
        Messages.Message($"Updated {gene.LabelCap} for {pawn.LabelShortCap}.", pawn, MessageTypeDefOf.PositiveEvent, false);
    }

    private static bool IsSupported(GeneDef gene) =>
        string.Equals(gene.modContentPack?.PackageId, ModContentPack.BiotechModPackageId, StringComparison.OrdinalIgnoreCase)
        && gene.canGenerateInGeneSet && gene.geneClass == typeof(Gene) && gene.prerequisite is null && gene.biostatArc == 0;

    private static string? WhyAddIsBlocked(Pawn_GeneTracker genes, GeneDef gene)
    {
        if (genes.HasGene(gene)) return "This gene is already present.";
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
        Widgets.LabelEllipses(new Rect(panel.x, panel.y + offset, panel.width, 28f), text);
}
