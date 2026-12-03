using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class TrainerWindow : Window
{
    private enum Section { Colony, Items, Colonists, Research, Construction, Royalty, Ideology, Biotech, Anomaly, Odyssey, Favorites, Functions, Checkpoints }

    private sealed record ActionLink(string Id, Section Section, string Name, string Help, string Keywords)
    {
        public string SearchText { get; } = $"{Name} {Section} {Keywords}";
    }

    private static readonly Section[] QuickSections = [Section.Favorites, Section.Functions];
    private static readonly Section[] ColonySections = [Section.Colony, Section.Items, Section.Colonists, Section.Research, Section.Construction, Section.Checkpoints];
    private static readonly Section[] DlcSections = [Section.Royalty, Section.Ideology, Section.Biotech, Section.Anomaly, Section.Odyssey];
    private const float NavHeadingHeight = 24f;
    private const float NavRowHeight = 32f;
    private const string FunctionSearchControl = "RimWorldTrainerFunctionSearch";
    private static readonly ActionLink[] Actions =
    [
        new(ActionIds.RepairBuildings, Section.Colony, ColonyPanel.RepairAction, ColonyPanel.RepairHelp, "restore health hit points damage structure wall"),
        new(ActionIds.RechargeBatteries, Section.Colony, ColonyPanel.ChargeAction, ColonyPanel.ChargeHelp, "power electricity energy refill battery"),
        new(ActionIds.CleanHome, Section.Colony, ColonyPanel.CleanAction, ColonyPanel.CleanHelp, "filth dirt cleaning blood home zone"),
        new(ActionIds.SpawnItems, Section.Items, "Spawn items", ItemsPanel.SpawnHelp, "give equipment resources material quantity"),
        new(ActionIds.Heal, Section.Colonists, "Heal injuries", ColonistPanel.HealHelp, "health wounds treatment"),
        new(ActionIds.RefillNeeds, Section.Colonists, "Refill needs", ColonistPanel.NeedsHelp, "hunger food rest recreation comfort"),
        new(ActionIds.SetSkill, Section.Colonists, "Set skill level", ColonistPanel.SkillHelp, "xp experience aptitude"),
        new(ActionIds.SetPassion, Section.Colonists, ColonistPanel.PassionAction, ColonistPanel.PassionHelp, "interest learn learning flame major minor"),
        new(ActionIds.FinishResearch, Section.Research, "Finish current project", ColonyProjectsPanel.ResearchHelp, "unlock technology tech"),
        new(ActionIds.FinishConstruction, Section.Construction, "Finish selected plans", ColonyProjectsPanel.ConstructionHelp, "build blueprint frames"),
        new(ActionIds.SaveCheckpoint, Section.Checkpoints, Checkpoints.ActionName, Checkpoints.Help, "backup save snapshot colony restore"),
        new(ActionIds.GrantHonor, Section.Royalty, "Grant 5 honor", ExpansionPanel.HonorHelp, "empire honour favour favor titles"),
        new(ActionIds.RefillPsyfocus, Section.Royalty, "Refill psyfocus", ExpansionPanel.PsyfocusHelp, "psylink psychic psycast meditation"),
        new(ActionIds.RestoreCertainty, Section.Ideology, "Restore certainty", ExpansionPanel.CertaintyHelp, "faith belief conversion"),
        new(ActionIds.FillDevelopment, Section.Ideology, "Fill development points", ExpansionPanel.DevelopmentHelp, "fluid reform reformation"),
        new(ActionIds.GrantBandwidth, Section.Biotech, BiotechPanel.BandwidthAction, BiotechPanel.BandwidthHelp, "mech mechanitor mechlink robot"),
        new(ActionIds.AddXenogene, Section.Biotech, BiotechPanel.AddAction, BiotechPanel.AddHelp, "gene editor install"),
        new(ActionIds.RemoveXenogene, Section.Biotech, BiotechPanel.RemoveAction, BiotechPanel.RemoveHelp, "gene editor delete"),
        new(ActionIds.BasicResearch, Section.Anomaly, AnomalyPanel.BasicAction, AnomalyPanel.ResearchHelp, "entity knowledge study"),
        new(ActionIds.AdvancedResearch, Section.Anomaly, AnomalyPanel.AdvancedAction, AnomalyPanel.ResearchHelp, "entity knowledge study"),
        new(ActionIds.RefillGravship, Section.Odyssey, OdysseyPanel.RefillAction, OdysseyPanel.FuelHelp, "ship tank chemfuel"),
        new(ActionIds.GravshipStatus, Section.Odyssey, OdysseyPanel.StatusAction, OdysseyPanel.StatusHelp, "gravship takeoff prerequisites pilot console cooldown")
    ];

    private readonly ColonyPanel colony = new();
    private readonly ItemsPanel items;
    private readonly ColonistPanel colonists = new();
    private readonly ColonyProjectsPanel projects = new();
    private readonly ExpansionPanel expansions = new();
    private readonly AnomalyPanel anomaly = new();
    private readonly OdysseyPanel odyssey = new();
    private readonly Section[] expansionSections = DlcSections.Where(IsAvailable).ToArray();
    private readonly ActionControls controls = new();
    private readonly KeyBindingDef? hotkey;
    private BiotechPanel? biotech;
    private Section activeSection;
    private string actionQuery = "";
    private ActionLink[] actionMatches = [];
    private ActionLink[] favorites = [];
    private Vector2 navigationScroll;
    private Vector2 actionScroll;
    private Vector2 panelScroll;
    private bool revealNavigation;

    public TrainerWindow(KeyBindingDef? hotkey, ItemsPanel? placementDraft = null)
    {
        this.hotkey = hotkey;
        items = placementDraft ?? new ItemsPanel();
        activeSection = placementDraft is null ? Section.Colony : Section.Items;
        revealNavigation = placementDraft is not null;
        UpdateFavorites();
        doCloseX = true;
        closeOnAccept = false;
        absorbInputAroundWindow = true;
        forcePause = true;
    }

    public override Vector2 InitialSize => new(Math.Min(960f, UI.screenWidth), Math.Min(660f, UI.screenHeight));

    public override void DoWindowContents(Rect bounds)
    {
        const float bodyTop = 76f;
        const float gutter = 12f;
        Widgets.DrawBoxSolid(bounds, TrainerUi.Canvas);
        DrawHeader(new Rect(0f, 0f, bounds.width, 64f));
        float navigationWidth = Math.Min(218f, bounds.width * 0.25f);
        DrawNavigation(new Rect(0f, bodyTop, navigationWidth, bounds.height - bodyTop));
        float contentX = navigationWidth + gutter;
        Rect frame = new(contentX, bodyTop, bounds.width - contentX, bounds.height - bodyTop);
        Widgets.DrawBoxSolidWithOutline(frame, TrainerUi.Surface, TrainerUi.Border);
        Rect content = frame.ContractedBy(16f);
        if (!string.IsNullOrWhiteSpace(actionQuery))
        {
            DrawActionList(content, "Search results", actionMatches, "No matching functions.");
            return;
        }

        if (activeSection == Section.Favorites)
        {
            DrawActionList(content, "Favorites", favorites, "Use Pin in All functions or in search results to add a favorite.");
            return;
        }

        if (activeSection == Section.Functions)
        {
            DrawActionList(content, "All functions", Actions, "No functions available.");
            return;
        }

        DrawHeading(new Rect(content.x, content.y, content.width, 34f), activeSection.ToString());
        Rect panel = new(content.x, content.y + 43f, content.width, Math.Max(0f, content.height - 43f));
        if (panel.height <= 0f) return;

        float minimumHeight = activeSection switch
        {
            Section.Items => 365f,
            Section.Colony => 394f,
            Section.Biotech => 424f,
            Section.Colonists => 366f,
            Section.Ideology => 310f,
            _ => 252f
        };
        if (panel.height >= minimumHeight)
        {
            GUI.BeginGroup(panel);
            DrawSection(new Rect(0f, 0f, panel.width, panel.height));
            GUI.EndGroup();
            panelScroll.y = controls.Reveal(0f, panel.height, panel.height);
            return;
        }

        Rect scrollContent = new(0f, 0f, panel.width - 18f, minimumHeight);
        Widgets.BeginScrollView(panel, ref panelScroll, scrollContent);
        DrawSection(scrollContent);
        Widgets.EndScrollView();
        panelScroll.y = controls.Reveal(panelScroll.y, panel.height, minimumHeight);
    }

    private void DrawHeader(Rect header)
    {
        Widgets.DrawBoxSolidWithOutline(header, TrainerUi.Surface, TrainerUi.Border);
        Widgets.DrawBoxSolid(new Rect(header.x, header.y, 3f, header.height), TrainerUi.Accent);
        float toggleX = header.xMax - 151f;
        DrawHeading(new Rect(header.x + 15f, header.y + 7f, toggleX - 25f, 34f), "RimWorld Trainer");
        TrainerUi.LabelMuted(new Rect(header.x + 15f, header.y + 38f, header.width - 166f, 24f),
            $"RimWorld {VersionControl.CurrentVersionStringWithRev}  ·  Active DLCs: {ActiveExpansions()}");

        if (TrainerMod.Instance is { } mod &&
            TrainerUi.Button(new Rect(toggleX, header.y + 6f, 110f, 29f),
                mod.ShowTooltips ? "Tooltips on" : "Tooltips off", primary: mod.ShowTooltips))
        {
            mod.ShowTooltips = !mod.ShowTooltips;
        }

        if (hotkey is not null && hotkey.MainKey != KeyCode.None)
            TrainerUi.LabelMuted(new Rect(toggleX, header.y + 38f, 142f, 24f), $"Open key: {hotkey.MainKeyLabel}");
    }

    private void DrawSection(Rect panel)
    {
        switch (activeSection)
        {
            case Section.Colony:
                colony.Draw(panel, controls);
                break;
            case Section.Items:
                items.Draw(panel, controls, BeginItemPlacement);
                break;
            case Section.Colonists:
                colonists.Draw(panel, controls);
                break;
            case Section.Research:
                projects.DrawResearch(panel, controls);
                break;
            case Section.Construction:
                projects.DrawConstruction(panel, controls);
                break;
            case Section.Checkpoints:
                Checkpoints.Draw(panel, controls);
                break;
            case Section.Royalty:
                expansions.DrawRoyalty(panel, controls);
                break;
            case Section.Ideology:
                expansions.DrawIdeology(panel, controls);
                break;
            case Section.Biotech:
                (biotech ??= new BiotechPanel()).Draw(panel, controls);
                break;
            case Section.Anomaly:
                anomaly.Draw(panel, controls);
                break;
            case Section.Odyssey:
                odyssey.Draw(panel, controls);
                break;
        }
    }

    private void BeginItemPlacement(Map map, ThingDef item, ThingDef? material, int quantity)
    {
        Game? game = Current.Game;
        Close(doCloseSound: false);
        ItemSpawn.BeginTargeting(map, item, material, quantity, items.RecordPlacementResult, () =>
        {
            items.FinishPlacement();
            if (Current.ProgramState == ProgramState.Playing && Current.Game == game &&
                TrainerUi.CurrentMap == map && !Find.WindowStack.IsOpen<TrainerWindow>())
            {
                Find.WindowStack.Add(new TrainerWindow(hotkey, items));
            }
        });
    }

    private void DrawNavigation(Rect bounds)
    {
        Widgets.DrawBoxSolidWithOutline(bounds, TrainerUi.Surface, TrainerUi.Border);
        const float inset = 11f;
        const float clearWidth = 28f;
        float clearSpace = actionQuery.Length > 0 ? clearWidth + 4f : 0f;
        Rect field = new(bounds.x + inset, bounds.y + 31f, bounds.width - inset * 2f - clearSpace, 30f);
        TrainerUi.LabelMuted(new Rect(field.x, bounds.y + 7f, bounds.width - inset * 2f, 22f), "Find a function");
        Event input = Event.current;
        bool openMatch = input.type == EventType.KeyDown &&
            (input.keyCode is KeyCode.Return or KeyCode.KeypadEnter) &&
            GUI.GetNameOfFocusedControl() == FunctionSearchControl;
        GUI.SetNextControlName(FunctionSearchControl);
        string query = Widgets.TextField(field, actionQuery, 64);
        if (clearSpace > 0f && TrainerUi.Button(new Rect(field.xMax + 4f, field.y, clearWidth, field.height), "×"))
        {
            query = "";
            GUI.FocusControl(null);
        }

        if (query != actionQuery)
        {
            actionQuery = query;
            actionMatches = FindActions(Actions, query);
            actionScroll = Vector2.zero;
        }

        if (openMatch)
        {
            if (actionMatches.FirstOrDefault(action => IsAvailable(action.Section)) is { } match)
            {
                Navigate(match.Section, match.Id);
            }

            if (input.type != EventType.Used) input.Use();
        }

        float navigationTop = field.yMax + 12f;
        Rect viewport = new(bounds.x + 7f, navigationTop, bounds.width - 14f, Math.Max(0f, bounds.yMax - navigationTop - 7f));
        float rowsHeight = GroupHeight(QuickSections) + GroupHeight(ColonySections);
        if (expansionSections.Length > 0) rowsHeight += GroupHeight(expansionSections);
        float rowWidth = viewport.width - (rowsHeight > viewport.height ? 18f : 0f);
        Widgets.BeginScrollView(viewport, ref navigationScroll, new Rect(0f, 0f, rowWidth, rowsHeight));
        float y = 0f;
        Rect? selectedRow = null;
        DrawNavigationGroup("QUICK ACCESS", QuickSections, rowWidth, ref y, ref selectedRow);
        DrawNavigationGroup("COLONY TOOLS", ColonySections, rowWidth, ref y, ref selectedRow);
        if (expansionSections.Length > 0)
            DrawNavigationGroup("DLC TOOLS", expansionSections, rowWidth, ref y, ref selectedRow);
        Widgets.EndScrollView();

        if (revealNavigation && selectedRow is { } destination)
        {
            navigationScroll.y = ActionControls.ScrollTo(destination, navigationScroll.y, viewport.height, rowsHeight);
        }

        revealNavigation = false;
    }

    private static float GroupHeight(Section[] sections) => NavHeadingHeight + sections.Length * NavRowHeight + 8f;

    private void DrawNavigationGroup(string heading, Section[] sections, float width, ref float y, ref Rect? selectedRow)
    {
        TrainerUi.Label(new Rect(9f, y, width - 18f, NavHeadingHeight), heading, TrainerUi.TextMuted, GameFont.Tiny);
        y += NavHeadingHeight;
        foreach (Section section in sections)
        {
            Rect row = new(0f, y, width, NavRowHeight - 3f);
            bool selected = section == activeSection && string.IsNullOrWhiteSpace(actionQuery);
            if (selected)
            {
                selectedRow = row;
                Widgets.DrawBoxSolid(row, TrainerUi.AccentSurface);
                Widgets.DrawBoxSolid(new Rect(row.x, row.y, 3f, row.height), TrainerUi.Accent);
            }
            else if (Mouse.IsOver(row))
            {
                Widgets.DrawBoxSolid(row, TrainerUi.Raised);
            }

            string title = section == Section.Functions ? "All functions" : section.ToString();
            TrainerUi.Label(new Rect(row.x + 11f, row.y + 3f, row.width - 19f, 24f), title,
                selected ? TrainerUi.Accent : Color.white);
            if (Widgets.ButtonInvisible(row)) Navigate(section);
            y += NavRowHeight;
        }

        y += 8f;
    }

    private static ActionLink[] FindActions(ActionLink[] actions, string query)
    {
        string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (terms.Length == 0) return [];

        string phrase = string.Join(' ', terms);
        return actions
            .Where(action => terms.All(term => action.SearchText.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .OrderByDescending(action => IsAvailable(action.Section))
            .ThenBy(action => SearchRank(action, phrase))
            .ToArray();
    }

    private static int SearchRank(ActionLink action, string phrase)
    {
        if (action.Name.StartsWith(phrase, StringComparison.OrdinalIgnoreCase)) return 0;
        if (action.Section.ToString().Equals(phrase, StringComparison.OrdinalIgnoreCase)) return 1;
        if (action.Name.Contains(phrase, StringComparison.OrdinalIgnoreCase)) return 2;
        return 3;
    }

    private void DrawActionList(Rect content, string heading, ActionLink[] links, string emptyMessage)
    {
        DrawHeading(new Rect(content.x, content.y, content.width, 34f), heading);
        if (links.Length == 0)
        {
            Widgets.Label(new Rect(content.x, content.y + 43f, content.width, 44f), emptyMessage);
            return;
        }

        const float rowHeight = 56f;
        const float pinWidth = 76f;
        Rect viewport = new(content.x, content.y + 43f, content.width, Math.Max(0f, content.height - 43f));
        float listHeight = rowHeight * links.Length;
        float width = viewport.width - (listHeight > viewport.height ? 18f : 0f);
        Widgets.BeginScrollView(viewport, ref actionScroll, new Rect(0f, 0f, width, listHeight));
        TrainerMod? mod = TrainerMod.Instance;
        int first = Math.Max(0, (int)(actionScroll.y / rowHeight));
        int end = Math.Min(links.Length, first + (int)Math.Ceiling(viewport.height / rowHeight) + 1);
        for (int i = first; i < end; i++)
        {
            ActionLink action = links[i];
            float y = i * rowHeight;
            bool available = IsAvailable(action.Section);
            bool pinned = mod?.IsFavorite(action.Id) == true;
            bool canPin = mod is not null && (available || pinned);
            Rect card = new(0f, y, width, rowHeight - 6f);
            Rect linksArea = new(0f, y, width - (canPin ? pinWidth + 16f : 0f), card.height);
            Color surface = available && Mouse.IsOver(linksArea) ? TrainerUi.AccentSurface : TrainerUi.Raised;
            Widgets.DrawBoxSolidWithOutline(card, surface, TrainerUi.Border);
            TrainerUi.Label(new Rect(12f, y + 4f, linksArea.width - 22f, 24f), action.Name,
                available ? Color.white : TrainerUi.TextMuted);
            TrainerUi.Label(new Rect(12f, y + 28f, linksArea.width - 22f, 18f),
                available ? action.Section.ToString() : $"Requires active DLC: {action.Section}",
                available ? TrainerUi.TextMuted : TrainerUi.TextWarning, GameFont.Tiny);
            TrainerUi.RegisterTooltip(linksArea, action.Help);
            if (available && Widgets.ButtonInvisible(linksArea))
            {
                Navigate(action.Section, action.Id);
                break;
            }

            if (canPin && mod is not null &&
                TrainerUi.Button(new Rect(width - pinWidth - 9f, y + 9f, pinWidth, 32f), pinned ? "Unpin" : "Pin"))
            {
                mod.ToggleFavorite(action.Id);
                UpdateFavorites();
                break;
            }
        }

        Widgets.EndScrollView();
    }

    private void UpdateFavorites()
    {
        favorites = TrainerMod.Instance is { } mod
            ? Actions.Where(action => mod.IsFavorite(action.Id)).ToArray() : [];
    }

    private void Navigate(Section section, string? actionId = null)
    {
        activeSection = section;
        actionQuery = "";
        actionScroll = Vector2.zero;
        panelScroll = Vector2.zero;
        controls.Select(actionId);
        revealNavigation = actionId is not null;
        GUI.FocusControl(null);
    }

    private static bool IsAvailable(Section section) => section switch
    {
        Section.Royalty => ModsConfig.RoyaltyActive,
        Section.Ideology => ModsConfig.IdeologyActive,
        Section.Biotech => ModsConfig.BiotechActive,
        Section.Anomaly => ModsConfig.AnomalyActive,
        Section.Odyssey => ModsConfig.OdysseyActive,
        _ => true
    };

    private static void DrawHeading(Rect rect, string title) =>
        TrainerUi.Label(rect, title, Color.white, GameFont.Medium);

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
