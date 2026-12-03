using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class TrainerWindow : Window
{
    private const float RowHeight = 32f;
    private readonly ColonistPanel colonists = new();
    private bool showColonists;

    private readonly ThingDef[] catalog = DefDatabase<ThingDef>.AllDefsListForReading
        .Where(ItemSpawn.CanSpawn)
        .OrderBy(item => item.label, StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(item => item.defName, StringComparer.Ordinal)
        .ToArray();

    private string search = "";
    private string amount = "1";
    private ThingDef[]? matches;
    private Vector2 scrollPosition;
    private ThingDef? selectedItem;
    private ThingDef? selectedMaterial;
    private ThingDef[] materials = [];

    public TrainerWindow()
    {
        optionalTitle = "RimWorld Trainer";
        doCloseX = true;
        closeOnAccept = false;
        absorbInputAroundWindow = true;
        forcePause = true;
    }

    public override Vector2 InitialSize => new(Math.Min(720f, UI.screenWidth), Math.Min(590f, UI.screenHeight));

    public override void DoWindowContents(Rect bounds)
    {
        float width = bounds.width;
        Widgets.Label(new Rect(0f, 0f, width, 24f), $"RimWorld {VersionControl.CurrentVersionStringWithRev}");
        Widgets.LabelEllipses(new Rect(0f, 25f, width, 24f), $"Active DLCs: {ActiveExpansions()}");

        float tabWidth = (width - 8f) / 2f;
        if (Widgets.RadioButtonLabeled(new Rect(0f, 56f, tabWidth, 28f), "Items", !showColonists))
        {
            showColonists = false;
        }

        if (Widgets.RadioButtonLabeled(new Rect(tabWidth + 8f, 56f, tabWidth, 28f), "Colonists", showColonists))
        {
            showColonists = true;
        }

        Rect panel = new(0f, 96f, width, Math.Max(0f, bounds.height - 96f));
        if (showColonists)
        {
            colonists.Draw(panel);
        }
        else
        {
            DrawItems(panel);
        }
    }

    private void DrawItems(Rect bounds)
    {
        float width = bounds.width;
        Widgets.Label(new Rect(0f, bounds.y + 2f, 58f, 28f), "Search");
        string query = Widgets.TextField(new Rect(64f, bounds.y, width - 64f, 30f), search, 100);
        if (matches is null || query != search)
        {
            search = query;
            string term = query.Trim();
            matches = term.Length == 0 ? catalog : catalog.Where(item =>
                item.label?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true ||
                item.defName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
            scrollPosition = Vector2.zero;
        }

        float footerTop = bounds.yMax - 98f;
        float catalogTop = bounds.y + 41f;
        DrawCatalog(new Rect(0f, catalogTop, width, Math.Max(0f, footerTop - catalogTop - 8f)), matches);
        DrawSpawnControls(new Rect(0f, footerTop, width, 98f));
    }

    private void DrawCatalog(Rect viewport, ThingDef[] items)
    {
        if (items.Length == 0)
        {
            Widgets.Label(viewport, "No matching items.");
            return;
        }

        float rowWidth = viewport.width - 18f;
        Widgets.BeginScrollView(viewport, ref scrollPosition, new Rect(0f, 0f, rowWidth, items.Length * RowHeight));
        int first = Math.Max(0, (int)(scrollPosition.y / RowHeight));
        int end = Math.Min(items.Length, first + (int)Math.Ceiling(viewport.height / RowHeight) + 1);
        for (int index = first; index < end; index++)
        {
            ThingDef item = items[index];
            Rect row = new(0f, index * RowHeight, rowWidth, RowHeight);
            if (item == selectedItem)
            {
                Widgets.DrawHighlightSelected(row);
            }

            Widgets.DrawHighlightIfMouseover(row);
            Widgets.ThingIcon(new Rect(4f, row.y + 3f, 26f, 26f), item);
            Widgets.LabelEllipses(new Rect(38f, row.y + 3f, row.width - 42f, 26f), item.LabelCap);
            TooltipHandler.TipRegion(row, item.defName);
            if (Widgets.ButtonInvisible(row) && item != selectedItem)
            {
                Select(item);
            }
        }

        Widgets.EndScrollView();
    }

    private void Select(ThingDef item)
    {
        selectedItem = item;
        materials = item.MadeFromStuff
            ? GenStuff.AllowedStuffsFor(item, checkAllowedInStuffGeneration: false)
                .OrderBy(material => material.label, StringComparer.CurrentCultureIgnoreCase)
                .ToArray()
            : [];
        ThingDef? defaultMaterial = item.MadeFromStuff ? GenStuff.DefaultStuffFor(item) : null;
        selectedMaterial = defaultMaterial is not null && materials.Contains(defaultMaterial)
            ? defaultMaterial
            : materials.FirstOrDefault();
    }

    private void DrawSpawnControls(Rect bounds)
    {
        ThingDef? item = selectedItem;
        Widgets.LabelEllipses(new Rect(0f, bounds.y, bounds.width, 24f),
            item is null ? "Select an item." : $"Selected: {item.LabelCap}");

        float y = bounds.y + 32f;
        Widgets.Label(new Rect(0f, y + 3f, 56f, 27f), "Amount");
        amount = Widgets.TextField(new Rect(60f, y, 65f, 30f), amount, 5);
        int maxQuantity = item is null ? 0 : ItemSpawn.MaxQuantity(item);
        bool validQuantity = int.TryParse(amount, out int quantity) && quantity >= 1 && quantity <= maxQuantity;

        float buttonX = bounds.width - 155f;
        ThingDef? material = selectedMaterial;
        if (materials.Length > 0 &&
            Widgets.ButtonText(new Rect(137f, y, buttonX - 149f, 30f), $"Material: {material?.LabelCap}"))
        {
            Find.WindowStack.Add(new FloatMenu(materials.Select(option =>
                new FloatMenuOption(option.LabelCap, () => selectedMaterial = option, option)).ToList()));
        }

        Map? map = ItemSpawn.CurrentTargetMap;
        string? blocked = item switch
        {
            null => null,
            _ when map is null => "Open a colony map to place items.",
            _ when !validQuantity => $"Enter an amount between 1 and {maxQuantity}.",
            { MadeFromStuff: true } when material is null => "This item has no compatible material.",
            _ => null
        };
        bool canSpawn = item is not null && blocked is null;
        if (Widgets.ButtonText(new Rect(buttonX, y, 155f, 30f), "Choose map cell", active: canSpawn) &&
            canSpawn && map is not null && item is not null)
        {
            Close();
            ItemSpawn.BeginTargeting(map, item, material, quantity);
        }

        if (blocked is not null || canSpawn)
        {
            Widgets.LabelEllipses(new Rect(0f, y + 38f, bounds.width, 24f),
                blocked ?? "Items will be placed on or near the selected cell.");
        }
    }

    private static string ActiveExpansions()
    {
        List<string> active = [];
        if (ModsConfig.RoyaltyActive) active.Add("Royalty");
        if (ModsConfig.IdeologyActive) active.Add("Ideology");
        if (ModsConfig.BiotechActive) active.Add("Biotech");
        if (ModsConfig.AnomalyActive) active.Add("Anomaly");
        if (ModsConfig.OdysseyActive) active.Add("Odyssey");
        return active.Count == 0 ? "None (base game)" : string.Join(", ", active);
    }
}
