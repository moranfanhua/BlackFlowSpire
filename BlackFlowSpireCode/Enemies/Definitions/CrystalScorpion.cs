using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models.Cards;
using BlackFlowSpire.BattleGauges.Definitions;
using BlackFlowSpire.BattleEnvironments.Definitions;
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
public sealed class CrystalScorpion : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_7028_xbscp";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.CRYSTAL_SCORPION.name");
    public override int MinInitialHp => 64;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    private bool _fed;
    private Creature? Prey => CombatState.Enemies.FirstOrDefault(c => c.IsAlive && c.Monster is CrystalBeetle);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var claw = SingleTargetAttack("CLAW_MOVE", () => 6, hits: 2, presentation: a => a.WithAttackerAnim("Attack", 0.35f), additionalIntents: [new DebuffIntent()]);
        var frenzy = SingleTargetAttack("FRENZY_MOVE", () => 4, hits: 4, presentation: a => a.WithAttackerAnim("Attack", 0.35f), additionalIntents: [new DebuffIntent()]);
        var devour = new MoveState("DEVOUR_MOVE", async _ =>
        {
            if (Prey is not { } beetle) return;
            _fed = true;
            int stacks = beetle.GetPower<CrystalShellPower>()?.Amount ?? 0;
            await CreatureCmd.Escape(beetle);
            if (stacks > 0 && Creature.IsAlive)
                await PowerCmd.Apply<CrystalShellPower>(new ThrowingPlayerChoiceContext(), Creature, stacks, Creature, null);
        }, new BuffIntent());
        var choose = new ConditionalBranchState("HUNT");
        choose.AddState(devour, () => !_fed && Prey != null);
        choose.AddState(frenzy, () => _fed || Creature.CurrentHp * 2 <= Creature.MaxHp);
        choose.AddState(claw, () => true);
        claw.FollowUpState = frenzy.FollowUpState = devour.FollowUpState = choose;
        return new MonsterMoveStateMachine([claw, frenzy, devour, choose], claw);
    }

    public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
    {
        if (command.Attacker != Creature || !IsPerformingMove) return;
        foreach (var target in command.Results.SelectMany(hit => hit)
                     .Where(r => r.UnblockedDamage > 0).Select(r => r.Receiver).Distinct())
            await PowerCmd.Apply<FrailPower>(choiceContext, target, 1, Creature, null);
    }
}
