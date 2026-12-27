using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Powers;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public class CabbageSeed : BlackFlowSpireEnemyModel
{
    public override string SourceEnemyId => "enemy_10065_ftzlc";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.CABBAGE_SEED.name");
    public override int MinInitialHp => 14;
    public override int MaxInitialHp => MinInitialHp;
    public override bool HasDeathSfx => false;

    protected virtual int RamDamage => 4;
    protected virtual int ExplosionDamage => 7;
    internal bool Ignited { get; private set; }

    internal async Task Ignite(Creature source)
    {
        if (Ignited || !Creature.IsAlive) return;
        Ignited = true;
        (Creature.GetCreatureNode()?.Visuals.Body as EnemyBody)?.SetForm("2_", "Skill");
        await PowerCmd.Apply<SlugExplosionPower>(new ThrowingPlayerChoiceContext(), Creature, ExplosionDamage, source, null);
    }

    protected override NCreatureVisuals TryCreateCreatureVisuals()
    {
        var visuals = base.TryCreateCreatureVisuals();
        if (Ignited) visuals.GetNode<EnemyBody>("Visuals").SetForm("2_");
        return visuals;
    }

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        var ram = SingleTargetAttack("RAM_MOVE", () => RamDamage,
            presentation: attack => attack.WithAttackerAnim("Attack", 18f / 30f));
        ram.FollowUpState = ram;
        return new MonsterMoveStateMachine([ram], ram);
    }
}
