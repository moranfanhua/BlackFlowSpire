using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class Elbert : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_2143_shwksc";
    public override EnemyRank Rank => EnemyRank.Boss;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.ELBERT.name");
    public override int MinInitialHp => 168;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int CurseDamage => 12;
    protected virtual int BlinkBlock => 15;
    protected virtual int BlinkFrames => 90;
    protected virtual int BurstDamage => 13;
    protected virtual int StaffStrength => 2;
    internal virtual bool IncreasingFirebrand => false;

    public override Task AfterAddedToRoom() =>
        PowerCmd.Apply<FirebrandPower>(new ThrowingPlayerChoiceContext(), Creature, 1, Creature, null);

    private Task ReleaseFirebrand() => Creature.GetPower<FirebrandPower>()?.Advance() ?? Task.CompletedTask;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var curse = new TargetedAttack(this, "CURSE_MOVE", () => CurseDamage, BlackFlowSpireEnemyTargetRule.RandomPlayer,
            1, attack => attack.WithAttackerAnim("Attack", 23f / 30f)) { BeforeSequence = ReleaseFirebrand };
        var blink = new MoveState("BLINK_MOVE", async _ =>
        {
            await ReleaseFirebrand();
            if (!Creature.IsAlive) return;
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.Play("Skill_Begin");
            await Cmd.CustomScaledWait(0.5f, BlinkFrames / 30f);
            (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.Play("Appear");
            await CreatureCmd.GainBlock(Creature, BlinkBlock, ValueProp.Unpowered, null);
        }, new DefendIntent());
        var burst = new MoveState("BURST_MOVE", async _ =>
        {
            await ReleaseFirebrand();
            if (Creature.IsAlive)
                await DamageCmd.Attack(BurstDamage).FromMonster(this).WithAttackerAnim("Attack", 23f / 30f).Execute(null);
        }, new SingleAttackIntent(BurstDamage));
        curse.FollowUpState = blink;
        blink.FollowUpState = burst;
        burst.FollowUpState = curse;
        return new MonsterMoveStateMachine([curse, blink, burst], curse);
    }

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented) return;
        Creature.GetPower<FirebrandPower>()?.Cancel();
        var allies = CombatState.Enemies.Where(c => c != Creature && c.IsAlive).OrderBy(c => c.CombatId).ToArray();
        if (allies.Length == 0) return;
        FirebrandVisuals.LeaveStaff(Creature);
        await PowerCmd.Apply<StrengthPower>(choiceContext, allies, StaffStrength, Creature, null);
    }
}
