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
    private string? placementResult;

    public void Draw(Rect bounds, ActionControls controls, Action<Map, ThingDef, ThingDef?, int> beginPlacement)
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
        float footerHeight = compact ? 164f : 126f;
        float footerTop = bounds.yMax - footerHeight;
        float catalogTop = bounds.y + 41f;
        DrawCatalog(new Rect(0f, catalogTop, width, Math.Max(0f, footerTop - catalogTop - 8f)), matches);
        DrawSpawnControls(new Rect(0f, footerTop, width, footerHeight), controls, beginPlacement, compact);
    }

    public void RecordPlacementResult(string result) => placementResult = result;

    public void FinishPlacement() => placementResult ??= "Placement canceled.";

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
        placementResult = null;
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

    private void DrawSpawnControls(Rect bounds, ActionControls controls,
        Action<Map, ThingDef, ThingDef?, int> beginPlacement, bool compact)
    {
        ThingDef? item = selectedItem;
        Rect selection = new(0f, bounds.y, bounds.width, 24f);
        TrainerUi.GroupHeading(selection, item is null ? "Choose an item" : $"Selected: {item.LabelCap}");

        float y = bounds.y + 32f;
        Widgets.Label(new Rect(0f, y + 3f, 56f, 27f), "Amount");
        Rect amountField = new(60f, y, 65f, 30f);
        string enteredAmount = Widgets.TextField(amountField, amount, 5);
        if (enteredAmount != amount)
        {
            amount = enteredAmount;
            placementResult = null;
        }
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
                new FloatMenuOption(option.LabelCap, () =>
                {
                    selectedMaterial = option;
                    placementResult = null;
                }, option)).ToList()));
        }

        Map? map = TrainerUi.CurrentMap;
        string? blocked = item switch
        {
            null => "Select an item from the catalog.",
            _ when map is null => "Open a colony map to place items.",
            _ when Find.Targeter.IsTargeting => "Finish or cancel the current map targeting first.",
            _ when !validQuantity => $"Enter an amount between 1 and {maxQuantity}.",
            { MadeFromStuff: true } when material is null => "This item has no compatible material.",
            _ => null
        };
        bool canSpawn = blocked is null;
        Rect placement = new(buttonX, buttonY, buttonWidth, 30f);
        Rect preview = new(0f, buttonY + 36f, bounds.width, 24f);
        if (controls.Button(ActionIds.SpawnItems, placement, "Choose map cell", SpawnHelp, canSpawn) &&
            map is not null && item is not null)
        {
            placementResult = null;
            beginPlacement(map, item, material, quantity);
            return;
        }

        if (blocked is not null)
        {
            controls.Highlight(ActionIds.SpawnItems, preview);
            TrainerUi.Label(preview, blocked, TrainerUi.TextWarning);
        }
        else if (item is not null)
        {
            string itemName = ItemSpawn.ItemName(item, material);
            TrainerUi.LabelMuted(preview, $"Place {quantity} × {itemName} on or near the chosen cell.");
        }

        if (placementResult is { } result)
        {
            Rect resultRow = new(0f, preview.yMax + 2f, bounds.width, 24f);
            TrainerUi.Label(resultRow, result, Color.white);
            TrainerUi.RegisterTooltip(resultRow, result);
        }
    }
}
