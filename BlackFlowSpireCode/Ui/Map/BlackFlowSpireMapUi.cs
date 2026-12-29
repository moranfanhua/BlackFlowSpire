using BlackFlowSpire.Audio;
using BlackFlowSpire.Collectibles;
using BlackFlowSpire.Incidents;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Parts;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Squads.Runtime;
using BlackFlowSpire.Runtime;
using BlackFlowSpire.Topia;
using BlackFlowSpire.Ui.Battle;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Employ;
using BlackFlowSpire.Ui.Events;
using BlackFlowSpire.Ui.Expedition;
using BlackFlowSpire.Ui.Hud;
using BlackFlowSpire.Ui.Multiplayer;
using BlackFlowSpire.Ui.Parts;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Runs;
using System.Runtime.CompilerServices;

namespace BlackFlowSpire.Ui.Map;

public static class BlackFlowSpireMapUi
{
    private static readonly Color Ink = new("dce5e2");
    private const string InspectionMeta = "BlackFlowSpire_inspection";
    private static readonly ConditionalWeakTable<RunState, MarkerPosition> MarkerPositions = new();

    private sealed class MarkerPosition
    {
        public string? Region;
        public int Node;
        public Dictionary<int, string> Icons { get; } = [];
    }

    public static Control? DefaultFocus { get; private set; }

    // RL06 uses road distance, independent of movement cost and uncleared encounters.
    private static Dictionary<int, int> EntryDistances(BlackFlowSpireMap map)
    {
        var nodes = map.Nodes.ToDictionary(node => node.Id);
        var distances = new Dictionary<int, int> { [map.PositionNodeId] = 0 };
        var pending = new Queue<int>();
        pending.Enqueue(map.PositionNodeId);
        while (pending.TryDequeue(out var id))
            foreach (var neighbor in nodes[id].Neighbors)
                if (distances.TryAdd(neighbor, distances[id] + 1))
                    pending.Enqueue(neighbor);
        return distances;
    }

    private static void PlayNodeEntry(Control parent, Control glyph, int distance)
    {
        var clip = PresentationClip.Load("map", "grid_zone_node_container_enter_anim");
        glyph.PivotOffset = glyph.Size / 2;
        clip.Play(parent, time =>
        {
            glyph.Scale = Vector2.One * clip.Sample("", "m_ScaleCurves", time);
            glyph.Modulate = new(1, 1, 1, clip.Sample("", "m_Alpha", time));
        }, delay: distance * 0.12);
    }

    private static void PlayNodeChange(Control parent, Control glyph)
    {
        var clip = PresentationClip.Load("map", "rl06_node_change_effect_show");
        var wave = MapAssets.Focus(100, Colors.White);
        parent.AddChild(wave);
        glyph.PivotOffset = glyph.Size / 2;
        wave.PivotOffset = wave.Size / 2;
        clip.Play(parent, time =>
        {
            glyph.Scale = Vector2.One * clip.Sample("", "m_ScaleCurves", time);
            glyph.Modulate = new(1, 1, 1, clip.Sample("", "m_Alpha", time));
            const string track = "node_change_effect_holder/polar_shadow_wave";
            wave.Scale = Vector2.One * clip.Sample(track, "m_ScaleCurves", time);
            wave.Modulate = new(1, clip.Sample(track, "m_Color.g", time), clip.Sample(track, "m_Color.b", time),
                clip.Sample(track, "m_Color.a", time));
            wave.Visible = time >= 0.233f && clip.Sample("node_change_effect_holder", "m_IsActive", time) > 0.5f;
        }).Finished += wave.QueueFree;
    }

    // A completed room can remain the native CurrentRoom while exploration is
    // already open. Refreshes must preserve the mode chosen by OpenMap.
    public static bool IsInspection(NMapScreen screen) =>
        screen.GetNodeOrNull<Control>("BlackFlowSpireMap") is not { } root
        || !root.HasMeta(InspectionMeta) || root.GetMeta(InspectionMeta).AsBool();

