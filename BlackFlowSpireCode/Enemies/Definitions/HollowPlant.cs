using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using BlackFlowSpire.Integration.Adapters;
using BlackFlowSpire.Map.Models;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HollowPlant : BlackFlowSpireEnemyModel
{
    internal const string WaitMoveId = "REVEALED_WAIT_MOVE";
    private BlackFlowSpireDisguiseTarget? _configuredTarget;
    private bool _revealed;

    public static BlackFlowSpireEnemySlot DisguisedAs<T>(string? slot = null) where T : BlackFlowSpireDisguiseTarget =>
        new(ModelDb.GetId<HollowPlant>().ToString(), slot, ModelDb.GetId<T>().ToString());

    internal BlackFlowSpireDisguiseTarget? ActiveDisguise => _revealed ? null : _configuredTarget;

    private ShieldedCub.Guard? _guard;
    internal bool Concealed => ActiveDisguise?.ConcealsActor(this) == true;
    public override bool ShouldAllowTargeting(Creature target) =>
        target != Creature || !Concealed || !Concealment.HasCover(CombatState);

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
        target == Creature && _guard != null ? _guard.Multiplier(dealer, cardSource, cardPlay) : 1m;

    public override Task AfterAttack(PlayerChoiceContext context, AttackCommand command)
    {
        _guard?.Record(Creature, command);
        return Task.CompletedTask;
    }

    internal static bool IsCivilian(Creature creature) =>
        creature.IsAlive && creature.Monster is UrsusCivilian or HollowPlant { ActiveDisguise: UrsusCivilian };

    public override bool ShouldAllowHitting(Creature creature) => creature != Creature || ActiveDisguise is not UrsusCivilian;

    // A blocked enemy hit still exposes a civilian. Unblocked hits use the shared damage cancellation below.
    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource) =>
        target == Creature && ActiveDisguise is UrsusCivilian && dealer?.Side == CombatSide.Enemy
            ? Reveal() : Task.CompletedTask;

    internal string? ConfiguredDisguiseId => _configuredTarget?.Id.ToString();

    public override string SourceEnemyId => BodyKey;
    public override EnemyRank Rank => EnemyRank.Normal;
    internal override string PrefabKey => ActiveDisguise?.PrefabKey ?? BodyKey;
    private const string BodyKey = "enemy_2133_shdopl";
    public override LocString Title => ActiveDisguise?.Title
        ?? ModLocalization.CreateLocString("ENEMIES.HOLLOW_PLANT.name");
    private const int BodyHp = 32;
    public override int MinInitialHp => ActiveDisguise is { MimicInitialHp: true } mask ? mask.MinInitialHp : BodyHp;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;
    public override IEnumerable<string> AssetPaths => base.AssetPaths.Append(EnemyBody.AtlasPath(BodyKey)).Distinct();

    internal void ConfigureDisguise(BlackFlowSpireDisguiseTarget target)
    {
        AssertMutable();
        _configuredTarget = target;
        _guard = target is ShieldedCub ? new ShieldedCub.Guard() : null;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = new MoveState(WaitMoveId, _ => Task.CompletedTask, new SleepIntent());
        wait.FollowUpState = wait;
        // The canonical model is queried for preload intents before a formation supplies its target.
        if (ActiveDisguise is not { } disguise) return new MonsterMoveStateMachine([wait], wait);
        var moves = disguise.BuildDisguiseMoves(this);
        wait.RegisterStates(moves.States);
        return moves;
    }

    protected override NCreatureVisuals TryCreateCreatureVisuals() =>
        ActiveDisguise?.CreateDisguiseVisuals() ?? base.TryCreateCreatureVisuals();

    public override Task AfterAddedToRoom() => ActiveDisguise?.EnterDisguise(this) ?? Task.CompletedTask;

    public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side == CombatSide.Player) _guard?.Reset();
        return ActiveDisguise?.UpdateDisguiseMoves(this, combatState) ?? Task.CompletedTask;
    }

    public override decimal ModifyHpLostAfterOstyLate(Creature target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing) =>
        ActiveDisguise != null && target == Creature && amount >= 1m ? 0m : amount;

    public override Task AfterModifyingHpLostAfterOsty() => Reveal();

    internal Task Reveal()
    {
        if (ActiveDisguise is not { } disguise || MoveStateMachine?.States.GetValueOrDefault(WaitMoveId) is not MoveState wait)
            return Task.CompletedTask;

        // The game calls this only when applying damage changed by this model. Previews only read the modifier.
        _revealed = true;
        _guard = null;
        if (disguise.MimicInitialHp && Creature.IsAlive)
        {
            var fraction = (decimal)Creature.CurrentHp / Creature.MaxHp;
            var maximum = Math.Max(1, (int)decimal.Round((decimal)Creature.MaxHp * BodyHp / disguise.MinInitialHp,
                MidpointRounding.AwayFromZero));
            Creature.SetMaxHpInternal(maximum);
            Creature.SetCurrentHpInternal(decimal.Ceiling(maximum * fraction));
        }
        SetMoveImmediate(wait, forceTransition: true);
        DisguiseVisuals.Reveal(Creature.GetCreatureNode(), this);
        return disguise.LeaveDisguise(this);
    }
}
