using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

internal static class WakuuCardSelection
{
    private static readonly Dictionary<ulong, IDisposable> SelectorScopes = [];

    public static void EnsureRunSelectors(IEnumerable<Player> players)
    {
        if (!WakuuMode.IsActive)
        {
            return;
        }

        foreach (Player player in players)
        {
            if (WakuuMode.Controls(player) && !SelectorScopes.ContainsKey(player.NetId))
            {
                SelectorScopes.Add(
                    player.NetId,
                    RunManager.Instance.CardSelectorStack.UseSelector(player, new VakuuCardSelector()));
                WakuuSettingsRegistration.Debug(
                    $"Installed the Vakuu card and reward selector for player {player.NetId}.");
            }
        }
    }

    public static void Clear()
    {
        foreach (IDisposable selectorScope in SelectorScopes.Values.Reverse())
        {
            selectorScope.Dispose();
        }

        SelectorScopes.Clear();
    }
}
