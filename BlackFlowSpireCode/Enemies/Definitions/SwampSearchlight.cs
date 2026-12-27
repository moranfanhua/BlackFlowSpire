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
public sealed class SwampSearchlight : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1291_dusrch";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SWAMP_SEARCHLIGHT.name");
    public override int MinInitialHp => 62;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var light = new MoveState("LIGHT_MOVE", async targets =>
        {
            var target = targets.Where(c => c.IsAlive).OrderBy(c => c.CombatId).FirstOrDefault();
            if (target == null) return;
            foreach (var dodge in target.Powers.Where(p => p.Id.Entry is "DODGE_POWER" or "EVASION_POWER").ToArray())
                await PowerCmd.Remove(dodge);
            await PowerCmd.Apply<VulnerablePower>(new ThrowingPlayerChoiceContext(), target, 1, Creature, null);
        }, new LightIntent());
        var ram = SingleTargetAttack("RAM_MOVE", () => 14, presentation: a => a.WithAttackerAnim("Attack", 14f / 30f));
        light.FollowUpState = ram;
        ram.FollowUpState = light;
        return new MonsterMoveStateMachine([light, ram], light);
    }

    private sealed class LightIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("ENEMIES.SWAMP_SEARCHLIGHT.light");
    }
}
