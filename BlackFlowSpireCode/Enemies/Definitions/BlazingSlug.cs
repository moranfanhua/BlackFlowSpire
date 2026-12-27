using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class BlazingSlug : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1305_mhslim_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLAZING_SLUG.name");
    public override int MinInitialHp => 22;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var spit = SingleTargetAttack("FLAME_SPIT_MOVE", () => 5,
            presentation: attack => attack.WithAttackerAnim("Attack", 20f / 30f));
        spit.FollowUpState = spit;
        return new MonsterMoveStateMachine([spit], spit);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var target in command.Results.SelectMany(hit => hit)
                     .Where(r => r.UnblockedDamage > 0).Select(r => r.Receiver).Distinct())
            await BlackFlowSpireElementalInjuryPower.Inflict<BurnInjuryPower>(choiceContext, target, 350, Creature);
    }
}
