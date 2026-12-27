using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SpecialAgent : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1049_eagent";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SPECIAL_AGENT.name");
    public override int MinInitialHp => 40;

    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        Creature? victim = null;
        var stab = new TargetedAttack(actor, "STAB_MOVE", () => 9, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            attack =>
            {
                victim = attack.SingleTarget;
                attack.WithAttackerAnim("Attack", 16f / 30f);
            },
            afterSequence: async () =>
            {
                var target = victim;
                victim = null;
                if (target is { IsAlive: true })
                    await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), target, 1, actor.Creature, null);
            }, additionalIntents: [new DebuffIntent()]);
        var flurry = actor.SingleTargetAttack("FLURRY_MOVE", () => 5, hits: 2,
            presentation: attack => attack.WithAttackerAnim("Attack", 16f / 30f));
        stab.FollowUpState = flurry;
        flurry.FollowUpState = stab;
        return new MonsterMoveStateMachine([stab, flurry], stab);
    }
}