    public static void Show(NMapScreen screen, RunState state, bool inspection, int? restoreSelection = null,
        bool focusCurrent = false)
    {
        DefaultFocus = null;
        var map = BlackFlowSpireGenerationService.GetOrGenerate(state);
        var progress = BlackFlowSpireGenerationService.GetProgress(state);
        var engine = BlackFlowSpireGenerationService.GetEngine(state);
        var canLead = !inspection && TeamSync.CanOperate;
        if ((!canLead || TeamSync.IsGuest) && !inspection && MegaCrit.Sts2.Core.Nodes.CommonUi.NModalContainer.Instance is { } modals
            && modals.OpenModal is BlackFlowSpireRestScreen or BlackFlowSpireFloorExitScreen or BlackFlowSpireWishScreen
                or BlackFlowSpireSacrificeScreen or BlackFlowSpirePassageNotice or BlackFlowSpireHuntNotice
                or BlackFlowSpirePortalScreen or BlackFlowSpirePortalStepZeroNotice) modals.Clear();
        if (!inspection && SquadService.Pending(state))
        {
            DefaultFocus = InitialBandSelection.Show(screen, state, InspectionMeta);
            return;
        }
        if (!inspection && InitialRecruitService.Pending(state))
        {
            DefaultFocus = InitialRecruitPage.Show(screen, state, InspectionMeta);
            return;
        }
        var cameraKey = map.Seed + "|" + map.ActIndex + "|" + map.PortalZoneId;
        var prior = MarkerPositions.GetOrCreateValue(state);
        var sameRegion = prior.Region == cameraKey;
        if (!inspection && !sameRegion) prior.Icons.Clear();
        var oldWasChoosing = screen.HasNode("BlackFlowSpireMap/InitialBandSelection");
        var cameraState = new Godot.Collections.Dictionary();
        if (screen.GetNodeOrNull<Control>("BlackFlowSpireMap") is { } old)
        {
            if (old.HasMeta("BlackFlowSpire_camera_map") && old.GetMeta("BlackFlowSpire_camera_map").AsString() == cameraKey)
                cameraState = old.GetNode<Control>("ExplorationField").Call("capture_camera").AsGodotDictionary();
            screen.RemoveChild(old);
            old.QueueFree();
        }
        var root = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/BlackFlowSpireMapScreen.tscn").Instantiate<Control>();
        screen.AddChild(root);
        if (oldWasChoosing) BlackFlowSpireZoneEntryUi.TryShow(state.CurrentActIndex);
        root.SetMeta("BlackFlowSpire_camera_map", cameraKey);
        root.SetMeta(InspectionMeta, inspection);
        root.GetNode<TextureRect>("Background").Texture = MapAssets.Background(map);

        var field = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/BlackFlowSpireMapViewport.tscn").Instantiate<Control>();
        root.AddChild(field);
        var spacing = root.Get("grid_spacing").AsVector2();
        var nodeSize = root.Get("grid_node_size").AsVector2();
        var origin = nodeSize / 2;
        var worldSize = nodeSize + new Vector2(map.Options.Width - 1, map.Options.Height - 1) * spacing;
        var world = field.GetNode<Control>("RoadsAndRooms");
        world.Size = worldSize;
        TopiaUi.RenderAreaLayer(world, map, spacing, origin, fadeIn: !inspection && !sameRegion);

        Vector2 Position(BlackFlowSpireNode node) => new(origin.X + node.X * spacing.X,
            origin.Y + (map.Options.Height - 1 - node.Y) * spacing.Y);
        var routes = BlackFlowSpireTravelRules.FindRoutes(map, engine);
        var entryDistances = !inspection && !sameRegion ? EntryDistances(map) : null;
        var roadScene = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/BlackFlowSpireMapRoad.tscn");
        var paths = new Control { Name = "Paths", Size = worldSize, MouseFilter = Control.MouseFilterEnum.Ignore };
        world.AddChild(paths);
        var roads = new List<(Control Visual, int From, int To)>();
        foreach (var node in map.Nodes)
        foreach (var id in node.Neighbors.Where(id => id > node.Id))
        {
            var other = map.GetNode(id);
            var start = Position(node);
            var distance = start.DistanceTo(Position(other));
            var road = roadScene.Instantiate<Control>();
            road.Size = new Vector2(46, Math.Max(1, distance));
            road.Position = (start + Position(other)) / 2 - road.Size / 2;
            road.PivotOffset = road.Size / 2;
            road.Rotation = (Position(other) - start).Angle() - Mathf.Pi / 2;
            world.AddChild(road);
            road.Call("attach_path", paths);
            var passable = engine.LoadedPart == null && !engine.IsOverloaded
                && BlackFlowSpireRoadPresentation.IsPassable(map, progress, node, other, routes, BlackFlowSpireRuntime.IsTraveling);
            road.Call("configure", passable, 1 + (node.Id * 17 + id * 31) % 7, (node.Id * 43 + id * 17) % 97 / 29f);
            roads.Add((road, node.Id, id));
        }

        var buttons = new Dictionary<int, Button>();
        const string effects = "res://BlackFlowSpire/Scenes/Map/NodeEffects/";
        static Node2D Effect(string name) => ResourceLoader.Load<PackedScene>(effects + name + ".tscn").Instantiate<Node2D>();
        var reachability = new Dictionary<int, (Node2D Backlight, Control? Caption, Control Icon)>();
        var captionScene = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/BlackFlowSpireMapNodeCaption.tscn");
        var selectionMarker = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/BlackFlowSpireMapSelection.tscn").Instantiate<Control>();
        world.AddChild(selectionMarker);
        var bossTitle = state.Act.BossEncounter.Title.GetFormattedText();
        NodeDetailsPanel? details = null;
        int? selectedNodeId = null;

        void PreviewRoute(BlackFlowSpireTravelRoute? route)
        {
            // Use the grid layout's entryAnimStepDelay for successive segments.
            const float stepDelay = 0.12f;
            var edges = new Dictionary<(int, int), (int Kind, bool Forward, float Delay)>();
            if (route != null)
                for (var index = 1; index < route.NodeIds.Count; index++)
                {
                    var from = route.NodeIds[index - 1];
                    var to = route.NodeIds[index];
                    edges[(Math.Min(from, to), Math.Max(from, to))] =
                        ((int)BlackFlowSpireTopiaRules.GetNodeTopiaKind(map, to), from < to, (index - 1) * stepDelay);
                }
            foreach (var road in roads)
            {
                var selected = edges.TryGetValue((road.From, road.To), out var edge);
                road.Visual.Call("set_selected", selected, edge.Kind, edge.Forward, edge.Delay);
            }
        }

        void SelectNode(int id)
        {
            if (BlackFlowSpireRuntime.IsTraveling || !inspection && (progress.HuntPhase != BlackFlowSpireHuntPhase.None || progress.PortalStepZeroPending)) return;
            selectedNodeId = id;
            var info = BlackFlowSpireNodeInfoPresentation.Get(map, progress, id, !canLead, BlackFlowSpireRuntime.IsTraveling, bossTitle, engine);
            selectionMarker.Call("select_node", Position(map.GetNode(id)), info.View.IconKey == BlackFlowSpireNodeVisuals.EMPTY);
            PreviewRoute(info.CanMove ? info.Route : null);
            details!.Show(info, map, id);
            field.Call("ensure_node_visible", Position(map.GetNode(id)));
            buttons[id].FocusNext = (info.CanMove ? details.MoveButton : info.CanViewEnemyIntel ? details.EnemyIntelButton : buttons[id]).GetPath();
            details.MoveButton.FocusPrevious = buttons[id].GetPath();
            details.MoveButton.FocusNeighborLeft = buttons[id].GetPath();
            details.EnemyIntelButton.FocusNext = (info.CanMove ? details.MoveButton : buttons[id]).GetPath();
        }

        void ClearSelection()
        {
            selectedNodeId = null;
            selectionMarker.Call("clear_selection");
            PreviewRoute(null);
            details!.Root.Hide();
        }

        bool IsReachable(BlackFlowSpireNode node, IReadOnlyDictionary<int, BlackFlowSpireTravelRoute> availableRoutes) =>
            canLead && !BlackFlowSpireRuntime.IsTraveling && !progress.PendingNodeId.HasValue
            && progress.HuntPhase == BlackFlowSpireHuntPhase.None && !progress.PortalStepZeroPending
            && availableRoutes.TryGetValue(node.Id, out var route)
            && progress.ActionPointsRemaining >= route.ActionPointCost && BlackFlowSpireResidentRules.CanEnter(map, node);

        // GetNodeDecorationModel dims only NotReach. A route over budget is still CanReach.
        Color IconColor(int id, IReadOnlyDictionary<int, BlackFlowSpireTravelRoute> availableRoutes) =>
            id == map.PositionNodeId || availableRoutes.ContainsKey(id) ? Colors.White : new Color(0.532f, 0.532f, 0.532f);

        void PreviewMovement(BlackFlowSpireProcessedPart? part)
        {
            var previewRoutes = BlackFlowSpireTravelRules.FindRoutes(map, part, engine.IsOverloaded,
                BlackFlowSpireCollectibleRules.MakesLastPartUseFree(engine.Collectibles));
            foreach (var (id, (backlight, caption, icon)) in reachability)
            {
                backlight.Visible = id != map.PositionNodeId && IsReachable(map.GetNode(id), previewRoutes);
                icon.Modulate = IconColor(id, previewRoutes);
                caption?.Call("set_reachable", backlight.Visible || id == map.PositionNodeId);
            }
            foreach (var (visual, from, to) in roads)
                visual.Call("set_passable", part == null && !engine.IsOverloaded && BlackFlowSpireRoadPresentation.IsPassable(
                    map, progress, map.GetNode(from), map.GetNode(to), previewRoutes, BlackFlowSpireRuntime.IsTraveling));
        }

        void MoveToSelection()
        {
            if (!selectedNodeId.HasValue || !TeamSync.CanTravel(state)) return;
            // Recheck the current rules at confirmation; selection itself never travels.
            var info = BlackFlowSpireNodeInfoPresentation.Get(map, progress, selectedNodeId.Value, !canLead, BlackFlowSpireRuntime.IsTraveling, bossTitle, engine);
            details!.Show(info, map, selectedNodeId.Value);
            if (!info.CanMove) return;
            details.MoveButton.Disabled = true;
            field.Call("set_interaction_enabled", false);
            foreach (var button in buttons.Values) button.Disabled = true;
            TaskHelper.RunSafely(BlackFlowSpireRuntime.Move(selectedNodeId.Value));
        }

        foreach (var node in map.Nodes)
        {
            var view = BlackFlowSpireNodePresentation.GetMapMarker(node, bossTitle, map);
            var occupied = BlackFlowSpireResidentRules.Occupant(map, node.Id) != null;
            var isCurrent = node.Id == map.PositionNodeId;
            var enabled = IsReachable(node, routes);
            var button = new Button
            {
                Name = "Node" + node.Id, Position = Position(node) - new Vector2(80, 40), Size = new Vector2(160, 124),
                Disabled = BlackFlowSpireRuntime.IsTraveling
            };
            MapAssets.ClearButtonStyle(button);
            world.AddChild(button);
            buttons[node.Id] = button;
            var visual = new Control
            {
                Position = new Vector2(40, 0), Size = new Vector2(80, 80), PivotOffset = new Vector2(40, 40),
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            button.AddChild(visual);
            var backlight = Effect(view.IconKey == BlackFlowSpireNodeVisuals.EMPTY ? "reach_empty" : "reach_normal");
            backlight.Visible = enabled && !isCurrent;
            visual.AddChild(backlight);
            var glyph = Glyph(view.IconKey, 80, screen, state);
            visual.AddChild(glyph);
            var icon = glyph.GetChild<Control>(0);
            icon.Modulate = IconColor(node.Id, routes);
            glyph.AddChild(Effect(BlackFlowSpireNodeVisuals.Get(view.IconKey).MapEffect));
            if (!inspection)
            {
                if (entryDistances != null) PlayNodeEntry(visual, glyph, entryDistances[node.Id]);
                else if (prior.Icons.TryGetValue(node.Id, out var previousIcon) && previousIcon != view.IconKey)
                    PlayNodeChange(visual, glyph);
                prior.Icons[node.Id] = view.IconKey;
            }
            TopiaUi.AttachNodeMarker(visual, glyph, map, node.Id);
            if (occupied)
                visual.AddChild(ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/BlackFlowSpireMapBuoy.tscn").Instantiate<Control>());
            var captionText = BlackFlowSpireNodePresentation.CaptionForIcon(view.IconKey);
            Control? caption = null;
            if (!string.IsNullOrWhiteSpace(captionText))
            {
                caption = captionScene.Instantiate<Control>();
                visual.AddChild(caption);
                caption.GetNode<Label>("Row/Name").AddThemeFontOverride("font", MapAssets.Font);
                caption.Call("bind_caption", captionText, node.Completed && !occupied, enabled || isCurrent);
            }
            reachability.Add(node.Id, (backlight, caption, icon));
            void Focus(bool focused)
            {
                visual.Scale = Vector2.One * (focused ? 1.05f : 1);
            }
            button.MouseEntered += () => Focus(true);
            button.MouseExited += () => Focus(false);
            button.FocusEntered += () =>
            {
                Focus(true);
                field.Call("ensure_keyboard_focus", Position(node));
            };
            button.FocusExited += () => Focus(false);
            button.GuiInput += input => field.Call("map_gui_input", input, button);
            var target = node.Id;
            button.Pressed += () => SelectNode(target);
            if (enabled && DefaultFocus == null) DefaultFocus = button;
        }
        // The location marker is independent of selection and is rebuilt only
        // from the saved current position, never from the node being inspected.
        // Use sibling order so both markers stay below detail/modal UI layers.
        world.MoveChild(paths, world.GetChildCount() - 1);
        var currentMarker = ResourceLoader.Load<PackedScene>("res://BlackFlowSpire/Scenes/Map/BlackFlowSpireMapCurrentMarker.tscn").Instantiate<Control>();
        currentMarker.Position = Position(map.GetNode(map.PositionNodeId));
        world.AddChild(currentMarker);
        world.MoveChild(selectionMarker, world.GetChildCount() - 1);
        if (!inspection)
        {
            if (sameRegion && prior.Node != map.PositionNodeId)
                UiSound.Play(screen, "g_ui_markmove_rl6");
            prior.Region = cameraKey;
            prior.Node = map.PositionNodeId;
        }
        foreach (var node in map.Nodes)
        {
            var button = buttons[node.Id];
            foreach (var (dx, dy, direction) in new[] { (-1, 0, Side.Left), (1, 0, Side.Right), (0, 1, Side.Top), (0, -1, Side.Bottom) })
            {
                var neighbor = map.Nodes.FirstOrDefault(candidate => candidate.X == node.X + dx && candidate.Y == node.Y + dy && !buttons[candidate.Id].Disabled);
                var path = (neighbor == null ? button : buttons[neighbor.Id]).GetPath();
                switch (direction)
                {
                    case Side.Left: button.FocusNeighborLeft = path; break;
                    case Side.Right: button.FocusNeighborRight = path; break;
                    case Side.Top: button.FocusNeighborTop = path; break;
                    case Side.Bottom: button.FocusNeighborBottom = path; break;
                }
            }
        }

        details = new NodeDetailsPanel(root, progress, engine, (key, size) => Glyph(key, size, screen, state, details: true), MoveToSelection, () =>
        {
            if (!selectedNodeId.HasValue) return;
            var node = map.GetNode(selectedNodeId.Value);
            var setup = BlackFlowSpireResidentRules.CombatSetupFor(map, node);
            if (BlackFlowSpireNodePresentation.Get(node, map: map).IsMasked || setup == null) return;
            BlackFlowSpireEnemyIntelModal.Open(setup);
        });
        field.Connect("background_clicked", Callable.From(ClearSelection));
        if (inspection || canLead && !TeamSync.IsGuest && progress.ActionPointsRemaining < map.Options.MoveCost
            && progress.HuntPhase == BlackFlowSpireHuntPhase.None && !progress.PortalStepZeroPending)
        {
            var action = new Button { Text = BlackFlowSpireText.Get(inspection ? "UI.ACTION.return" : "UI.ACTION.end") };
            MapAssets.ClearButtonStyle(action);
            action.AddThemeFontOverride("font", MapAssets.Font);
            action.AddThemeFontSizeOverride("font_size", 22);
            action.AddThemeColorOverride("font_color", Ink);
            action.AddThemeColorOverride("font_hover_color", new Color("b9f4ec"));
            root.AddChild(action);
            action.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomRight);
            action.OffsetLeft = -295;
            action.OffsetRight = -45;
            action.OffsetTop = -64;
            action.OffsetBottom = -16;
            action.Pressed += () =>
            {
                if (inspection) BlackFlowSpireRuntime.CloseMap(screen);
                else RunManager.Instance.Abandon();
            };
            DefaultFocus ??= action;
        }
        DefaultFocus ??= buttons[map.PositionNodeId];
        field.Call("configure_camera", worldSize, cameraState);
        if (focusCurrent) field.CallDeferred("ensure_node_visible", Position(map.GetNode(map.PositionNodeId)));
        field.Call("set_interaction_enabled", !BlackFlowSpireRuntime.IsTraveling && progress.HuntPhase == BlackFlowSpireHuntPhase.None && !progress.PortalStepZeroPending);
        if (restoreSelection.HasValue && buttons.ContainsKey(restoreSelection.Value)) SelectNode(restoreSelection.Value);
        if (canLead && progress.HuntPhase != BlackFlowSpireHuntPhase.None)
        {
            DefaultFocus = null;
            HuntUi.Show(root, screen, state);
        }
        else if (canLead && BlackFlowSpirePortalRules.IsStepZeroPending(map, progress))
        {
            DefaultFocus = null;
            BlackFlowSpirePortalUi.ShowStepZero(root, screen, state);
        }
        else if (canLead && BlackFlowSpirePortalRules.IsPending(map, progress))
        {
            DefaultFocus = null;
            field.Call("set_interaction_enabled", false);
            root.AddChild(new BlackFlowSpirePortalUi(state, screen) { Name = "BlackFlowSpirePortal" });
        }
        else if (canLead && BlackFlowSpirePassageRules.IsPending(map, progress))
        {
            DefaultFocus = null;
            field.Call("set_interaction_enabled", false);
            PassageUi.Show(root, screen, state);
        }
        else if (canLead && BlackFlowSpireFloorExitRules.IsPending(map, progress))
        {
            DefaultFocus = null;
            field.Call("set_interaction_enabled", false);
            root.AddChild(new BlackFlowSpireFloorExitUi(state, screen) { Name = "BlackFlowSpireFloorExit" });
        }
        else if (canLead && BlackFlowSpireRestRules.IsPending(map, progress))
        {
            DefaultFocus = null;
            field.Call("set_interaction_enabled", false);
            root.AddChild(new BlackFlowSpireRestUi(state, screen) { Name = "BlackFlowSpireRest" });
        }
        else if (canLead && SacrificeRules.IsPending(map, progress))
        {
            DefaultFocus = null;
            field.Call("set_interaction_enabled", false);
            root.AddChild(new BlackFlowSpireSacrificeUi(state, screen) { Name = "BlackFlowSpireSacrifice" });
        }
        else if (canLead && WishRules.IsPending(map, progress))
        {
            DefaultFocus = null;
            field.Call("set_interaction_enabled", false);
            root.AddChild(new BlackFlowSpireWishUi(state, screen) { Name = "BlackFlowSpireWish" });
        }
        if (!inspection && BlackFlowSpireIncidentRules.IsPending(map, progress))
        {
            DefaultFocus = null;
            field.Call("set_interaction_enabled", false);
            root.FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Disabled;
            root.AddChild(new BlackFlowSpireIncidentUi(state, screen, map.PositionNodeId) { Name = "BlackFlowSpireIncident" });
        }
        var expeditionPending = ExpeditionRules.IsPending(map, progress)
            && (TeamSync.CanOperate || progress.ExpeditionScene == BlackFlowSpireExpeditionScene.Intro);
        if (!expeditionPending || TeamSync.IsGuest && progress.ExpeditionScene != BlackFlowSpireExpeditionScene.Intro) BlackFlowSpireExpeditionUi.Dismiss(screen, choiceOnly: true);
        if (!inspection && (expeditionPending || BlackFlowSpireExpeditionUi.HasNotice(state, progress)))
        {
            DefaultFocus = null;
            field.Call("set_interaction_enabled", false);
            root.AddChild(new BlackFlowSpireExpeditionUi(state, screen, map, progress) { Name = "BlackFlowSpireExpedition" });
        }
        PartsUi.Attach(root, state, screen, inspection, ClearSelection, PreviewMovement);
        TopiaUi.ShowClearBannerIfPending(root, state, map, progress);
        if (TeamSync.IsOnline && !inspection)
        {
            root.AddChild(new BlackFlowSpireTeamMapStatus(state));
            root.AddChild(new BlackFlowSpireTeamEventUi(state, screen, map, progress, () => selectedNodeId, id =>
            {
                if (id is not { } nodeId || !buttons.ContainsKey(nodeId)) { ClearSelection(); return; }
                SelectNode(nodeId);
                var info = BlackFlowSpireNodeInfoPresentation.Get(map, progress, nodeId, false, false, bossTitle, engine);
                PreviewRoute(info.CanMove ? info.Route : null);
            }));
        }
        if (!inspection && EmployRules.IsPending(map, progress))
        {
            field.Call("set_interaction_enabled", false);
            root.FocusBehaviorRecursive = Control.FocusBehaviorRecursiveEnum.Disabled;
            DefaultFocus = null;
            BlackFlowSpireEmployUi.Show(screen, state, map.PositionNodeId);
        }
        else BlackFlowSpireEmployUi.Dismiss(screen);
        ModLocalization.RefreshWithLocale(root, () =>
        {
            if (!GodotObject.IsInstanceValid(root) || !root.IsInsideTree() || BlackFlowSpireRuntime.IsTraveling) return;
            Show(screen, state, inspection, selectedNodeId);
            ActiveScreenContext.Instance.Update();
        });
        root.Call("refresh_layout");
    }

    private static Control Glyph(string key, float size, NMapScreen screen, RunState state, bool details = false)
    {
        var root = new Control { Size = Vector2.One * size, MouseFilter = Control.MouseFilterEnum.Ignore };
        if (key == BlackFlowSpireNodeVisuals.BATTLE_BOSS)
        {
            // Floor three has a forest boss, unrelated to the native act's boss portrait.
            if (state.CurrentActIndex == 2)
            {
                root.AddChild(MapAssets.Image(MapAssets.Icon(key), root.Size));
                return root;
            }
            // Keep native Spine/static boss rendering, but disable every native input target.
            // Movement is handled exclusively by the enclosing Forest button.
            var boss = NBossMapPoint.Create(state.Map.BossMapPoint, screen, state.Act.BossEncounter, state);
            root.AddChild(boss);
            boss.SetAnchorsPreset(Control.LayoutPreset.TopLeft);
            boss.Size = new Vector2(374, 306);
            boss.PivotOffset = Vector2.Zero;
            boss.Scale = Vector2.One * (size / 370);
            boss.Position = (root.Size - boss.Size * boss.Scale) / 2;
            root.Ready += () =>
            {
                boss.Disable();
                boss.State = MapPointState.Traveled;
                boss.MouseFilter = Control.MouseFilterEnum.Ignore;
                boss.FocusMode = Control.FocusModeEnum.None;
                foreach (var control in boss.FindChildren("*", "Control", true, false).OfType<Control>())
                {
                    control.MouseFilter = Control.MouseFilterEnum.Ignore;
                    control.FocusMode = Control.FocusModeEnum.None;
                }
            };
            return root;
        }
        var icon = MapAssets.NodeImage(key, size, details);
        root.AddChild(icon);
        return root;
    }
}
