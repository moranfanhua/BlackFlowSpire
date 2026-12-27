using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class TiacauhWarrior : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1093_ccsbr";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.TIACAUH_WARRIOR.name");
    public override int MinInitialHp => 34;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override float DeathAnimLengthOverride => 32f / 30f;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash = SingleTargetAttack("SLASH_MOVE", () => 8, presentation: attack => JungleVisuals.Attack(attack, 24, "Sword"));
        var guard = SingleTargetAttack("GUARD_MOVE", () => 6, presentation: attack =>
        {
            JungleVisuals.Attack(attack, 24, "Sword");
            attack.BeforeDamage(() => CreatureCmd.GainBlock(Creature, 6, ValueProp.Unpowered, null));
        }, additionalIntents: [new DefendIntent()]);
        slash.FollowUpState = guard;
        guard.FollowUpState = slash;
        return new MonsterMoveStateMachine([slash, guard], slash);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker == Creature && IsPerformingMove && Creature.IsAlive && FullyBlocked(command))
            await CreatureCmd.GainBlock(Creature, 5, ValueProp.Unpowered, null);
    }
}
