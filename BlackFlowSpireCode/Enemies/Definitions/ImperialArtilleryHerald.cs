using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class ImperialArtilleryHerald : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1112_emppnt_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.IMPERIAL_ARTILLERY_HERALD.name");
    public override int MinInitialHp => 78;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        static void Fire(AttackCommand attack) => attack.WithAttackerAnim("Attack", 10f / 30f);

        uint? markedId = null;
        var intent = new MarkIntent(this);
        var mark = new MoveState("MARK_MOVE", _ =>
        {
            // Only the marking action snapshots HP. Later healing cannot redirect the shell.
            markedId = intent.LockedTarget?.CombatId;
            return Task.CompletedTask;
        }, intent);
        var shell = new TargetedAttack(this, "SHELL_MOVE", () => 18, BlackFlowSpireEnemyTargetRule.RandomPlayer,
            1, Fire, splashDamage: () => 8, fixedTarget: () => markedId);
        var barrage = AllTargetAttack("BARRAGE_MOVE", 9, Fire);
        mark.FollowUpState = shell;
        shell.FollowUpState = barrage;
        barrage.FollowUpState = mark;
        return new MonsterMoveStateMachine([mark, shell, barrage], mark);
    }

    private sealed class MarkIntent(ImperialArtilleryHerald actor) : DebuffIntent, ILockedIntent
    {
        public Creature? LockedTarget
        {
            get
            {
                if (actor.Creature?.CombatState is not { } combat) return null;
                var id = EnemyTargeting.HighestHealthBySeat(TargetedAttack.PlayerSeats(combat)
                    .Where(c => c.CombatState == combat && c.IsHittable && c.CombatId.HasValue)
                    .Select(c => (c.CombatId!.Value, c.CurrentHp)));
                return id.HasValue ? combat.GetCreature(id) : null;
            }
        }

        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            if (LockedTarget is not { } target) return ModLocalization.CreateLocString("UI.TARGETED_ATTACK.lost");
            var text = ModLocalization.CreateLocString("ENEMIES.IMPERIAL_ARTILLERY_HERALD.mark");
            text.Add("Target", target.Name);
            return text;
        }
    }
}
