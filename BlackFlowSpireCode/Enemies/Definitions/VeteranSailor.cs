using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class VeteranSailor : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10043_sailor_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.VETERAN_SAILOR.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _momentum;

    internal async Task OnTeleported()
    {
        if (_momentum || !Creature.IsAlive) return;
        _momentum = true;
        if (Creature.GetCreatureNode() is { } node) await node.RefreshIntents();
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState Strike(string id, int damage) => PursuitAttack(id, () => damage, () => _momentum ? 5 : 0,
            a => a.WithAttackerAnim("Attack", 0.5f), () => _momentum = false);
        var cut = Strike("CUT_MOVE", 9);
        var dash = Strike("DASH_MOVE", 13);
        cut.FollowUpState = dash;
        dash.FollowUpState = cut;
        return new MonsterMoveStateMachine([cut, dash], cut);
    }
}
