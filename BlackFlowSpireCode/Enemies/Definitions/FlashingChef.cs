using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class FlashingChef : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_10229_agactr_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.FLASHING_CHEF.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var inspire = new MoveState("INSPIRE_MOVE", async _ =>
        {
            foreach (var ally in actor.CombatState.Enemies.Where(c => c != actor.Creature && c.IsHittable)
                         .OrderBy(c => c.CombatId).ToArray())
            {
                await CreatureCmd.GainBlock(ally, 6, ValueProp.Unpowered, null);
                if (!ally.HasPower<KnifeFlourishPower>())
                    await PowerCmd.Apply<KnifeFlourishPower>(new ThrowingPlayerChoiceContext(), ally, 1, actor.Creature, null);
            }
        }, new BuffIntent(), new DefendIntent());
        var cut = actor.SingleTargetAttack("CUT_MOVE", () => 4, hits: 3,
            presentation: a => a.WithAttackerAnim("Attack", 22f / 30f));
        inspire.FollowUpState = cut;
        cut.FollowUpState = inspire;
        return new MonsterMoveStateMachine([inspire, cut], inspire);
    }
}
