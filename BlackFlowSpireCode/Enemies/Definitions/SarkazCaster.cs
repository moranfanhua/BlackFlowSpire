using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazCaster : BlackFlowSpireDisguiseTarget
{
    public override string SourceEnemyId => "enemy_1022_dmage";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_CASTER.name");
    public override int MinInitialHp => 42;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected internal override MonsterMoveStateMachine BuildDisguiseMoves(BlackFlowSpireEnemyModel actor)
    {
        var intent = new ShacklesIntent(actor);
        var bind = new MoveState("SHACKLES_MOVE", _ => intent.Cast(), intent);
        var strong = actor.SingleTargetAttack("STRONG_CURSE_MOVE", () => 12,
            presentation: attack => attack.WithAttackerAnim("Attack", 1f));
        var curse = actor.SingleTargetAttack("CURSE_MOVE", () => 8,
            presentation: attack => attack.WithAttackerAnim("Attack", 1f));
        bind.FollowUpState = strong;
        strong.FollowUpState = curse;
        curse.FollowUpState = bind;
        return new MonsterMoveStateMachine([bind, strong, curse], bind);
    }

    protected internal override async Task LeaveDisguise(BlackFlowSpireEnemyModel actor)
    {
        foreach (var player in actor.Creature.CombatState!.PlayerCreatures)
            foreach (var power in player.GetPowerInstances<ShacklesPower>().Where(p => p.Applier == actor.Creature).ToArray())
                await PowerCmd.Remove(power);
    }

    private sealed class ShacklesIntent(BlackFlowSpireEnemyModel actor) : DebuffIntent, ILockedIntent
    {
        private uint? _target;
        private int _casts;
        public Creature? LockedTarget => actor.Creature.CombatState?.GetCreature(_target) is { IsHittable: true } c ? c : null;

        public void LockTarget()
        {
            if (_target.HasValue || actor.Creature is not { CombatState: { } combat, CombatId: uint id }) return;
            var random = TargetedAttack.TargetRandom(combat, id, "SHACKLES_MOVE", _casts);
            _target = EnemyTargeting.Select(combat.PlayerCreatures.Where(c => c.IsHittable && c.CombatId.HasValue)
                .Select(c => (c.CombatId!.Value, c.CurrentHp)), BlackFlowSpireEnemyTargetRule.RandomPlayer, random);
        }

        protected override LocString GetIntentDescription(IEnumerable<Creature> targets, Creature owner)
        {
            if (LockedTarget is not { } target) return ModLocalization.CreateLocString("UI.TARGETED_ATTACK.lost");
            var text = ModLocalization.CreateLocString("ENEMIES.SARKAZ_CASTER.shackles");
            text.Add("Target", target.Name);
            return text;
        }

        public async Task Cast()
        {
            _casts++;
            var target = LockedTarget;
            _target = null;
            if (target == null) return;
            var caster = actor.Creature;
            var body = caster.GetCreatureNode()?.Visuals.Body as EnemyBody;
            body?.SetForm("Skill_", "Skill_Begin");
            await Cmd.CustomScaledWait(26f / 30f, 26f / 30f);
            await PowerCmd.Apply<ShacklesPower>(new ThrowingPlayerChoiceContext(), target, 2, caster, null);
            if (body != null && Godot.GodotObject.IsInstanceValid(body) &&
                !target.GetPowerInstances<ShacklesPower>().Any(p => p.Applier == caster))
                body.SetForm("", "Skill_End");
        }
    }
}
