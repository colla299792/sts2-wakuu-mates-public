using System.Reflection;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

internal static class WakuuMerchantSeat
{
    private static readonly MethodInfo? SetInventory = AccessTools.PropertySetter(typeof(NMerchantRoom), nameof(NMerchantRoom.Inventory));
    private static readonly MethodInfo? BlitzTeardown = AccessTools.Method(typeof(NBlitzMerchantButton), "Teardown", []);
    private static readonly MethodInfo? BlitzShowRed = AccessTools.Method(typeof(NBlitzMerchantButton), "ShowRed", []);
    private static readonly FieldInfo? BlitzCompleted = AccessTools.Field(typeof(NBlitzMerchantButton), "_hasSwitchedToGreen");
    private static readonly FieldInfo? BlitzGreenTween = AccessTools.Field(typeof(NBlitzMerchantButton), "_greenTween");

    internal static bool Show(NMerchantRoom room, Player player)
    {
        if (MerchantSynchronizerDecisionPurchasePatch.IsPurchasing || player.Creature.IsDead)
        {
            return false;
        }

        NMerchantInventory previous = room.Inventory;
        if (ReferenceEquals(previous.Inventory?.Player, player))
        {
            return true;
        }

        if (SetInventory == null || previous.GetParent() is not { } parent || room.SceneFilePath.Length == 0)
        {
            Log.Error("[WakuuMate] Could not find the merchant inventory scene or setter.");
            return false;
        }

        if (room.MerchantButton is NBlitzMerchantButton
            && (BlitzTeardown == null || BlitzShowRed == null || BlitzCompleted == null || BlitzGreenTween == null))
        {
            Log.Error("[WakuuMate] Could not find the Blitz merchant button bindings.");
            return false;
        }

        MerchantInventory stock = RunManager.Instance.MerchantSynchronizer.GetInventoryFor(player);
        Node template = PreloadManager.Cache.GetScene(room.SceneFilePath).Instantiate();
        NMerchantInventory? replacement = template.GetNodeOrNull<NMerchantInventory>("%Inventory");
        if (replacement == null)
        {
            template.Free();
            Log.Error("[WakuuMate] The merchant scene did not contain an inventory.");
            return false;
        }

        replacement.GetParent().RemoveChild(replacement);
        template.Free();
        replacement.Name = $"WakuuMerchantInventory{player.NetId}";
        replacement.Hide();
        parent.AddChild(replacement);
        try
        {
            replacement.MouseFilter = Control.MouseFilterEnum.Ignore;
            replacement.Initialize(stock, MerchantRoom.Dialogue);
            AddBalance(replacement, player);
        }
        catch (Exception exception)
        {
            replacement.QueueFree();
            parent.RemoveChild(replacement);
            NGame.Instance?.SetScreenShakeTarget(room);
            Log.Error($"[WakuuMate] Could not display the shop for seat {player.NetId}. {exception}");
            return false;
        }

        bool wasOpen = previous.IsOpen;
        if (wasOpen)
        {
            previous.Close();
        }

        parent.MoveChild(replacement, previous.GetIndex());
        SetInventory.Invoke(room, [replacement]);
        previous.QueueFree();
        parent.RemoveChild(previous);
        room.MerchantButton.IsLocalPlayerDead = false;
        if (room.MerchantButton is NBlitzMerchantButton blitzButton)
        {
            BlitzTeardown!.Invoke(blitzButton, null);
            if (BlitzCompleted!.GetValue(blitzButton) is true)
            {
                (BlitzGreenTween!.GetValue(blitzButton) as Tween)?.Kill();
                BlitzCompleted.SetValue(blitzButton, false);
                BlitzShowRed!.Invoke(blitzButton, null);
            }
            blitzButton.Setup(stock);
            if (stock.BlitzChoicesRemaining <= 0)
            {
                blitzButton.CompleteShop();
            }
        }

        NGame.Instance?.SetScreenShakeTarget(room);
        replacement.Show();
        if (wasOpen)
        {
            room.OpenInventory();
        }
        return true;
    }

    internal static void AddBalance(NMerchantInventory screen, Player player)
    {
        var balance = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        screen.AddChild(balance);
        balance.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopRight);
        balance.OffsetLeft = -320;
        balance.OffsetRight = -32;
        balance.OffsetTop = 70;
        balance.AddThemeFontSizeOverride("font_size", 25);
        balance.AddThemeConstantOverride("outline_size", 6);

        void UpdateBalance() => balance.Text = LocIsChinese()
            ? $"席位 {player.NetId}  ·  {player.Gold} 金币"
            : $"Seat {player.NetId}  ·  {player.Gold} gold";
        void UpdateVisibility() => balance.Visible = ActiveScreenContext.Instance.IsCurrent(screen);
        player.GoldChanged += UpdateBalance;
        ActiveScreenContext.Instance.Updated += UpdateVisibility;
        screen.TreeExiting += () =>
        {
            player.GoldChanged -= UpdateBalance;
            ActiveScreenContext.Instance.Updated -= UpdateVisibility;
        };
        UpdateBalance();
        UpdateVisibility();
    }

    private static bool LocIsChinese() => MegaCrit.Sts2.Core.Localization.LocManager.Instance.Language == "zhs";
}
