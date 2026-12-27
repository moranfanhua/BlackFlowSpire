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
public sealed class MealTerminalPrototype : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10077_mpbarr_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.MEAL_TERMINAL_PROTOTYPE.name");
    public override int MinInitialHp => 56;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override IEnumerable<string> AssetPaths => base.AssetPaths
        .Concat(ModelDb.Monster<HollowPlant>().AssetPaths)
        .Concat(ModelDb.Monster<RunawayRepairAssistant>().AssetPaths).Distinct();

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var summon = new MoveState("SUMMON_MOVE", async _ =>
        {
            await CreatureCmd.TriggerAnim(Creature, "Skill", 27f / 30f);
            var slot = HollowPlant.DisguisedAs<RunawayRepairAssistant>();
            // A revealed assistant still occupies the terminal's single deployment slot.
            if (!Creature.IsAlive || CombatState.Enemies.Any(e => e.IsAlive &&
                    e.Monster is HollowPlant plant && plant.ConfiguredDisguiseId == slot.DisguiseMonsterId)) return;

            var assistant = Stages.Runtime.EncounterFactory.CreateFormationMonster(slot);
            await CreatureCmd.Add(assistant, CombatState);
            Integration.Patches.Combat.BlackFlowSpireBattleWaveLayoutPatch.ArrangeAfterSummon(CombatState);
        }, new SummonIntent());
        var guard = new MoveState("GUARD_MOVE", _ =>
            CreatureCmd.GainBlock(Creature, 10, ValueProp.Unpowered, null), new DefendIntent());
        var spray = AllTargetAttack("SPRAY_MOVE", 8, a => a.WithAttackerAnim("Attack", 20f / 30f));
        summon.FollowUpState = guard;
        guard.FollowUpState = spray;
        spray.FollowUpState = summon;
        return new MonsterMoveStateMachine([summon, guard, spray], summon);
    }
}
