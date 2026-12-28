using RimWorld;
using UnityEngine;
using Verse;

namespace RimWorldTrainer;

internal sealed class TrainerWindow : AdaptiveTrainerWindow
{
    private enum Section { Dashboard, BasicCheats, Combat, World, Colony, Items, Colonists, Research, Construction, Royalty, Ideology, Biotech, Anomaly, Odyssey, Favorites, Functions, Checkpoints }

    private sealed record ActionLink(string Id, Section Section, string Name, string Help, string Keywords)
    {
        public ActionLink(Section section, TrainerAction action) : this(action.Id, section, action.Name, action.Help, action.Keywords) { }

        public string SearchText { get; } = $"{Name} {Section} {SectionTitle(Section)} {Keywords}";
    }

    private static readonly Section[] QuickSections = [Section.Dashboard, Section.BasicCheats, Section.Combat, Section.World, Section.Favorites, Section.Functions];
    private static readonly Section[] ColonySections = [Section.Colony, Section.Items, Section.Colonists, Section.Research, Section.Construction, Section.Checkpoints];
    private static readonly Section[] DlcSections = [Section.Royalty, Section.Ideology, Section.Biotech, Section.Anomaly, Section.Odyssey];
    private const float HeaderHeight = 56f;
    private const float SectionHeaderHeight = 48f;
    private const float NavHeadingHeight = 26f;
    private const float NavRowHeight = 32f;
    private const string FunctionSearchControl = "RimWorldTrainerFunctionSearch";
    private static readonly ActionLink[] Actions =
    [
        .. CombatPanel.Actions.Select(action => new ActionLink(Section.Combat, action)),
        .. WorldPanel.Actions.Select(action => new ActionLink(Section.World, action)),
        new(ActionIds.RepairBuildings, Section.Colony, ColonyPanel.RepairAction, ColonyPanel.RepairHelp, "restore health hit points damage structure wall"),
        new(ActionIds.RechargeBatteries, Section.Colony, ColonyPanel.ChargeAction, ColonyPanel.ChargeHelp, "power electricity energy refill battery"),
        new(ActionIds.CleanHome, Section.Colony, ColonyPanel.CleanAction, ColonyPanel.CleanHelp, "filth dirt cleaning blood home zone"),
        new(ActionIds.SpawnItems, Section.Items, "Spawn items", ItemsPanel.SpawnHelp, "give equipment resources material quantity preset"),
        new(ActionIds.PawnEditor, Section.Colonists, "Open colonist editor", ColonistPanel.EditorHelp, "profile character batch edit template gene skills health combat inventory"),
        new(ActionIds.Heal, Section.Colonists, "Heal injuries", ColonistPanel.HealHelp, "health wounds treatment"),
        new(ActionIds.RefillNeeds, Section.Colonists, "Refill needs", ColonistPanel.NeedsHelp, "hunger food rest recreation comfort"),
        new(ActionIds.SetSkill, Section.Colonists, "Set skill level", ColonistPanel.SkillHelp, "xp experience aptitude"),
        new(ActionIds.SetPassion, Section.Colonists, ColonistPanel.PassionAction, ColonistPanel.PassionHelp, "interest learn learning flame major minor"),
        new(ActionIds.FinishResearch, Section.Research, "Finish current project", ColonyProjectsPanel.ResearchHelp, "unlock technology tech"),
        new(ActionIds.FinishConstruction, Section.Construction, "Finish selected plans", ColonyProjectsPanel.ConstructionHelp, "build blueprint frames"),
        new(ActionIds.SaveCheckpoint, Section.Checkpoints, Checkpoints.ActionName, Checkpoints.Help, "backup save snapshot colony restore"),
        new(ActionIds.RoyalTitleProgress, Section.Royalty, RoyaltyTitleOverview.Action, RoyaltyTitleOverview.Help, "empire honor honour nobility advancement promotion bestowing throne room"),
        new(ActionIds.GrantHonor, Section.Royalty, "Grant 5 honor", ExpansionPanel.HonorHelp, "empire honour favour favor titles"),
        new(ActionIds.RefillPsyfocus, Section.Royalty, "Refill psyfocus", ExpansionPanel.PsyfocusHelp, "psylink psychic psycast meditation"),
        new(ActionIds.RestoreCertainty, Section.Ideology, "Restore certainty", ExpansionPanel.CertaintyHelp, "faith belief conversion"),
        new(ActionIds.ReformProgress, Section.Ideology, IdeologyReformOverview.Action, IdeologyReformOverview.Help, "fluid reform reformation development prerequisites requirements"),
        new(ActionIds.FillDevelopment, Section.Ideology, IdeologyReformOverview.FillAction, IdeologyReformOverview.FillHelp, "fluid reform reformation"),
        new(ActionIds.MechControlGroups, Section.Biotech, BiotechPanel.ControlGroupsAction, BiotechPanel.ControlGroupsHelp, "mech mechanitor mechlink robot work mode reassign"),
        new(ActionIds.GrantBandwidth, Section.Biotech, BiotechPanel.BandwidthAction, BiotechPanel.BandwidthHelp, "mech mechanitor mechlink robot"),
        new(ActionIds.AddXenogene, Section.Biotech, BiotechPanel.AddAction, BiotechPanel.AddHelp, "gene editor install"),
        new(ActionIds.RemoveXenogene, Section.Biotech, BiotechPanel.RemoveAction, BiotechPanel.RemoveHelp, "gene editor delete"),
        new(ActionIds.AnomalyProjects, Section.Anomaly, AnomalyProjectOverview.Action, AnomalyProjectOverview.Help, "research available locked prerequisites entity discovery monolith"),
        new(ActionIds.BasicResearch, Section.Anomaly, AnomalyPanel.BasicAction, AnomalyPanel.ResearchHelp, "entity knowledge study"),
        new(ActionIds.AdvancedResearch, Section.Anomaly, AnomalyPanel.AdvancedAction, AnomalyPanel.ResearchHelp, "entity knowledge study"),
        new(ActionIds.RefillGravship, Section.Odyssey, OdysseyPanel.RefillAction, OdysseyPanel.FuelHelp, "ship tank chemfuel"),
        new(ActionIds.GravshipStatus, Section.Odyssey, OdysseyPanel.StatusAction, OdysseyPanel.StatusHelp, "gravship takeoff prerequisites blockers pilot console cooldown thrusters")
    ];

