using System.Text.Json;
using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class PawnEditorWindow(Map map, Pawn? initial) : Window(TrainerUi.WindowDrawing)
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static PawnProfileTemplate? copied;
    private readonly List<Pawn> selected = initial is null ? [] : [initial];
    private readonly Map map = map;
    private PawnField[] fields = [];
    private Pawn? fieldPawn;
    private string group = "Identity";
    private string? key;
    private string query = "";
    private string draft = "";
    private bool typed;
    private bool live;
    private Vector2 rowScroll;
    private Vector2 rosterScroll;
    private string result = "";
    private float refreshAfter;

    public override Vector2 InitialSize => new(Math.Min(1060, UI.screenWidth), Math.Min(750, UI.screenHeight));

    public override void PreOpen()
    {
        base.PreOpen();
        forcePause = true;
        absorbInputAroundWindow = true;
        doCloseX = true;
    }

    public override void DoWindowContents(Rect bounds)
    {
        if (TrainerUi.CurrentMap != map || PawnProfiles.CurrentProfiles is not { } profiles)
        {
            Close();
            return;
        }

        Pawn[] roster = map.mapPawns.FreeColonistsSpawned.Where(pawn => ColonistActions.IsAvailable(pawn, map))
            .OrderBy(pawn => pawn.LabelShort, StringComparer.CurrentCultureIgnoreCase).ToArray();
        selected.RemoveAll(pawn => !roster.Contains(pawn));
        float rosterWidth = Math.Min(195f, bounds.width * 0.30f);
        DrawRoster(new Rect(bounds.x, bounds.y, rosterWidth, bounds.height), roster);
        float bodyX = bounds.x + rosterWidth + 14f;
        Rect body = new(bodyX, bounds.y, bounds.xMax - bodyX, bounds.height);
        Pawn? pawn = selected.FirstOrDefault();
        TrainerUi.TextAt(new Rect(body.x, body.y, body.width - 156f, 30f), "Colonist editor", TrainerUi.Ink, GameFont.Medium);
        Rect liveToggle = new(body.xMax - 141f, body.y, 108f, 27f);
        if (TrainerUi.Button(liveToggle, live ? "Live updates" : "Paused", primary: live))
        {
            live = !live;
            forcePause = !live;
            absorbInputAroundWindow = !live;
        }
        TrainerUi.RegisterTooltip(liveToggle, "Toggle live updates while the game runs.");
        string target = pawn is null ? "Choose a colonist from the roster" : selected.Count == 1
            ? pawn.LabelShortCap : $"{selected.Count} selected · Previewing {pawn.LabelShortCap}";
        TrainerUi.TextAt(new Rect(body.x, 32f, body.width, 22f), target, TrainerUi.TextMuted);
        bool compact = bounds.height < 500f;
        DrawToolbar(body, profiles, compact);
        if (pawn is null) return;

        if (fieldPawn != pawn || Time.realtimeSinceStartup > refreshAfter)
        {
            fieldPawn = pawn;
            fields = PawnFields.For(pawn).ToArray();
            refreshAfter = Time.realtimeSinceStartup + 1.5f;
        }
        DrawFields(body, pawn, profiles, compact);
    }

    private void DrawRoster(Rect bounds, Pawn[] roster)
    {
        TrainerUi.DrawCard(bounds);
        Rect area = bounds.ContractedBy(9f);
        TrainerUi.GroupHeading(new Rect(area.x, area.y, area.width, 27f), $"Colonists ({selected.Count})");
        float width = (area.width - 4f) / 2f;
        if (TrainerUi.Button(new Rect(area.x, area.y + 35f, width, 28f), "Select all", roster.Length > 0))
        {
            selected.Clear();
            selected.AddRange(roster);
            SelectField(null);
        }
        if (TrainerUi.Button(new Rect(area.x + width + 4f, area.y + 35f, width, 28f), "Clear", selected.Count > 0))
        {
            selected.Clear();
            SelectField(null);
        }

        Rect viewport = new(area.x, area.y + 73f, area.width, area.height - 73f);
        float contentHeight = roster.Length * 32f;
        float contentWidth = viewport.width - (contentHeight > viewport.height ? 18f : 0f);
        rosterScroll.y = Mathf.Clamp(rosterScroll.y, 0f, Math.Max(0f, contentHeight - viewport.height));
        Widgets.BeginScrollView(viewport, ref rosterScroll, new Rect(0f, 0f, contentWidth, contentHeight));
        int first = Math.Max(0, (int)(rosterScroll.y / 32f));
        int end = Math.Min(roster.Length, first + (int)(viewport.height / 32f) + 2);
        for (int i = first; i < end; i++)
        {
            Pawn pawn = roster[i];
            bool marked = selected.Contains(pawn);
            Rect row = new(0f, i * 32f, contentWidth, 30f);
            TrainerUi.DrawRow(row, i, selected: marked, interactive: true);
            Widgets.ThingIcon(new Rect(row.x + 7f, row.y + 4f, 22f, 22f), pawn);
            TrainerUi.TextAt(new Rect(row.x + 35f, row.y, row.width - 40f, row.height), pawn.LabelShortCap,
                marked ? TrainerUi.Accent : TrainerUi.Ink);
            TrainerUi.RegisterTooltip(row, pawn.LabelShortCap);
            if (!Widgets.ButtonInvisible(row)) continue;
            if (marked) selected.Remove(pawn);
            else selected.Add(pawn);
            SelectField(null);
        }
        TrainerUi.EndScrollView(viewport, rosterScroll, contentHeight);
    }

    private void DrawToolbar(Rect body, PawnProfiles profiles, bool compact)
    {
        Rect toolbar = new(body.x, compact ? 54f : 59f, body.width, compact ? 61f : 77f);
        TrainerUi.DrawCard(toolbar);
        float width = (toolbar.width - 32f) / 4f;
        Rect Button(int index, int row) => new(toolbar.x + 7f + index * (width + 6f),
            toolbar.y + (compact ? 5f + row * 26f : 7f + row * 34f), width, compact ? 24f : 29f);
        Pawn? pawn = selected.FirstOrDefault();
        if (TrainerUi.Button(Button(0, 0), "Copy", pawn is not null) && pawn is not null)
        {
            copied = profiles.Capture(pawn);
            result = $"Copied {pawn.LabelShortCap}'s editable fields.";
        }
        if (TrainerUi.Button(Button(1, 0), "Paste", copied is not null && pawn is not null) && copied is { } template)
            ApplyTemplate(profiles, template);
        if (TrainerUi.Button(Button(2, 0), "Templates / JSON"))
            Menu([
                ("Save template to file", pawn is null ? null : () => Export(profiles.Capture(pawn), true)),
                ("Import template from file", pawn is null ? null : () => Import(profiles, true)),
                ("Copy JSON to clipboard", pawn is null ? null : () => Export(profiles.Capture(pawn), false)),
                ("Import JSON from clipboard", pawn is null ? null : () => Import(profiles, false))
            ]);
        if (TrainerUi.Button(Button(3, 0), "Spawn colonist", primary: true))
        {
            Find.WindowStack.Add(new PawnSpawnerWindow(map, pawn, ChooseSpawned));
        }

        if (TrainerUi.Button(Button(0, 1), "Undo", profiles.CanUndo)) ReportCount(profiles.Undo(), "Undid");
        if (TrainerUi.Button(Button(1, 1), "Redo", profiles.CanRedo)) ReportCount(profiles.Redo(), "Redid");
        if (TrainerUi.Button(Button(2, 1), "Reset profile", pawn is not null))
        {
            Pawn[] targets = selected.ToArray();
            TrainerUi.ConfirmChange($"Reset tracked edits and rules for {targets.Length} colonist(s)?",
                () => ReportCount(profiles.Reset(targets), "Reset"));
        }
        if (TrainerUi.Button(Button(3, 1), "Duplicate", pawn is not null) && pawn is not null)
        {
            Pawn source = pawn;
            void ConfirmDuplicate(bool includeRelationships)
            {
                string relationships = includeRelationships
                    ? " Also add their recorded relationships to the clone through RimWorld's relation system. This can affect related pawns."
                    : " Copy their parent relationships.";
                TrainerUi.ConfirmChange($"Duplicate {source.LabelShortCap}'s profile, genes, supported health conditions, and equipment?{relationships}",
                    () =>
                    {
                        if (PawnDuplicate.Create(map, source, profiles, includeRelationships) is { } clone)
                            ChooseSpawned(clone);
                    });
            }

            Menu([
                ("Duplicate with parents", () => ConfirmDuplicate(false)),
                ("Duplicate with all direct relationships", () => ConfirmDuplicate(true))
            ]);
        }
    }

    private void ChooseSpawned(Pawn pawn)
    {
        selected.Clear();
        selected.Add(pawn);
        SelectField(null);
        result = $"{pawn.LabelShortCap} joined the colony.";
    }

    private void DrawFields(Rect body, Pawn pawn, PawnProfiles profiles, bool compact)
    {
        float x = body.x;
        string[] groups = fields.Select(field => field.Group).Concat(PawnExtraActions.Groups)
            .Distinct(StringComparer.Ordinal).ToArray();
        if (!groups.Contains(group)) group = "Identity";
        float filtersY = compact ? 123f : 146f;
        float categoryWidth = Math.Min(158f, body.width * 0.34f);
        if (TrainerUi.Button(new Rect(x, filtersY, categoryWidth, 29f), $"{group}  ▾"))
            Menu(groups.Select<string, (string Label, Action? Action)>(name => (name, () => { group = name; query = ""; rowScroll = Vector2.zero; SelectField(null); })));
        var tools = PawnExtraActions.For(group, map, pawn, selected.ToArray(), message => result = message).ToArray();
        float toolsWidth = tools.Length > 0 ? Math.Min(126f, body.width * 0.25f) : 0f;
        float searchX = x + categoryWidth + 8f;
        float searchWidth = body.xMax - searchX - (toolsWidth > 0f ? toolsWidth + 8f : 0f);
        Rect search = new(searchX, filtersY, searchWidth, 29f);
        string filter = TrainerUi.TextField(search, query, 80);
        TrainerUi.RegisterTooltip(search, "Filter fields by name or internal ID.");
        if (filter != query)
        {
            query = filter;
            rowScroll = Vector2.zero;
        }

        if (tools.Length > 0 && TrainerUi.Button(new Rect(body.xMax - toolsWidth, filtersY, toolsWidth, 29f), "Actions  ▾"))
            Menu(tools);

        PawnField[] visible = fields.Where(field => field.Group == group && field.Key != PawnAutomation.Key &&
            (field.Label.Contains(query, StringComparison.OrdinalIgnoreCase) || field.Key.Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
        PawnField? current = visible.FirstOrDefault(field => field.Key == key);
        float top = filtersY + 69f;
        DrawFieldColumns(new Rect(x, top - 32f, body.width, 28f), "Field", "Current value", heading: true);
        TrainerUi.Rule(x, top - 4f, body.width);
        float bottom = current is null ? 36f : 113f;
        Rect viewport = new(x, top, body.width, Math.Max(0f, body.height - top - bottom));
        DrawFieldList(viewport, visible, pawn, profiles);
        if (current is not null)
            DrawFieldEditor(new Rect(x, body.height - bottom + 7f, body.width, 68f), current, pawn, profiles);
        TrainerUi.TextAt(new Rect(x, body.height - 30f, body.width, 26f), result, TrainerUi.TextMuted);
    }

    private void DrawFieldList(Rect viewport, PawnField[] visible, Pawn pawn, PawnProfiles profiles)
    {
        const float row = 33f;
        float height = visible.Length * row;
        float width = viewport.width - (height > viewport.height ? 18f : 0f);
        if (visible.Length == 0)
        {
            TrainerUi.TextAt(new Rect(viewport.x + 8f, viewport.y, viewport.width - 16f, 33f),
                query.Length > 0 ? "No fields match your search." : "This category uses the Actions menu.", TrainerUi.TextMuted);
            return;
        }
        rowScroll.y = Mathf.Clamp(rowScroll.y, 0f, Math.Max(0f, height - viewport.height));
        Widgets.BeginScrollView(viewport, ref rowScroll, new Rect(0f, 0f, width, height));
        int start = Math.Clamp((int)(rowScroll.y / row), 0, visible.Length);
        int end = Math.Min(visible.Length, start + (int)(viewport.height / row) + 2);
        for (int i = start; i < end; i++)
        {
            PawnField field = visible[i];
            PawnProfileEntry? entry = profiles.Entry(pawn, field.Key);
            Rect r = new(0f, i * row, width, row - 3f);
            string value = Display(field, field.Read(pawn));
            TrainerUi.DrawRow(r, i, selected: field.Key == key, interactive: field.Writable);
            DrawFieldColumns(r, field.Label, value, entry?.Locked == true, field.Writable);
            if (field.Writable && Widgets.ButtonInvisible(r)) SelectField(field);
            TrainerUi.RegisterTooltip(r, entry is null ? $"{field.Label} · {value}" :
                $"{field.Label} · {value}\nOriginal: {Display(field, entry.Original)}");
        }
        TrainerUi.EndScrollView(viewport, rowScroll, height);
    }

    private static void DrawFieldColumns(Rect row, string label, string value, bool locked = false,
        bool writable = true, bool heading = false)
    {
        float divider = row.x + row.width * 0.43f;
        float state = locked ? 55f : 0f;
        GameFont font = heading ? GameFont.Tiny : GameFont.Small;
        TrainerUi.TextAt(new Rect(row.x + 9f, row.y, divider - row.x - 16f, row.height), label,
            heading ? TrainerUi.TextMuted : TrainerUi.Ink, font);
        TrainerUi.TextAt(new Rect(divider, row.y, row.xMax - divider - state - 9f, row.height), value,
            writable ? TrainerUi.TextMuted : TrainerUi.TextDisabled, font);
        if (locked)
            TrainerUi.TextAt(new Rect(row.xMax - state, row.y, state - 8f, row.height), "Locked", TrainerUi.TextWarning,
                GameFont.Tiny, TextAnchor.MiddleRight);
    }

    private void DrawFieldEditor(Rect area, PawnField field, Pawn pawn, PawnProfiles profiles)
    {
        PawnProfileEntry? entry = profiles.Entry(pawn, field.Key);
        string live = field.Read(pawn);
        string original = entry is null ? "—" : Display(field, entry.Original);
        TrainerUi.DrawCard(area);
        area = area.ContractedBy(8f);
        TrainerUi.TextAt(new Rect(area.x, area.y, area.width, 22f),
            $"{field.Label} · Current: {Display(field, live)} · Original: {original}", TrainerUi.TextMuted, GameFont.Tiny);
        float y = area.y + 23f;
        const float action = 79f;
        bool choices = field.Choices is { Count: > 0 };
        float width = area.width - (field.Lockable ? 2f : 1f) * (action + 5f) - (choices ? 87f : 0f);
        string value = typed ? draft : live;
        string next = TrainerUi.TextField(new Rect(area.x, y, width, 29f), value, 4000);
        if (next != value) { draft = next; typed = true; }
        if (choices && TrainerUi.Button(new Rect(area.x + width + 5f, y, 77f, 29f), "Browse"))
        {
            Find.WindowStack.Add(new PawnOptionWindow(field.Label, field.Choices!, picked =>
            {
                if (field.Key == "story.traits")
                {
                    var traits = value.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
                    if (!traits.Remove(picked)) traits.Add(picked);
                    draft = string.Join(",", traits);
                }
                else draft = picked;
                typed = true;
            }));
        }
        bool valid = field.Normalize(next) is not null;
        float applyX = area.xMax - action - (field.Lockable ? action + 5f : 0f);
        if (TrainerUi.Button(new Rect(applyX, y, action, 29f), "Apply", valid, true))
            ReportCount(profiles.Apply(selected.ToArray(), field.Key, next, locked: entry?.Locked == true), "Updated");
        if (field.Lockable && TrainerUi.Button(new Rect(area.xMax - action, y, action, 29f),
                entry?.Locked == true ? "Unlock" : "Lock", valid))
            ReportCount(profiles.Apply(selected.ToArray(), field.Key, next, locked: entry?.Locked != true), "Updated");
    }

    private static string Display(PawnField field, string value) =>
        field.Choices?.FirstOrDefault(choice => choice.Value == value)?.Label ?? (value.Length == 0 ? "—" : value);

    private void SelectField(PawnField? field)
    {
        key = field?.Key;
        typed = false;
        draft = "";
        GUI.FocusControl(null);
    }

    private void ReportCount(int count, string operation)
    {
        result = count == 0 ? "No compatible values changed." : $"{operation} {count} value(s).";
        if (count > 0) DashboardSession.Record(result);
        typed = false;
        refreshAfter = 0f;
    }

    private void ApplyTemplate(PawnProfiles profiles, PawnProfileTemplate template)
    {
        Pawn[] targets = selected.ToArray();
        TrainerUi.ConfirmChange($"Apply compatible profile fields to {targets.Length} colonist(s)?",
            () => ReportCount(profiles.Paste(targets, template), "Applied"));
    }

    private static string TemplateDirectory => Path.Combine(GenFilePaths.SaveDataFolderPath, "TrainerProfiles");
    private void Export(PawnProfileTemplate template, bool file)
    {
        try
        {
            string json = JsonSerializer.Serialize(template, JsonOptions);
            if (file)
            {
                Directory.CreateDirectory(TemplateDirectory);
                string name = $"Colonist-{DateTime.Now:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.json";
                File.WriteAllText(Path.Combine(TemplateDirectory, name), json);
                result = $"Saved {name} in TrainerProfiles.";
            }
            else
            {
                GUIUtility.systemCopyBuffer = json;
                result = "Copied profile JSON.";
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            result = $"Export failed: {exception.Message}";
        }
    }

    private void Import(PawnProfiles profiles, bool file)
    {
        if (!file)
        {
            ReadTemplate(profiles, () => GUIUtility.systemCopyBuffer);
            return;
        }

        try
        {
            string[] paths = Directory.Exists(TemplateDirectory)
                ? Directory.GetFiles(TemplateDirectory, "*.json").OrderDescending().ToArray() : [];
            if (paths.Length == 0) { result = "No JSON files found in TrainerProfiles."; return; }
            Find.WindowStack.Add(new PawnOptionWindow("Import template",
                paths.Select(path => new PawnChoice(path, Path.GetFileName(path))).ToArray(),
                path => ReadTemplate(profiles, () => new FileInfo(path).Length <= 1_000_000 ? File.ReadAllText(path) : "")));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            result = $"Import failed: {exception.Message}";
        }
    }

    private void ReadTemplate(PawnProfiles profiles, Func<string> read)
    {
        try
        {
            string json = read();
            if (json.Length is > 0 and <= 1_000_000 &&
                JsonSerializer.Deserialize<PawnProfileTemplate>(json) is { Version: 1, Values: { Count: > 0 } } template)
            {
                ApplyTemplate(profiles, template);
                return;
            }
            result = "Choose a version 1 profile under 1 MB.";
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            result = $"Import failed: {exception.Message}";
        }
    }

    internal static void Menu(IEnumerable<(string Label, Action? Action)> entries) =>
        Find.WindowStack.Add(new FloatMenu(entries.Select(entry => new FloatMenuOption(entry.Label, entry.Action)).ToList()));
}

internal sealed class PawnOptionWindow(string title, IReadOnlyList<PawnChoice> choices, Action<string> select) : Window(TrainerUi.WindowDrawing)
{
    private string search = "";
    private Vector2 scroll;
    public override Vector2 InitialSize => new(Math.Min(590, UI.screenWidth), Math.Min(530, UI.screenHeight));

    public override void PreOpen()
    {
        base.PreOpen();
        doCloseX = true;
        absorbInputAroundWindow = true;
        forcePause = true;
    }

    public override void DoWindowContents(Rect bounds)
    {
        TrainerUi.GroupHeading(new Rect(0f, 0f, bounds.width - 30f, 26f), title);
        string query = TrainerUi.TextField(new Rect(0f, 35f, bounds.width, 29f), search, 100);
        if (query != search) { search = query; scroll = Vector2.zero; }
        PawnChoice[] matches = choices.Where(choice => choice.Label.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                choice.Value.Contains(search, StringComparison.OrdinalIgnoreCase))
            .OrderBy(choice => choice.Label, StringComparer.CurrentCultureIgnoreCase).ToArray();
        Rect viewport = new(0f, 72f, bounds.width, bounds.height - 72f);
        if (matches.Length == 0)
        {
            TrainerUi.TextAt(new Rect(viewport.x, viewport.y, viewport.width, 30f), "No matching options.", TrainerUi.TextMuted);
            return;
        }
        float height = matches.Length * 31f;
        float width = viewport.width - (height > viewport.height ? 18f : 0f);
        Widgets.BeginScrollView(viewport, ref scroll, new Rect(0f, 0f, width, height));
        int start = Math.Clamp((int)(scroll.y / 31f), 0, matches.Length);
        int end = Math.Min(matches.Length, start + (int)(viewport.height / 31f) + 2);
        for (int i = start; i < end; i++)
        {
            PawnChoice match = matches[i];
            Rect row = new(0f, i * 31f, width, 29f);
            TrainerUi.DrawRow(row, i, interactive: true);
            TrainerUi.TextAt(new Rect(row.x + 9f, row.y, row.width - 17f, row.height), match.Label, TrainerUi.Ink);
            TrainerUi.RegisterTooltip(row, match.Label);
            if (!Widgets.ButtonInvisible(row)) continue;
            Close();
            select(match.Value);
            break;
        }
        TrainerUi.EndScrollView(viewport, scroll, height);
    }
}

internal sealed class PawnSpawnerWindow(Map map, Pawn? anchor, Action<Pawn> spawned) : Window(TrainerUi.WindowDrawing)
{
    private string age = "";
    private string minimum = "0";
    private Gender? gender;
    public override Vector2 InitialSize => new(455f, 233f);

    public override void PreOpen()
    {
        base.PreOpen();
        forcePause = true;
        doCloseX = true;
        absorbInputAroundWindow = true;
    }

    public override void DoWindowContents(Rect bounds)
    {
        TrainerUi.GroupHeading(new Rect(0f, 0f, bounds.width - 28f, 28f), "Generate a colonist");
        TrainerUi.TextAt(new Rect(0f, 38f, 203f, 30f), "Biological age (blank for random)", TrainerUi.TextMuted);
        age = TrainerUi.TextField(new Rect(207f, 38f, bounds.width - 207f, 29f), age, 3);
        TrainerUi.TextAt(new Rect(0f, 73f, 203f, 30f), "Minimum enabled skill level", TrainerUi.TextMuted);
        minimum = TrainerUi.TextField(new Rect(207f, 73f, bounds.width - 207f, 29f), minimum, 2);
        if (TrainerUi.Button(new Rect(0f, 108f, bounds.width, 30f), $"Gender: {gender?.ToString() ?? "Random"}"))
            PawnEditorWindow.Menu([
                ("Random", () => gender = null), ("Male", () => gender = Gender.Male), ("Female", () => gender = Gender.Female)
            ]);
        bool valid = age.Length == 0 || int.TryParse(age, out int years) && years is >= 0 and <= 300;
        if (TrainerUi.Button(new Rect(0f, 149f, bounds.width, 31f), "Generate and spawn",
                valid && int.TryParse(minimum, out int floor) && floor is >= 0 and <= 20, true))
        {
            if (PawnExtraActions.Spawn(map, anchor, age.Length == 0 ? null : int.Parse(age), gender, int.Parse(minimum)) is not { } pawn)
                return;
            Close();
            spawned(pawn);
        }
    }
}
