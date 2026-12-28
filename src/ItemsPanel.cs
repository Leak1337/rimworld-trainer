using System.Globalization;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class ItemsPanel
{
    public const string SpawnHelp =
        "Pick an item and quantity or load a preset. Items appear on or near the selected map cell.";
    private const float RowHeight = 32f;
    private const float SplitWidth = 590f;

    internal static float MinimumHeight(float width) => width >= SplitWidth ? 375f : 404f;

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
    private string? feedback;

    public void Draw(Rect bounds, ActionControls controls, Action<Map, ThingDef, ThingDef?, int> beginPlacement)
    {
        bool split = bounds.width >= SplitWidth;
        const float gap = 12f;
        float detailHeight = split ? 248f : 214f;
        float detailWidth = split ? Math.Min(400f, bounds.width * 0.39f) : bounds.width;
        float listWidth = split ? bounds.width - detailWidth - gap : bounds.width;
        float listHeight = split ? bounds.height : bounds.height - detailHeight - gap;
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
            ? new(catalogBox.xMax + gap, bounds.y, detailWidth, detailHeight)
            : new(bounds.x, catalogBox.yMax + gap, detailWidth, detailHeight);
        DrawSpawnControls(details, controls, beginPlacement, split);
    }

    public void RecordPlacementResult(string result) => feedback = result;

    public void FinishPlacement() => feedback ??= "Placement canceled.";

    private void DrawCatalog(Rect viewport, ThingDef[] items)
    {
        if (items.Length == 0)
        {
            TrainerUi.TextAt(new Rect(viewport.x, viewport.y, viewport.width, 30f), "No matching items.", TrainerUi.TextMuted);
            return;
        }

        float rowWidth = TrainerUi.ScrollContentWidth(viewport, items.Length * RowHeight);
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
        feedback = null;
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
        float labelWidth = Math.Min(86f, content.width * 0.38f);
        TrainerUi.TextAt(new Rect(content.x, y, labelWidth, 29f), "Amount", TrainerUi.TextMuted);
        Rect amountField = new(content.x + labelWidth + 6f, y, 64f, 29f);
        string enteredAmount = TrainerUi.TextField(amountField, amount, 5);
        if (enteredAmount != amount)
        {
            amount = enteredAmount;
            feedback = null;
        }
        int maxQuantity = item is null ? 0 : ItemSpawn.MaxQuantity(item);
        bool validQuantity = int.TryParse(amount, out int quantity) && quantity >= 1 && quantity <= maxQuantity;

        ThingDef? material = selectedMaterial;
        Rect materialButton = vertical ? new(content.x, y + 37f, content.width, 29f) :
            new(amountField.xMax + 8f, y, content.xMax - amountField.xMax - 8f, 29f);
        if (materials.Length > 0 && TrainerUi.MenuButton(materialButton, material is null ? "Choose material" : material.LabelCap))
        {
            TrainerUi.OpenMenu(materials.Select(option =>
                new TrainerMenuOption(option.LabelCap, () =>
                {
                    selectedMaterial = option;
                    feedback = null;
                }, option)).ToList());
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
            feedback = null;
            beginPlacement(map, item, material, quantity);
            return;
        }

        if (blocked is not null)
        {
            controls.Highlight(ActionIds.SpawnItems, preview);
            TrainerUi.StatusLine(preview, blocked, warning: true, font: GameFont.Tiny);
        }
        else if (item is not null)
        {
            string itemName = ItemSpawn.ItemName(item, material);
            string text = $"Place {quantity} × {itemName} on or near the chosen cell.";
            TrainerUi.StatusLine(preview, text, font: GameFont.Tiny);
        }

        Rect resultRow = new(content.x, preview.yMax, content.width, 21f);
        Rect presetsRow = new(content.x, resultRow.yMax + 6f, content.width, 29f);
        DrawPresets(presetsRow, item, material, quantity, validQuantity);
        if (feedback is { } result)
        {
            TrainerUi.TextAt(resultRow, result, TrainerUi.Ink, GameFont.Tiny);
            TrainerUi.RegisterTooltip(resultRow, result);
        }
    }

    private void DrawPresets(Rect row, ThingDef? item, ThingDef? material, int quantity, bool validQuantity)
    {
        if (TrainerMod.Instance is not { } mod) return;
        float width = (row.width - TrainerUi.Gap) / 2f;
        Rect save = new(row.x, row.y, width, row.height);
        Rect open = new(row.xMax - width, row.y, width, row.height);
        bool duplicate = item is not null && validQuantity &&
            mod.ItemPresets.Any(preset => preset.Matches(item, material, quantity));
        bool canSave = item is not null && validQuantity && (!item.MadeFromStuff || material is not null) && !duplicate;
        TrainerUi.RegisterTooltip(save, duplicate ? "This selection is already saved." :
            "Save the selected item, material and amount for use in any colony.");
        TrainerUi.RegisterTooltip(open, "Load or remove a saved item preset.");
        if (TrainerUi.Button(save, "Save preset", canSave) && item is not null && mod.SaveItemPreset(item, material, quantity))
            feedback = "Item preset saved.";
        if (TrainerUi.MenuButton(open, "Presets", mod.ItemPresets.Count > 0))
            ShowPresets(mod, remove: false);
    }

    private void ShowPresets(TrainerMod mod, bool remove)
    {
        var options = new List<TrainerMenuOption>();
        foreach (ItemPreset preset in mod.ItemPresets)
        {
            bool available = preset.TryResolve(out ThingDef? item, out ThingDef? material);
            string label = preset.Label(item, material);
            if (remove)
                options.Add(new TrainerMenuOption($"Remove {label}", () =>
                {
                    if (mod.RemoveItemPreset(preset)) feedback = "Item preset removed.";
                }, destructive: true));
            else
                options.Add(available
                    ? new TrainerMenuOption(label, () => LoadPreset(preset))
                    : new TrainerMenuOption($"{label} (unavailable)", null));
        }
        if (!remove) options.Add(new TrainerMenuOption("Remove a preset…", () => ShowPresets(mod, remove: true)));
        TrainerUi.OpenMenu(options);
    }

    private bool LoadPreset(ItemPreset preset)
    {
        if (!preset.TryResolve(out ThingDef? item, out ThingDef? material)) return false;
        Select(item);
        selectedMaterial = material;
        amount = preset.Quantity.ToString(CultureInfo.CurrentCulture);
        return true;
    }
}
