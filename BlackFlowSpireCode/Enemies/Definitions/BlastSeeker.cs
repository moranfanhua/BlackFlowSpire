using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class BlastSeeker : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10047_shrknt";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLAST_SEEKER.name");
    public override int MinInitialHp => 65;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal const string Charge = "CHARGE_MOVE";

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var charge = new MoveState(Charge, async _ =>
        {
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Fuse_", "Charge");
            await PowerCmd.Apply<OffBalancePower>(new ThrowingPlayerChoiceContext(), Creature,
                OffBalancePower.Threshold, Creature, null);
        }, new BuffIntent());
        var blast = new TargetedAttack(this, "BLAST_MOVE", () => 22, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Blast", 30f / 30f), splashDamage: () => 9,
            afterSequence: async () =>
            {
                if (!Creature.IsAlive) return;
                await PowerCmd.Remove<OffBalancePower>(Creature);
                (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("");
            }, additionalIntents: [new DebuffIntent()]);
        charge.FollowUpState = blast;
        blast.FollowUpState = charge;
        return new MonsterMoveStateMachine([charge, blast], charge);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var victim in command.Results.SelectMany(hit => hit).Select(hit => hit.Receiver)
                     .Where(c => c.IsAlive && c.Player != null).Distinct())
            await BlastBurnPower.Inflict(choiceContext, victim, Creature, 2);
    }
}
