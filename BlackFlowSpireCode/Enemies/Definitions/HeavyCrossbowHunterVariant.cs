using BlackFlowSpire.Abstract.Combat;
using STS2RitsuLib.Interop.AutoRegistration;

namespace BlackFlowSpire.Enemies.Definitions;

[RegisterMonster]
public sealed class HeavyCrossbowHunterVariant : HeavyCrossbowHunter
{
    public override string SourceEnemyId => "enemy_1404_msnip_2_b";
    public override EnemyRank Rank => EnemyRank.Normal;
    public override int MinInitialHp => 42;

    internal override string PrefabKey => "enemy_1404_msnip_2";
    protected override int ShotDamage => 16;
}
