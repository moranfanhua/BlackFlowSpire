using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Ui.Common;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class HeavyCrossbowHunter : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1404_msnip_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.HEAVY_CROSSBOW_HUNTER.name");
    public override int MinInitialHp => 38;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int ShotDamage => 15;
    private bool _hidden;
    private EnemyBody? Body => Creature.GetCreatureNode()?.Visuals.Body as EnemyBody;

    // Single-target selection is blocked, but area attacks still hit and reveal the hunter.
    public override bool ShouldAllowTargeting(Creature target) => target != Creature || !_hidden;

    private void SetHidden(bool hidden)
    {
        _hidden = hidden;
        if (Body is { } body) body.Modulate = new Color(body.Modulate, hidden ? 0.35f : 1f);
    }

    internal static void RevealIfAlone(ICombatState combat)
    {
        if (combat.Enemies.Any(c =>
                c.IsHittable && c.Monster is not (HeavyCrossbowHunter { _hidden: true } or DublinnShadowbladeElite { Hidden: true }))) return;
        foreach (var ally in combat.Enemies)
        {
            if (!ally.IsAlive) continue;
            if (ally.Monster is HeavyCrossbowHunter { _hidden: true } hunter) hunter.SetHidden(false);
            if (ally.Monster is DublinnShadowbladeElite { Hidden: true } blade) blade.SetHidden(false);
        }
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var aim = new MoveState("AIM_MOVE", _ =>
        {
            Body?.SetForm("Skill_", "Skill_Begin");
            SetHidden(true);
            RevealIfAlone(CombatState);
            return Task.CompletedTask;
        }, new BuffIntent());
        var shot = new TargetedAttack(this, "SNIPE_MOVE", () => ShotDamage,
            BlackFlowSpireEnemyTargetRule.RandomPlayer, 1, attack =>
            {
                SetHidden(false);
                Body?.SetForm("");
                attack.WithAttackerAnim("Skill_End", 2f / 30f);
            }, afterSequence: () =>
            {
                // A lost target cancels the shot, but also ends the aiming stance.
                if (_hidden) SetHidden(false);
                return Task.CompletedTask;
            }, additionalIntents: [new StatusIntent(1)]);
        var reload = new MoveState("RELOAD_MOVE", _ =>
        {
            Body?.SetForm("");
            return Task.CompletedTask;
        }, new SleepIntent());
        aim.FollowUpState = shot;
        shot.FollowUpState = reload;
        reload.FollowUpState = aim;
        return new MonsterMoveStateMachine([aim, shot, reload], aim);
    }

    public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command) =>
        command.Attacker == Creature && IsPerformingMove && command.SingleTarget is { IsAlive: true } target
            && (target.Player != null || target.PetOwner != null)
            ? CardPileCmd.AddToCombatAndPreview<Dazed>(target, PileType.Discard, 1, null)
            : Task.CompletedTask;

    public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (_hidden && target == Creature && result.UnblockedDamage > 0) SetHidden(false);
        return Task.CompletedTask;
    }

    public override Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (_hidden && Creature.IsAlive && !wasRemovalPrevented && creature != Creature) RevealIfAlone(CombatState);
        return Task.CompletedTask;
    }
}
