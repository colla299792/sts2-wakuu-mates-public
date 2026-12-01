using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Potions;

namespace WakuuPilotDemo;

// Anchor the native menu to the scaled teammate potion icon and draw it above the player frames.
[HarmonyPatch(typeof(NPotionPopup), nameof(NPotionPopup._Ready))]
internal static class NPotionPopupTeammatePositionPatch
{
    private static FieldInfo? _activeHoverTips;

    private static bool Prepare()
    {
        _activeHoverTips = AccessTools.Field(typeof(NHoverTipSet), "_activeHoverTips");
        return DemoPatchTarget.Has(typeof(NPotionPopup), nameof(NPotionPopup._Ready), [], "_holder");
    }

    private static void Postfix(NPotionPopup __instance, NPotionHolder ____holder)
    {
        if (!NPotionHolderTeammateActionsPatch.IsTeammateDisplayHolder(____holder))
        {
            return;
        }

        __instance.TopLevel = true;
        var viewport = __instance.GetViewport();
        void PlacePopup()
        {
            var icon = ____holder.GetGlobalRect();
            var visible = __instance.GetCanvasTransform().AffineInverse() * __instance.GetViewportRect();
            Vector2 desired = icon.End + new Vector2(16, 6);
            Vector2 min = visible.Position + new Vector2(8, 8);
            Vector2 max = (visible.End - __instance.Size - new Vector2(8, 8)).Max(min);
            __instance.GlobalPosition = desired.Clamp(min, max);

            if (__instance.GetNodeOrNull<Control>("%HoverTipBounds") is { } bounds
                && _activeHoverTips?.GetValue(null) is Dictionary<Control, NHoverTipSet> tips
                && tips.TryGetValue(bounds, out var tip))
            {
                tip.SetAlignment(bounds, HoverTipAlignment.Right);
            }
        }

        PlacePopup();
        viewport.SizeChanged += PlacePopup;
        __instance.TreeExiting += () => viewport.SizeChanged -= PlacePopup;
    }
}
