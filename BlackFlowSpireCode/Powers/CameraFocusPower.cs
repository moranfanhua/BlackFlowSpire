using System.Runtime.CompilerServices;
using BlackFlowSpire.Enemies.Definitions;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using STS2RitsuLib.Interop.AutoRegistration;
using STS2RitsuLib.Scaffolding.Content;

namespace BlackFlowSpire.Powers;

[RegisterPower]
public sealed class CameraFocusPower : ModPowerTemplate
{
    private static readonly ConditionalWeakTable<ICombatState, Camera> Cameras = new();

    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
    public override string CustomIconPath => ModelDb.Power<FocusPower>().PackedIconPath;
    public override string CustomBigIconPath => ModelDb.Power<FocusPower>().ResolvedBigIconPath;
    public override LocString Title => ModLocalization.CreateLocString("POWERS.CAMERA_FOCUS.title");
    public override LocString Description
    {
        get
        {
            var actor = IsMutable ? Owner?.Monster : null;
            var text = ModLocalization.CreateLocString(actor switch
            {
                FreeSpiritedDummy => "POWERS.CAMERA_FOCUS.dummy",
                AntagonistActor => "POWERS.CAMERA_FOCUS.antagonist",
                ProtagonistActor => "POWERS.CAMERA_FOCUS.protagonist",
                IntuitiveDesigner => "POWERS.CAMERA_FOCUS.designer",
                _ => "POWERS.CAMERA_FOCUS.recordist"
            });
            if (actor is IntuitiveDesigner designer) text.Add("Reduction", designer.Reduction);
            var camera = IsMutable && Owner?.CombatState is { } state ? Cameras.GetOrCreateValue(state) : null;
            text.Add("Current", Seat(camera?.Current));
            text.Add("Next", Seat(camera?.Next));
            return text;
        }
    }

    private static string Seat(Creature? actor) => actor?.Name ?? ModLocalization.CreateLocString("POWERS.CAMERA_FOCUS.empty").GetFormattedText();

    internal static bool InFrame(Creature actor) => actor.CombatState is { } state &&
        Cameras.TryGetValue(state, out var camera) && camera.Current == actor;

    public override Task AfterApplied(Creature? applier, CardModel? cardSource)
    {
        Cameras.GetOrCreateValue(CombatState).Refresh(CombatState);
        return Task.CompletedTask;
    }

    public override Task AfterCreatureAddedToCombat(Creature creature)
    {
        if (creature.IsEnemy) Cameras.GetOrCreateValue(CombatState).Refresh(CombatState);
        return Task.CompletedTask;
    }

    public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side,
        IReadOnlyList<Creature> participants, ICombatState combatState)
    {
        if (side != CombatSide.Player) return Task.CompletedTask;
        Cameras.GetOrCreateValue(combatState).Advance(combatState);
        return Owner.Monster is FreeSpiritedDummy dummy ? dummy.UpdateFocus(choiceContext) : Task.CompletedTask;
    }

    // All actors in a wave share one cursor. Keep the old seat until the next round even if it dies.
    private sealed class Camera
    {
        private readonly List<Creature> _seats = [];
        private int _index;
        private int? _round;

        private static bool Active(Creature actor) => actor.IsAlive && actor.CombatState != null;
        public Creature? Current => _seats.Count > 0 && Active(_seats[_index]) ? _seats[_index] : null;
        public Creature? Next => _seats.Skip(_index + 1).Concat(_seats.Take(_index + 1)).FirstOrDefault(Active);

        public void Refresh(ICombatState state)
        {
            if (!_seats.Any(Active))
            {
                _seats.Clear();
                _index = 0;
                // A wave arriving during the enemy turn has not shown its first seat to players yet.
                _round = state.CurrentSide == CombatSide.Player ? state.RoundNumber : null;
            }
            foreach (var enemy in state.Enemies.Where(Active))
                if (!_seats.Contains(enemy)) _seats.Add(enemy);
        }

        public void Advance(ICombatState state)
        {
            Refresh(state);
            if (_round.HasValue && _round != state.RoundNumber && Next is { } next)
                _index = _seats.IndexOf(next);
            _round = state.RoundNumber;
        }
    }
}
