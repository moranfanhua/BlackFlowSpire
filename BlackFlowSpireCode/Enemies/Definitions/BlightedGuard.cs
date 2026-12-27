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
public sealed class BlightedGuard : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1392_dhshld";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLIGHTED_GUARD.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterDeath(PlayerChoiceContext context, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature == Creature && !wasRemovalPrevented) BlightedFang.Pollute(CombatState, 2);
        return Task.CompletedTask;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bash = new TargetedAttack(this, "BASH_MOVE", () => 9, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Attack", 0.4f), additionalIntents: [new DebuffIntent()])
        {
            BeforeSequence = () => PowerCmd.Apply<TauntedPower>(new ThrowingPlayerChoiceContext(),
                CombatState.PlayerCreatures.Where(c => c.IsAlive).ToArray(), 1, Creature, null)
        };
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        bash.FollowUpState = guard;
        guard.FollowUpState = bash;
        return new MonsterMoveStateMachine([bash, guard], bash);
    }
}
