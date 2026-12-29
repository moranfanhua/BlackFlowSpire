using System.Text.Json;
using BlackFlowSpire.Map.Exploration;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Stages;
using BlackFlowSpire.Topia;

namespace BlackFlowSpire.Tests;

public sealed class EmergencyBattleToastTests
{
    private static BlackFlowSpireMap Map(bool revealed) => new()
    {
        PositionNodeId = 1,
        Nodes = [new() { Id = 2, Kind = BlackFlowSpireNodeKind.Combat,
            Content = BlackFlowSpireNodeContent.EliteCombat, Revealed = revealed }]
    };

    [Theory]
    [InlineData(false, BlackFlowSpireBattleVariant.Emergency, true)]
    [InlineData(true, BlackFlowSpireBattleVariant.Emergency, false)]
    [InlineData(false, BlackFlowSpireBattleVariant.Normal, false)]
    [InlineData(false, BlackFlowSpireBattleVariant.Boss, false)]
    public void RequiresHiddenForesightAndActualEmergency(bool revealed, BlackFlowSpireBattleVariant variant, bool expected)
    {
        var map = Map(revealed);
        var progress = new BlackFlowSpireExplorationProgress
        {
            HiddenBattleNodeId = BlackFlowSpireNodePresentation.HiddenBattleAtDeparture(map, 2),
            PendingNodeId = 2
        };
        map.PositionNodeId = 2;
        map.GetNode(2).Visited = map.GetNode(2).Revealed = true;
        var saved = JsonSerializer.Deserialize<BlackFlowSpireExplorationProgress>(JsonSerializer.Serialize(progress))!;
        Assert.Equal(expected, BlackFlowSpireNodePresentation.ShouldShowEmergency(map, saved, variant));
        saved.HuntPhase = BlackFlowSpireHuntPhase.InBattle;
        Assert.False(BlackFlowSpireNodePresentation.ShouldShowEmergency(map, saved, variant));
        saved.HuntPhase = BlackFlowSpireHuntPhase.None;
        saved.PendingNodeId = 1;
        Assert.False(BlackFlowSpireNodePresentation.ShouldShowEmergency(map, saved, variant));
    }

    [Fact]
    public void MaskedCombatCountsEvenWhenRevealedButNotWhenOccupied()
    {
        var map = Map(true);
        map.Topia = new()
        {
            PractopiaId = BlackFlowSpireTopiaCatalog.AllPractopias.First(p => p.Type == "rogue_6_weather_9").Id,
            AffectedNodeIds = [2]
        };
        Assert.Equal(2, BlackFlowSpireNodePresentation.HiddenBattleAtDeparture(map, 2));
        map.RoamingResidents.Add(new() { NodeId = 2 });
        Assert.Null(BlackFlowSpireNodePresentation.HiddenBattleAtDeparture(map, 2));
    }
}
