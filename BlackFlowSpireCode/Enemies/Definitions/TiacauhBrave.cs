using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TiacauhBrave : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1095_ccripr";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TIACAUH_BRAVE.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 36f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Animate(AttackCommand attack) => JungleVisuals.Attack(attack, 10, "Rend", "Rush");
        var rend = SingleTargetAttack("REND_MOVE", () => 7, presentation: Animate);
        var rush = SingleTargetAttack("RUSH_MOVE", () => 4, hits: 2, presentation: Animate);
        rend.FollowUpState = rush;
        rush.FollowUpState = rend;
        return new MonsterMoveStateMachine([rend, rush], rend);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        if (command.Results.SelectMany(hit => hit).FirstOrDefault(r => r.UnblockedDamage > 0)?.Receiver is { IsAlive: true } target)
            await PowerCmd.Apply<FrailPower>(choiceContext, target, 1, Creature, null);
    }
}
