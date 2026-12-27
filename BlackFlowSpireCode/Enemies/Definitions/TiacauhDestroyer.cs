using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TiacauhDestroyer : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1097_cclmbjk";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TIACAUH_DESTROYER.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var hit = SingleTargetAttack("HEAVY_MOVE", () => 10,
            presentation: cmd => cmd.WithAttackerAnim("Attack", 43f / 30f));
        var smash = SingleTargetAttack("DEMOLISH_MOVE", () => 14, presentation: cmd =>
        {
            cmd.WithAttackerAnim("Attack_Down", 43f / 30f);
            cmd.BeforeDamage(() => cmd.SingleTarget is { Block: > 0 } victim
                ? CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), victim, Math.Min(5, victim.Block), Creature)
                : Task.CompletedTask);
        }, additionalIntents: [new ShatterIntent()]);
        hit.FollowUpState = smash;
        smash.FollowUpState = hit;
        return new MonsterMoveStateMachine([hit, smash], hit);
    }

    private sealed class ShatterIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.TIACAUH_DESTROYER.shatter");
    }
}
