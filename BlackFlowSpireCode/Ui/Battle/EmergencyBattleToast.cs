using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Stages.Runtime;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BlackFlowSpire.Ui.Battle;

internal static class EmergencyBattleToast
{
    private const string NodeName = "BlackFlowSpireEmergencyToast";

    internal static void Register()
    {
        CombatManager.Instance.CombatBegan += Show;
        CombatManager.Instance.CombatEnded += _ => NCombatRoom.Instance?.GetNodeOrNull<Control>(NodeName)?.QueueFree();
    }

    // UIRoguelikePluginRL06.OnGameStart uses pre-entry foresight and the actual encounter.
    private static void Show(CombatState combat)
    {
        if (combat.RunState is not RunState state || !EncounterFactory.TryGet(combat.Encounter, out var setup)
            || setup.Stage is not { } stage || BlackFlowSpireGenerationService.GetActiveMap(state) is not { } map
            || !BlackFlowSpireNodePresentation.ShouldShowEmergency(map, BlackFlowSpireGenerationService.GetProgress(state), stage.Variant)
            || NCombatUi.IsDebugHideTextVfx || NCombatRoom.Instance is not { } room || room.HasNode(NodeName)) return;
        var toast = ResourceLoader.Load<PackedScene>($"res://BlackFlowSpire/Scenes/Ui/{NodeName}.tscn").Instantiate<Control>();
        ModLocalization.BindStaticText(toast);
        room.AddChild(toast);
    }
}
