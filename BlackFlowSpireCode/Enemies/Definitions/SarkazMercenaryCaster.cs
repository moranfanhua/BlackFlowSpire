using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.BattleDevices.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazMercenaryCaster : BlackFlowSpireEnemyModel, IOriginiumPulseReceiver
{
    public override string SourceEnemyId => "enemy_1085_sotiwz_3";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_MERCENARY_CASTER.name");
    public override int MinInitialHp => 33;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _charged;
    private decimal BurstDamage() => _charged ? 14 : 11;

    public async Task AbsorbPulse()
    {
        if (_charged) return;
        _charged = true;
        if (NCombatRoom.Instance?.GetCreatureNode(Creature) is { } node)
        {
            (node.Visuals.Body as EnemyBody)?.Play("Idle_2");
            await node.RefreshIntents();
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var bolt = SingleTargetAttack("BOLT_MOVE", () => 6, presentation: attack => attack.WithAttackerAnim(null, 0));
        var chant = new MoveState("CHANT_MOVE", _ => Task.CompletedTask, new UnknownIntent());
        var burst = new MoveState("BURST_MOVE", async _ =>
        {
            await DamageCmd.Attack(BurstDamage()).FromMonster(this).WithAttackerAnim(null, 0).Execute(null);
            _charged = false;
            (NCombatRoom.Instance?.GetCreatureNode(Creature)?.Visuals.Body as EnemyBody)?.Play("Idle");
        }, new SingleAttackIntent(BurstDamage));
        bolt.FollowUpState = chant;
        chant.FollowUpState = burst;
        burst.FollowUpState = bolt;
        return new MonsterMoveStateMachine([bolt, chant, burst], bolt);
    }
}