    private readonly ColonyPanel colony = new();
    private readonly DashboardPanel dashboard;
    private readonly ItemsPanel items;
    private readonly ColonistPanel colonists = new();
    private readonly ColonyProjectsPanel projects = new();
    private readonly ExpansionPanel expansions = new();
    private readonly AnomalyPanel anomaly = new();
    private readonly OdysseyPanel odyssey = new();
    private readonly WorldPanel world = new();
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
    private readonly bool pinned = TrainerMod.Instance?.Dashboard.Pinned == true;

    public TrainerWindow(KeyBindingDef? hotkey, ItemsPanel? placementDraft = null, bool openWorld = false)
    {
        this.hotkey = hotkey;
        dashboard = new DashboardPanel(OpenColonist, OpenAction,
            DrawDashboardFavorites, () => Navigate(Section.BasicCheats));
        items = placementDraft ?? new ItemsPanel();
        activeSection = openWorld ? Section.World : placementDraft is null ? Section.Dashboard : Section.Items;
        revealNavigation = openWorld || placementDraft is not null;
        UpdateFavorites();
        closeOnAccept = false;
        if (pinned) layer = WindowLayer.Dialog;
        draggable = pinned;
        UpdateInteraction();
    }

    private void UpdateInteraction()
    {
        absorbInputAroundWindow = !pinned || activeSection != Section.Dashboard;
        preventCameraMotion = absorbInputAroundWindow;
        forcePause = activeSection != Section.Dashboard;
    }

    protected override bool IsPinned => pinned;

    public override void Notify_ResolutionChanged()
    {
        base.Notify_ResolutionChanged();
        revealNavigation = true;
    }

    public override void PostClose()
    {
        dashboard.Dispose();
        base.PostClose();
    }

