using HarmonyLib;
using MegaCrit.Sts2.Core.Logging;

namespace WakuuPilotDemo;

internal static class DemoPatchTarget
{
    internal static bool Has(Type type, string method, Type[] parameters, params string[] fields)
    {
        if (AccessTools.Method(type, method, parameters) != null
            && fields.All(field => AccessTools.Field(type, field) != null))
        {
            return true;
        }

        Log.Error($"[WakuuMate] Missing target or required field for {type.Name}.{method}. Skipping patch.");
        return false;
    }
}
