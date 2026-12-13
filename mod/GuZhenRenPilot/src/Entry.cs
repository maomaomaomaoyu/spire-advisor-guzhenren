using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Nodes;

namespace GuZhenRenPilot;

[ModInitializer(nameof(Init))]
public static class Entry
{
    public const string ModId = "GuZhenRenPilot";

    public static void Init()
    {
        new Harmony(ModId).PatchAll();
        Log.Info("[GuZhenRenPilot] initialized");
    }
}

[HarmonyPatch(typeof(NRun), nameof(NRun._Process))]
internal static class GameProcessPatch
{
    [HarmonyPostfix]
    private static void Postfix()
    {
        PilotController.Tick();
    }
}
