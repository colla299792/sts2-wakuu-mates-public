using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using STS2RitsuLib.Interop;

namespace WakuuPilotDemo;

[ModInitializer(nameof(Initialize))]
public static class Entry
{
    private static Harmony? _harmony;

    public static void Initialize()
    {
        ModTypeDiscoveryHub.RegisterModAssembly(WakuuSettingsRegistration.ModId, typeof(Entry).Assembly);
        WakuuSettingsRegistration.Register();

        _harmony = new Harmony("com.wakuumates.main");
        _harmony.PatchAll(typeof(Entry).Assembly);
        Log.Info("[WakuuMate] Mod initialized with RitsuLib settings.");
    }
}
