using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class MealTerminal : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10077_mpbarr";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MEAL_TERMINAL.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var summon = new MoveState("SUMMON_MOVE", async _ =>
        {
            await CreatureCmd.TriggerAnim(Creature, "Skill", 27f / 30f);
            await Summon<RepairAssistant>();
        }, new SummonIntent());
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        var spray = AllTargetAttack("SPRAY_MOVE", 6, attack => attack.WithAttackerAnim("Attack", 20f / 30f));
        summon.FollowUpState = guard;
        guard.FollowUpState = spray;
        spray.FollowUpState = summon;
        return new MonsterMoveStateMachine([summon, guard, spray], summon);
    }
}
