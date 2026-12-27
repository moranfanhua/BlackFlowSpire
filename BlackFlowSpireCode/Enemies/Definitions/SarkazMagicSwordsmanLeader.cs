using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class SarkazMagicSwordsmanLeader : SarkazReserve
{
    public override string SourceEnemyId => "enemy_1075_dmgswd_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SARKAZ_MAGIC_SWORDSMAN_LEADER.name");
    public override int MinInitialHp => 48;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var wait = StandbyMove();
        var slash = SingleTargetAttack(SarkazMagicSwordsman.Slash, () => 13, presentation: SarkazVisuals.Slash);
        var wave = AllTargetAttack("SWORD_WAVE_MOVE", 10, SarkazVisuals.Slash);
        slash.FollowUpState = wave;
        wave.FollowUpState = slash;
        return new MonsterMoveStateMachine([wait, slash, wave], wait);
    }
}
