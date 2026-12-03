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

    public void Draw(Rect bounds, ActionControls controls, Action close)
    {
        float width = bounds.width;
        Widgets.Label(new Rect(0f, bounds.y + 2f, 58f, 28f), "Search");
        Rect searchField = new(64f, bounds.y, width - 64f, 30f);
        string query = Widgets.TextField(searchField, search, 100);
        if (matches is null || query != search)
        {
            search = query;
            string term = query.Trim();
            matches = term.Length == 0 ? catalog : catalog.Where(item =>
                item.label?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true ||
                item.defName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
            scrollPosition = Vector2.zero;
        }

        bool compact = width < 430f;
        float footerHeight = compact ? 136f : 98f;
        float footerTop = bounds.yMax - footerHeight;
        float catalogTop = bounds.y + 41f;
        DrawCatalog(new Rect(0f, catalogTop, width, Math.Max(0f, footerTop - catalogTop - 8f)), matches);
        DrawSpawnControls(new Rect(0f, footerTop, width, footerHeight), controls, close, compact);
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
                Widgets.DrawBoxSolid(row, TrainerUi.AccentSurface);
            }

            else if (Mouse.IsOver(row)) Widgets.DrawBoxSolid(row, TrainerUi.Raised);
            Widgets.ThingIcon(new Rect(4f, row.y + 3f, 26f, 26f), item);
            Widgets.LabelEllipses(new Rect(38f, row.y + 3f, row.width - 42f, 26f), item.LabelCap);
            TrainerUi.RegisterTooltip(row, item.defName);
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

    private void DrawSpawnControls(Rect bounds, ActionControls controls, Action close, bool compact)
    {
        ThingDef? item = selectedItem;
        Widgets.LabelEllipses(new Rect(0f, bounds.y, bounds.width, 24f),
            item is null ? "Select an item." : $"Selected: {item.LabelCap}");

        float y = bounds.y + 32f;
        Widgets.Label(new Rect(0f, y + 3f, 56f, 27f), "Amount");
        Rect amountField = new(60f, y, 65f, 30f);
        amount = Widgets.TextField(amountField, amount, 5);
        int maxQuantity = item is null ? 0 : ItemSpawn.MaxQuantity(item);
        bool validQuantity = int.TryParse(amount, out int quantity) && quantity >= 1 && quantity <= maxQuantity;

        float buttonWidth = compact ? bounds.width : 155f;
        float buttonX = bounds.width - buttonWidth;
        float buttonY = compact ? y + 38f : y;
        float materialRight = compact ? bounds.width : buttonX - 12f;
        ThingDef? material = selectedMaterial;
        if (materials.Length > 0 &&
            TrainerUi.Button(new Rect(137f, y, Math.Max(0f, materialRight - 137f), 30f), $"Material: {material?.LabelCap}"))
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
        if (controls.Button(ActionIds.SpawnItems, new Rect(buttonX, buttonY, buttonWidth, 30f), "Choose map cell", SpawnHelp, canSpawn) &&
            map is not null && item is not null)
        {
            close();
            ItemSpawn.BeginTargeting(map, item, material, quantity);
        }

        if (blocked is not null || canSpawn)
        {
            string itemName = item is null ? "" : material is null ? item.LabelCap : $"{material.LabelCap} {item.label}";
            Widgets.LabelEllipses(new Rect(0f, buttonY + 38f, bounds.width, 24f),
                blocked ?? $"Place {quantity} × {itemName} on or near the selected cell.");
        }
    }
}
