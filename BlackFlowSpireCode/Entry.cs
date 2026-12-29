using System.Reflection;
using BlackFlowSpire.Audio;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Integration.Patches;
using BlackFlowSpire.Multiplayer;
using BlackFlowSpire.Persistence;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Battle;
using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib;
using STS2RitsuLib.Interop;

namespace BlackFlowSpire;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    public const string ModId = "BlackFlowSpire";
    private static bool _initialized;
    public static Logger Logger { get; private set; } = null!;

    public static void Initialize()
    {
        if (_initialized) return;
        Logger = RitsuLibFramework.CreateLogger(ModId);
        ModLocalization.AttachLocaleManager();
        ModTypeDiscoveryHub.RegisterModAssembly(ModId, Assembly.GetExecutingAssembly());
        RunStore.Register();
        BlackFlowSpireCollectibleReward.Register();
        BlackFlowSpirePartReward.Register();
        TeamSync.Register();
        BattleWaves.Register();
        EmergencyBattleToast.Register();
        NaturalCardGain.Register();
        RitsuLibFramework.RegisterHealHookListener(new CollectibleHealing());
        BlackFlowSpireMusicDirector.RegisterAssets();
        ApplyHarmonyPatches(Assembly.GetExecutingAssembly());
        Logger.Info("BlackFlowSpire ready: select the mode from the Play screen.");
        _initialized = true;
    }

    private static void ApplyHarmonyPatches(Assembly assembly)
    {
        var harmony = new Harmony(ModId);
        var failed = 0;
        foreach (var type in AccessTools.GetTypesFromAssembly(assembly))
        {
            try
            {
                // Match Harmony.PatchAll so ordinary Prepare methods are not treated as patch hooks.
                if (!type.HasHarmonyAttribute()) continue;
                harmony.CreateClassProcessor(type).Patch();
            }
            catch (Exception ex)
            {
                failed++;
                Logger.Warn($"[BlackFlowSpire] Harmony patch {type.FullName ?? type.Name} failed: {ex}");
            }
        }

        if (failed > 0)
            Logger.Warn($"[BlackFlowSpire] {failed} Harmony patch class(es) failed to apply.");
    }
}
