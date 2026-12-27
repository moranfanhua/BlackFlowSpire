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
public sealed class SaintStatue : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10091_hlsttu";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SAINT_STATUE.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override float DeathAnimLengthOverride => 1.2f;
    internal override bool RetreatWhenAlone => true;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var ward = new MoveState("WARD_MOVE", async _ =>
        {
            foreach (var ally in CombatState.Enemies.Where(c => c.IsAlive && c != Creature).OrderBy(c => c.CombatId).ToArray())
                await CreatureCmd.GainBlock(ally, Math.Min(10, ally.MaxHp / 10), ValueProp.Unpowered, null);
        }, new WardIntent());
        ward.FollowUpState = ward;
        return new MonsterMoveStateMachine([ward], ward);
    }

    private sealed class WardIntent : DefendIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.SAINT_STATUE.ward");
    }
}
