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
        bool split = bounds.width >= 590f;
        const float gap = 12f;
        float detailWidth = split ? Math.Min(292f, bounds.width * 0.39f) : bounds.width;
        float listWidth = split ? bounds.width - detailWidth - gap : bounds.width;
        float listHeight = split ? bounds.height : bounds.height - 185f - gap;
        Rect catalogBox = new(bounds.x, bounds.y, listWidth, listHeight);
        TrainerUi.DrawCard(catalogBox);
        Rect searchField = new(catalogBox.x + 12f, catalogBox.y + 32f, catalogBox.width - 24f, 30f);
        TrainerUi.TextAt(new Rect(searchField.x, catalogBox.y + 5f, searchField.width, 22f), "Search items", TrainerUi.Ink);
        string query = TrainerUi.TextField(searchField, search, 100);
        if (matches is null || query != search)
        {
            search = query;
            string term = query.Trim();
            matches = term.Length == 0 ? catalog : catalog.Where(item =>
                item.label?.Contains(term, StringComparison.CurrentCultureIgnoreCase) == true ||
                item.defName.Contains(term, StringComparison.OrdinalIgnoreCase)).ToArray();
            scrollPosition = Vector2.zero;
        }

        Rect tableHeader = new(searchField.x, searchField.yMax + 6f, searchField.width, 24f);
        TrainerUi.TextAt(tableHeader, $"{matches.Length:N0} {(matches.Length == 1 ? "item" : "items")}",
            TrainerUi.TextMuted, GameFont.Tiny);
        TrainerUi.Rule(tableHeader.x, tableHeader.yMax, tableHeader.width);
        float listTop = tableHeader.yMax + 5f;
        DrawCatalog(new Rect(searchField.x, listTop, searchField.width,
            Math.Max(0f, catalogBox.yMax - listTop - 10f)), matches);

        Rect details = split
            ? new(catalogBox.xMax + gap, bounds.y, detailWidth, 224f)
            : new(bounds.x, catalogBox.yMax + gap, detailWidth, 185f);
        DrawSpawnControls(details, controls, beginPlacement, split);
    }

    public void RecordPlacementResult(string result) => placementResult = result;

    public void FinishPlacement() => placementResult ??= "Placement canceled.";

    private void DrawCatalog(Rect viewport, ThingDef[] items)
    {
        if (items.Length == 0)
        {
            TrainerUi.TextAt(new Rect(viewport.x, viewport.y, viewport.width, 30f), "No matching items.", TrainerUi.TextMuted);
            return;
        }

        float rowWidth = viewport.width - (items.Length * RowHeight > viewport.height ? 18f : 0f);
        Widgets.BeginScrollView(viewport, ref scrollPosition, new Rect(0f, 0f, rowWidth, items.Length * RowHeight));
        int first = Math.Max(0, (int)(scrollPosition.y / RowHeight));
        int end = Math.Min(items.Length, first + (int)Math.Ceiling(viewport.height / RowHeight) + 1);
        for (int index = first; index < end; index++)
        {
            ThingDef item = items[index];
            Rect row = new(0f, index * RowHeight, rowWidth, RowHeight);
            TrainerUi.DrawRow(row, index, selected: item == selectedItem, interactive: true);
            Widgets.ThingIcon(new Rect(9f, row.y + 3f, 26f, 26f), item);
            TrainerUi.TextAt(new Rect(44f, row.y, row.width - 52f, row.height), item.LabelCap,
                item == selectedItem ? TrainerUi.Accent : TrainerUi.Ink);
            TrainerUi.RegisterTooltip(row, item.defName);
            if (Widgets.ButtonInvisible(row) && item != selectedItem)
            {
                Select(item);
            }
        }

        TrainerUi.EndScrollView(viewport, scrollPosition, items.Length * RowHeight);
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
        Action<Map, ThingDef, ThingDef?, int> beginPlacement, bool vertical)
    {
        ThingDef? item = selectedItem;
        TrainerUi.DrawCard(bounds);
        Rect content = bounds.ContractedBy(12f);
        Rect selection = new(content.x, content.y, content.width, 25f);
        TrainerUi.GroupHeading(selection, item is null ? "Placement" : (string)item.LabelCap);

        float y = content.y + 34f;
        TrainerUi.TextAt(new Rect(content.x, y, 58f, 29f), "Amount", TrainerUi.TextMuted);
        Rect amountField = new(content.x + 63f, y, 64f, 29f);
        string enteredAmount = TrainerUi.TextField(amountField, amount, 5);
        if (enteredAmount != amount)
        {
            amount = enteredAmount;
            placementResult = null;
        }
        int maxQuantity = item is null ? 0 : ItemSpawn.MaxQuantity(item);
        bool validQuantity = int.TryParse(amount, out int quantity) && quantity >= 1 && quantity <= maxQuantity;

        ThingDef? material = selectedMaterial;
        Rect materialButton = vertical ? new(content.x, y + 37f, content.width, 29f) :
            new(amountField.xMax + 8f, y, content.xMax - amountField.xMax - 8f, 29f);
        if (materials.Length > 0 && TrainerUi.Button(materialButton, material is null ? "Choose material" : $"{material.LabelCap}  ▾"))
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
        Rect placement = new(content.x, y + (vertical ? 74f : 37f), content.width, 31f);
        Rect preview = new(content.x, placement.yMax + 7f, content.width, 21f);
        if (controls.Button(ActionIds.SpawnItems, placement, "Choose map cell", SpawnHelp, canSpawn, primary: true) &&
            map is not null && item is not null)
        {
            placementResult = null;
            beginPlacement(map, item, material, quantity);
            return;
        }

        if (blocked is not null)
        {
            controls.Highlight(ActionIds.SpawnItems, preview);
            TrainerUi.TextAt(preview, blocked, TrainerUi.TextWarning, GameFont.Tiny);
            TrainerUi.RegisterTooltip(preview, blocked);
        }
        else if (item is not null)
        {
            string itemName = ItemSpawn.ItemName(item, material);
            string text = $"Place {quantity} × {itemName} on or near the chosen cell.";
            TrainerUi.TextAt(preview, text, TrainerUi.TextMuted, GameFont.Tiny);
            TrainerUi.RegisterTooltip(preview, text);
        }

        if (placementResult is { } result)
        {
            Rect resultRow = new(content.x, preview.yMax, content.width, 21f);
            TrainerUi.TextAt(resultRow, result, TrainerUi.Ink, GameFont.Tiny);
            TrainerUi.RegisterTooltip(resultRow, result);
        }
    }
}
