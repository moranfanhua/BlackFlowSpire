using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class ToastedRotor : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10150_nsheat_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TOASTED_ROTOR.name");
    public override int MinInitialHp => 34;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    public override float DeathAnimLengthOverride => 40f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spin = new TargetedAttack(this, "SPIN_MOVE", () => 4, BlackFlowSpireEnemyTargetRule.RandomPlayer, 2,
            a => a.WithAttackerAnim("Attack", 11f / 30f).OnlyPlayAnimOnce(), afterSequence: Radiate,
            additionalIntents: [new DebuffIntent()]);
        spin.FollowUpState = spin;
        return new MonsterMoveStateMachine([spin], spin);
    }

    private async Task Radiate()
    {
        // Resolve once after both hits, even when the selected player blocked them.
        if (Creature.CombatState is not { } combat) return;
        var context = new ThrowingPlayerChoiceContext();
        foreach (var player in combat.PlayerCreatures.Where(c => c.IsAlive).OrderBy(c => c.CombatId))
            await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(context, player, 350, Creature);
    }
}
