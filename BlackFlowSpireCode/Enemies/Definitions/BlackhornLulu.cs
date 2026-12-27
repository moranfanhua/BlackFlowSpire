using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class BlackhornLulu : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10144_xdelk_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.BLACKHORN_LULU.name");
    public override int MinInitialHp => 90;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    internal const int BreakThreshold = 22;
    private const string Charge = "CHARGE_MOVE";
    private const string Wrestle = "WRESTLE_MOVE";
    private EnemyBody? Body => Creature.GetCreatureNode()?.Visuals.Body as EnemyBody;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var charge = new MoveState(Charge, async _ =>
        {
            Body?.SetForm("Skill_", "Skill_Begin");
            await PowerCmd.Apply<OffBalancePower>(new ThrowingPlayerChoiceContext(), Creature, BreakThreshold, Creature, null);
        }, new BuffIntent());
        var attack = new TargetedAttack(this, Wrestle, () => 22, BlackFlowSpireEnemyTargetRule.RandomPlayer, 1,
            a => a.WithAttackerAnim("Skill_End", 15f / 30f), additionalIntents: [new DisplaceIntent()])
        {
            BeforeSequence = () => EndCharge(false)
        };
        charge.FollowUpState = attack;
        attack.FollowUpState = charge;
        return new MonsterMoveStateMachine([charge, attack], charge);
    }

    private async Task EndCharge(bool interrupted)
    {
        Body?.SetForm("", interrupted ? "Skill_Break" : null);
        await PowerCmd.Remove<OffBalancePower>(Creature);
    }

    internal async Task Interrupt(Func<IReadOnlyList<Creature>, Task>? stunMove = null)
    {
        if (!Creature.HasPower<OffBalancePower>()) return;
        await EndCharge(true);
        await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), Creature, 10,
            ValueProp.Unpowered | ValueProp.Unblockable, null, null);
        if (Creature.IsAlive)
            await CreatureCmd.Stun(Creature, stunMove ?? (_ => Task.CompletedTask), Charge);
    }

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power,
        decimal amount, Creature? applier, CardModel? cardSource)
    {
        if (amount <= 0 || power.Owner != Creature || !PlunderPower.IsControl(power) ||
            !Creature.HasPower<OffBalancePower>()) return;
        await PowerCmd.Remove(power);
        await Interrupt();
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (!IsPerformingMove || command.Attacker != Creature || NextMove.Id != Wrestle) return;
        foreach (var target in command.Results.SelectMany(hit => hit).Select(r => r.Receiver).Distinct())
            if (target.IsPlayer && target.IsAlive)
                await PowerCmd.Apply<DisplacedPower>(choiceContext, target, 1, Creature, null);
    }

    private sealed class DisplaceIntent : DebuffIntent
    {
        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner) =>
            ModLocalization.CreateLocString("POWERS.DISPLACED.description");
    }
}