    public override void DoWindowContents(Rect bounds)
    {
        float headerHeight = bounds.height < 630f ? 39f : HeaderHeight;
        float bodyTop = bounds.y + headerHeight + TrainerUi.Gap;
        DrawHeader(new Rect(bounds.x, bounds.y, bounds.width, headerHeight));
        if (bounds.yMax <= bodyTop) return;
        float navigationWidth = Math.Min(Math.Clamp(bounds.width * 0.2f, 158f, 230f), bounds.width * 0.42f);
        DrawNavigation(new Rect(bounds.x, bodyTop, navigationWidth, bounds.yMax - bodyTop));
        float contentX = bounds.x + navigationWidth + TrainerUi.Gap;
        Rect content = new(contentX, bodyTop, bounds.xMax - contentX, bounds.yMax - bodyTop);
        if (activeSection == Section.Dashboard && string.IsNullOrWhiteSpace(actionQuery))
        {
            dashboard.Draw(content);
            return;
        }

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
            DrawActionList(content, "All functions", Actions.Where(action => IsAvailable(action.Section)).ToArray(), "No functions available.");
            return;
        }

        DrawSectionHeading(content, SectionTitle(activeSection), SectionContext());
        Rect panel = new(content.x, content.y + SectionHeaderHeight, content.width, content.height - SectionHeaderHeight);
        if (panel.height <= 0f || panel.width <= 18f) return;
        float MinimumHeight(float width) => activeSection switch
        {
            Section.Items => ItemsPanel.MinimumHeight(width),
            Section.Colony => ColonyPanel.Height(width),
            Section.Biotech => 424f,
            Section.Colonists => 366f,
            Section.Royalty => ExpansionPanel.RoyaltyHeight,
            Section.Ideology => ExpansionPanel.IdeologyHeight,
            Section.Anomaly => AnomalyPanel.Height(width),
            Section.Odyssey => OdysseyPanel.MinimumHeight,
            Section.BasicCheats => BasicCheatPanel.Height(width),
            Section.Combat => CombatPanel.Height(width),
            Section.World => WorldPanel.Height(width),
            _ => 252f
        };
        if (panel.height >= MinimumHeight(panel.width))
        {
            GUI.BeginGroup(panel);
            DrawSection(new Rect(0f, 0f, panel.width, panel.height));
            GUI.EndGroup();
            panelScroll.y = controls.Reveal(0f, panel.height, panel.height);
            return;
        }

