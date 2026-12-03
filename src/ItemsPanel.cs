using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class ItemsPanel
{
    public const string SpawnHelp =
        "Pick an item and quantity, then click a cell on the current map. Items appear on or near that cell.";
    private const float RowHeight = 32f;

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

    public void Draw(Rect bounds, Action close)
    {
        float width = bounds.width;
        Widgets.Label(new Rect(0f, bounds.y + 2f, 58f, 28f), "Search");
        Rect searchField = new(64f, bounds.y, width - 64f, 30f);
        string query = Widgets.TextField(searchField, search, 100);
        TooltipHandler.TipRegion(searchField, "Filter items by their display name or internal definition ID.");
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
        DrawSpawnControls(new Rect(0f, footerTop, width, 98f), close);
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

    private void DrawSpawnControls(Rect bounds, Action close)
    {
        ThingDef? item = selectedItem;
        Widgets.LabelEllipses(new Rect(0f, bounds.y, bounds.width, 24f),
            item is null ? "Select an item." : $"Selected: {item.LabelCap}");

        float y = bounds.y + 32f;
        Widgets.Label(new Rect(0f, y + 3f, 56f, 27f), "Amount");
        Rect amountField = new(60f, y, 65f, 30f);
        amount = Widgets.TextField(amountField, amount, 5);
        TooltipHandler.TipRegion(amountField, "Enter the total number of items to place.");
        int maxQuantity = item is null ? 0 : ItemSpawn.MaxQuantity(item);
        bool validQuantity = int.TryParse(amount, out int quantity) && quantity >= 1 && quantity <= maxQuantity;

        float buttonX = bounds.width - 155f;
        ThingDef? material = selectedMaterial;
        if (materials.Length > 0 &&
            TrainerUi.ActionButton(new Rect(137f, y, buttonX - 149f, 30f), $"Material: {material?.LabelCap}",
                "Choose a compatible material for the selected item."))
        {
            Find.WindowStack.Add(new FloatMenu(materials.Select(option =>
                new FloatMenuOption(option.LabelCap, () => selectedMaterial = option, option)).ToList()));
        }

        Map? map = TrainerUi.CurrentMap;
        string? blocked = item switch
        {
            null => null,
            _ when map is null => "Open a colony map to place items.",
            _ when !validQuantity => $"Enter an amount between 1 and {maxQuantity}.",
            { MadeFromStuff: true } when material is null => "This item has no compatible material.",
            _ => null
        };
        bool canSpawn = item is not null && blocked is null;
        if (TrainerUi.ActionButton(new Rect(buttonX, y, 155f, 30f), "Choose map cell", SpawnHelp, canSpawn) &&
            map is not null && item is not null)
        {
            close();
            ItemSpawn.BeginTargeting(map, item, material, quantity);
        }

        if (blocked is not null || canSpawn)
        {
            Widgets.LabelEllipses(new Rect(0f, y + 38f, bounds.width, 24f),
                blocked ?? "Items will be placed on or near the selected cell.");
        }
    }
}
