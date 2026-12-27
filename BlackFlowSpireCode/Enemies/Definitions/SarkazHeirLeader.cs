using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.ValueProps;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazHeirLeader : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_1222_dpvt_2";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_HEIR_LEADER.name");
    public override int MinInitialHp => 46;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var slash = SingleTargetAttack("SLASH_MOVE", () => 11, presentation: a => a.WithAttackerAnim("Attack", 35f / 30f));
        var guard = new MoveState("GUARD_MOVE", _ => CreatureCmd.GainBlock(Creature, 8, ValueProp.Unpowered, null),
            new DefendIntent());
        slash.FollowUpState = guard;
        guard.FollowUpState = slash;
        return new MonsterMoveStateMachine([slash, guard], slash);
    }

    private bool _reborn;

    public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source,
        bool wasRemovalPrevented, float deathAnimLength)
    {
        if (creature != Creature || wasRemovalPrevented || _reborn) return;
        _reborn = true;
        await DeployOnDeath(ModelDb.Monster<MercifulTouch>());
    }
}
