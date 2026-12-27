using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class MercifulTouch : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1220_dzoms_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MERCIFUL_TOUCH.name");
    public override int MinInitialHp => 16;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int Reduction => 3;
    protected virtual int Damage => 7;
    protected virtual int Recoil => 6;
    protected virtual int AttackFrame => 12;

    internal static bool IsReborn(Creature creature) => creature.IsAlive && creature.Monster is MercifulTouch;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<HardCarapacePower>(new ThrowingPlayerChoiceContext(), Creature, Reduction, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var touch = SingleTargetAttack("TOUCH_MOVE", () => Damage,
            presentation: attack => attack.WithAttackerAnim("Attack", AttackFrame / 30f));
        touch.FollowUpState = touch;
        return new MonsterMoveStateMachine([touch], touch);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        if (FullyBlocked(command) && Creature.IsAlive)
        {
            await CreatureCmd.Damage(choiceContext, Creature, Recoil,
                ValueProp.Unblockable | ValueProp.Unpowered, null, null, null);
            return;
        }
        int stacks = 1 + CombatState.Enemies.Count(c => c.IsAlive && c.GetPower<RebirthSupportPower>() != null);
        foreach (var victim in command.Results.SelectMany(hit => hit)
                     .Where(r => r.UnblockedDamage > 0 && r.Receiver.IsAlive).Select(r => r.Receiver).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<NecrosisInjuryPower>(choiceContext, victim, stacks, Creature);
    }
}
