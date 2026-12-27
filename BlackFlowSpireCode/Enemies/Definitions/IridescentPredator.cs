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
public sealed class IridescentPredator : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1433_dsbasi_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.IRIDESCENT_PREDATOR.name");
    public override int MinInitialHp => 35;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ICombatState, Reserve> Shells = new();
    private sealed class Reserve { public int Count = 2; }

    internal static bool Consume(ICombatState combat)
    {
        var reserve = Shells.GetOrCreateValue(combat);
        if (reserve.Count == 0) return false;
        reserve.Count--;
        return true;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bite = SingleTargetAttack("BITE_MOVE", () => 8, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var chase = SingleTargetAttack("CHASE_MOVE", () => 9, hits: 1, presentation: a => a.WithAttackerAnim("Attack", 0.35f));
        var heal = new MoveState("FEED_MOVE", async _ =>
        {
            if (Creature.CurrentHp < Creature.MaxHp && Consume(CombatState)) await CreatureCmd.Heal(Creature, 10);
        }, new HealIntent());
        var choose = new ConditionalBranchState("FEED_OR_CHASE");
        choose.AddState(heal, () => Creature.CurrentHp < Creature.MaxHp && Shells.GetOrCreateValue(CombatState).Count > 0);
        choose.AddState(chase, () => true);
        bite.FollowUpState = choose;
        heal.FollowUpState = chase.FollowUpState = bite;
        return new MonsterMoveStateMachine([bite, choose, heal, chase], bite);
    }
}
