using BlackFlowSpire.Abstract.Combat;
using BlackFlowSpire.Ui.Common;
using MegaCrit.Sts2.Core.Localization;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class ScorchCore : ScorchVine
{
    public override string SourceEnemyId => "enemy_10067_ftsjc_2";
    public override EnemyRank Rank => EnemyRank.Elite;
    public override LocString Title => ModLocalization.CreateLocString("ENEMIES.SCORCH_CORE.name");
    public override int MinInitialHp => 54;
    protected override int BurstDamage => 16;
    protected override int LashDamage => 10;
    protected override int BurnAmount => 350;
    protected override string HeatDescriptionKey => "ENEMIES.SCORCH_CORE.heat";

    protected override async Task IgnitePlants()
    {
        var plants = CombatState.Enemies.Where(c => c.IsAlive).OrderBy(c => c.CombatId)
            .Select(c => c.Monster).OfType<CabbageGrass>().Where(plant => !plant.Ignited).Take(2).ToArray();
        foreach (var plant in plants) await plant.Ignite(Creature);
    }
}
