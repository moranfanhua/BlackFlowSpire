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
public sealed class BlastDevotee : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10047_shrknt_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLAST_DEVOTEE.name");
    public override int MinInitialHp => 50;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var charge = new MoveState("CHARGE_MOVE", async _ =>
        {
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("Fuse_", "Charge");
            await PowerCmd.Apply<OffBalancePower>(new ThrowingPlayerChoiceContext(), Creature,
                OffBalancePower.Threshold, Creature, null);
        }, new BuffIntent());
        var blast = new TargetedAttack(this, "BLAST_MOVE", () => 18, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Blast", 22f / 30f), splashDamage: () => 8,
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

    public override async Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var victim in command.Results.SelectMany(hit => hit).Where(r => r.UnblockedDamage > 0)
                     .Select(r => r.Receiver).Where(c => c.IsAlive && c.Player != null).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(context, victim, 350, Creature);
    }
}