        float scrollWidth = Math.Max(0f, panel.width - TrainerUi.ScrollbarSpace);
        float minimumHeight = MinimumHeight(scrollWidth);
        Rect scrollContent = new(0f, 0f, scrollWidth, minimumHeight);
        Widgets.BeginScrollView(panel, ref panelScroll, scrollContent);
        DrawSection(scrollContent);
        TrainerUi.EndScrollView(panel, panelScroll, minimumHeight);
        panelScroll.y = controls.Reveal(panelScroll.y, panel.height, minimumHeight);
    }

    private void DrawHeader(Rect header)
    {
        float buttonY = header.y + MathF.Floor((header.height - TrainerUi.ControlHeight) / 2f);
        Rect close = new(header.xMax - TrainerUi.ControlHeight, buttonY, TrainerUi.ControlHeight, TrainerUi.ControlHeight);
        Rect tooltips = new(close.x - 116f, buttonY, 108f, close.height);
        float titleWidth = tooltips.x - header.x - TrainerUi.Gap;
        TrainerUi.WindowTitle(new Rect(header.x, header.y, titleWidth, 31f), "RimWorld Trainer");
        string version = $"RimWorld {VersionControl.CurrentVersionStringWithRev}";
        if (hotkey is not null && hotkey.MainKey != KeyCode.None) version += $"  ·  {hotkey.MainKeyLabel}";
        Rect versionRow = new(header.x, header.y + 31f, titleWidth, 18f);
        if (header.height >= HeaderHeight)
        {
            TrainerUi.TextAt(versionRow, version, TrainerUi.TextMuted, GameFont.Tiny);
            TrainerUi.RegisterTooltip(versionRow, $"Active DLCs: {ActiveExpansions()}");
        }
        else
            TrainerUi.RegisterTooltip(new Rect(header.x, header.y, titleWidth, header.height),
                $"{version}\nActive DLCs: {ActiveExpansions()}");

        if (TrainerMod.Instance is { } mod)
        {
            string label = mod.ShowTooltips ? "Tooltips on" : "Tooltips off";
            if (TrainerUi.Button(tooltips, label)) mod.ShowTooltips = !mod.ShowTooltips;
        }

        TrainerUi.RegisterTooltip(close, "Close trainer");
        if (TrainerUi.Button(close, "×")) Close();
        TrainerUi.Rule(header.x, header.yMax - 1f, header.width);
    }

    private string? SectionContext() => activeSection switch
    {
        Section.Items or Section.Colony or Section.Colonists or Section.Combat or Section.World or Section.Construction or Section.Royalty or
            Section.Ideology or Section.Biotech or Section.Odyssey =>
            TrainerUi.CurrentMap is { } map ? map.Parent?.LabelCap.ToString() : "No colony map selected",
        Section.BasicCheats or Section.Checkpoints => "Current save",
        _ => null
    };

    private static void DrawSectionHeading(Rect content, string heading, string? context)
    {
        float titleWidth = context is null || content.width < 404f ? content.width : content.width * 0.59f;
        TrainerUi.WindowTitle(new Rect(content.x, content.y, titleWidth, 36f), heading);
        if (context is not null && titleWidth < content.width)
            TrainerUi.TextAt(new Rect(content.x + titleWidth + 8f, content.y + 4f, content.width - titleWidth - 8f, 30f),
                context, TrainerUi.TextMuted, GameFont.Tiny, TextAnchor.MiddleRight);
        TrainerUi.Rule(content.x, content.y + 38f, content.width);
    }

    private void DrawSection(Rect panel)
    {
        switch (activeSection)
        {
            case Section.BasicCheats:
                BasicCheatPanel.Draw(panel);
                break;
            case Section.Combat:
                CombatPanel.Draw(panel, controls);
                break;
            case Section.World:
                world.Draw(panel, controls, BeginTeleport);
                break;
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

    private void BeginTeleport(Map map, Pawn pawn)
    {
        Game? game = Current.Game;
        Close(doCloseSound: false);
        Messages.Message($"Choose a clear cell for {pawn.LabelShortCap}. Esc cancels.", MessageTypeDefOf.NeutralEvent, false);
        Find.Targeter.BeginTargeting(TargetingParameters.ForCell(), target =>
        {
            IntVec3 cell = target.Cell;
            if (Current.Game != game || TrainerUi.CurrentMap != map || !ColonistActions.IsAvailable(pawn, map) ||
                !target.IsValid || !cell.InBounds(map) || cell.Fogged(map) || !cell.Standable(map) || cell.GetFirstPawn(map) is not null)
            {
                WorldControl.Report("Choose a visible, unoccupied cell on the original map.", false);
                return;
            }
            pawn.Position = cell;
            pawn.Notify_Teleported(endCurrentJob: true);
            WorldControl.Report($"Teleported {pawn.LabelShortCap}.");
        }, actionWhenFinished: () =>
        {
            if (Current.Game == game && TrainerUi.CurrentMap == map && !Find.WindowStack.IsOpen<TrainerWindow>())
                Find.WindowStack.Add(new TrainerWindow(hotkey, openWorld: true));
        });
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
        TrainerUi.DrawCard(bounds);
        const float clearWidth = 28f;
        float clearSpace = actionQuery.Length > 0 ? clearWidth + 4f : 0f;
        Rect inner = bounds.ContractedBy(TrainerUi.Padding);
        Rect field = new(inner.x, inner.y + 22f, inner.width - clearSpace, TrainerUi.ControlHeight);
        TrainerUi.TextAt(new Rect(inner.x, inner.y - 2f, inner.width, 20f), "Find a function", TrainerUi.TextMuted, GameFont.Tiny);
        Event input = Event.current;
        bool openMatch = input.type == EventType.KeyDown &&
            (input.keyCode is KeyCode.Return or KeyCode.KeypadEnter) &&
            GUI.GetNameOfFocusedControl() == FunctionSearchControl;
        GUI.SetNextControlName(FunctionSearchControl);
        string query = TrainerUi.TextField(field, actionQuery, 64);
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

        float navigationTop = field.yMax + TrainerUi.Gap;
        Rect viewport = new(inner.x, navigationTop, inner.width, inner.yMax - navigationTop);
        if (viewport.height <= 0f || viewport.width <= 18f) return;
        float rowsHeight = GroupHeight(QuickSections) + GroupHeight(ColonySections);
        if (expansionSections.Length > 0) rowsHeight += GroupHeight(expansionSections);
        float rowWidth = TrainerUi.ScrollContentWidth(viewport, rowsHeight);
        navigationScroll.y = Math.Clamp(navigationScroll.y, 0f, Math.Max(0f, rowsHeight - viewport.height));
        Widgets.BeginScrollView(viewport, ref navigationScroll, new Rect(0f, 0f, rowWidth, rowsHeight));
        float y = 0f;
        Rect? selectedRow = null;
        DrawNavigationGroup("Quick access", QuickSections, rowWidth, ref y, ref selectedRow);
        DrawNavigationGroup("Colony tools", ColonySections, rowWidth, ref y, ref selectedRow);
        if (expansionSections.Length > 0)
            DrawNavigationGroup("Expansions", expansionSections, rowWidth, ref y, ref selectedRow);
        TrainerUi.EndScrollView(viewport, navigationScroll, rowsHeight);

        if (revealNavigation && selectedRow is { } destination)
        {
            navigationScroll.y = ActionControls.ScrollTo(destination, navigationScroll.y, viewport.height, rowsHeight);
        }

        revealNavigation = false;
    }

    private static float GroupHeight(Section[] sections) => NavHeadingHeight + sections.Length * NavRowHeight + 8f;

    private void DrawNavigationGroup(string heading, Section[] sections, float width, ref float y, ref Rect? selectedRow)
    {
        TrainerUi.TextAt(new Rect(9f, y, width - 18f, NavHeadingHeight), heading, TrainerUi.TextMuted, GameFont.Tiny);
        y += NavHeadingHeight;
        bool compact = width < 142f;
        foreach (Section section in sections)
        {
            Rect row = new(0f, y, width, NavRowHeight - 3f);
            bool selected = section == activeSection && string.IsNullOrWhiteSpace(actionQuery);
            if (selected) selectedRow = row;
            string title = SectionTitle(section);
            string label = compact ? section switch
            {
                Section.Combat => "Combat",
                Section.World => "World",
                Section.Functions => "Functions",
                _ => title
            } : title;
            TrainerUi.RegisterTooltip(row, title);
            if (TrainerUi.NavigationItem(row, label, selected, compact ? GameFont.Tiny : GameFont.Small)) Navigate(section);
            y += NavRowHeight;
        }

        y += 8f;
    }

    private static string SectionTitle(Section section) => section switch
    {
        Section.Functions => "All functions",
        Section.BasicCheats => "Basic cheats",
        Section.Combat => "Combat & defense",
        Section.World => "World & events",
        _ => section.ToString()
    };

    private static ActionLink[] FindActions(ActionLink[] actions, string query)
    {
        string[] terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (terms.Length == 0) return [];

        string phrase = string.Join(' ', terms);
        return actions
            .Where(action => IsAvailable(action.Section) && terms.All(term => action.SearchText.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .OrderBy(action => SearchRank(action, phrase))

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
        DrawSectionHeading(content, heading, $"{links.Length:N0} {(links.Length == 1 ? "function" : "functions")}");
        Rect viewport = new(content.x, content.y + SectionHeaderHeight, content.width, content.height - SectionHeaderHeight);
        if (viewport.height <= 0f || viewport.width <= 18f) return;
        if (links.Length == 0)
        {
            Rect empty = new(viewport.x, viewport.y, viewport.width, 54f);
            TrainerUi.DrawCard(empty);
            TrainerUi.TextAt(empty.ContractedBy(12f), emptyMessage, TrainerUi.TextMuted);
            TrainerUi.RegisterTooltip(empty, emptyMessage);
            return;
        }

        const float rowHeight = 59f;
        const float pinWidth = 69f;
        float listHeight = rowHeight * links.Length;
        float width = TrainerUi.ScrollContentWidth(viewport, listHeight);
        actionScroll.y = Mathf.Clamp(actionScroll.y, 0f, Math.Max(0f, listHeight - viewport.height));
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
            Rect card = new(0f, y, width, rowHeight - 5f);
            Rect linksArea = new(0f, y, width - (canPin ? pinWidth + 12f : 0f), card.height);
            TrainerUi.DrawCard(card, hovered: available && Mouse.IsOver(linksArea));
            float nameWidth = linksArea.width - 24f;
            if (linksArea.width >= 330f)
            {
                nameWidth -= 112f;
                Rect category = new(linksArea.xMax - 120f, y + 4f, 108f, 22f);
                TrainerUi.TextAt(category, SectionTitle(action.Section), TrainerUi.TextMuted,
                    GameFont.Tiny, TextAnchor.MiddleRight);
            }

            TrainerUi.TextAt(new Rect(12f, y + 4f, nameWidth, 24f), action.Name,
                available ? TrainerUi.Ink : TrainerUi.TextMuted);
            string detail = available ? action.Help : $"Requires {SectionTitle(action.Section)}";
            TrainerUi.TextAt(new Rect(12f, y + 28f, linksArea.width - 24f, 18f),
                detail, available ? TrainerUi.TextMuted : TrainerUi.TextWarning, GameFont.Tiny);
            TrainerUi.RegisterTooltip(linksArea, action.Help);
            if (available && Widgets.ButtonInvisible(linksArea))
            {
                Navigate(action.Section, action.Id);
                break;
            }

            if (canPin && mod is not null &&
                TrainerUi.Button(new Rect(width - pinWidth - 8f, y + 12f, pinWidth, 29f),
                    pinned ? "Unpin" : "Pin", primary: pinned))
            {
                mod.ToggleFavorite(action.Id);
                UpdateFavorites();
                break;
            }
        }

        TrainerUi.EndScrollView(viewport, actionScroll, listHeight);
    }

    private void UpdateFavorites()
    {
        favorites = TrainerMod.Instance is { } mod
            ? Actions.Where(action => IsAvailable(action.Section) && mod.IsFavorite(action.Id)).ToArray() : [];
    }

    private void Navigate(Section section, string? actionId = null)
    {
        activeSection = section;
        UpdateInteraction();
        if (section == Section.Dashboard) dashboard.OnEnter();
        actionQuery = "";
        actionScroll = Vector2.zero;
        panelScroll = Vector2.zero;
        controls.Select(actionId);
        revealNavigation = actionId is not null;
        GUI.FocusControl(null);
    }

    private void OpenColonist(Pawn pawn)
    {
        if (TrainerUi.CurrentMap is not { } map || !ColonistActions.IsAvailable(pawn, map)) return;
        Close();
        Find.WindowStack.Add(new PawnEditorWindow(map, pawn));
    }

    private void OpenAction(string actionId)
    {
        if (Actions.FirstOrDefault(entry => entry.Id == actionId && IsAvailable(entry.Section)) is { } action)
            Navigate(action.Section, action.Id);
    }

    private void DrawDashboardFavorites(DashboardCard card)
    {
        if (favorites.Length == 0)
        {
            card.Lines(["Pin actions from All functions."]);
            return;
        }

        for (int i = 0; i < Math.Min(card.Capacity, favorites.Length); i++)
        {
            ActionLink favorite = favorites[i];
            Rect row = card.Row(i);
            if (TrainerUi.Button(row, favorite.Name, IsAvailable(favorite.Section)))
                Navigate(favorite.Section, favorite.Id);
            TrainerUi.RegisterTooltip(row, favorite.Help);
        }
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
