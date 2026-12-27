using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class GuerrillaFighter : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1078_sotisc";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.GUERRILLA_FIGHTER.name");
    public override int MinInitialHp => 32;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int Damage => 8;
    protected virtual int PursuitDamage => 4;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var strike = PursuitAttack("STRIKE_MOVE", () => Damage,
            () => Creature.GetPowerAmount<StrengthPower>() > 0 ? PursuitDamage : 0,
            attack => JungleVisuals.Attack(attack, 12, "Strike"));
        strike.FollowUpState = strike;
        return new MonsterMoveStateMachine([strike], strike);
    }

    public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource) =>
        power is StrengthPower && power.Owner == Creature && Creature.IsAlive && Creature.GetCreatureNode() is { } node
            ? node.RefreshIntents() : Task.CompletedTask;
}
