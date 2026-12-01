using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;

namespace WakuuPilotDemo;

// Keep the teammate's balance in the same row as the name and combat counters.
[HarmonyPatch(typeof(NMultiplayerPlayerState), nameof(NMultiplayerPlayerState._Ready))]
internal static class NMultiplayerPlayerStateTeammateGoldPatch
{
    private static bool Prepare() => DemoPatchTarget.Has(typeof(NMultiplayerPlayerState),
        nameof(NMultiplayerPlayerState._Ready), []);

    private static void Postfix(NMultiplayerPlayerState __instance)
    {
        var player = __instance.Player;
        if (!WakuuMode.IsTeammate(player.NetId)
            || __instance.GetNodeOrNull<HBoxContainer>("TopInfoContainer") is not { } row)
        {
            return;
        }

        var gold = new HBoxContainer
        {
            Name = "WakuuTeammateGold",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter
        };
        gold.AddThemeConstantOverride("separation", 4);
        gold.AddChild(new TextureRect
        {
            Texture = GD.Load<Texture2D>("res://images/packed/sprite_fonts/gold_icon.png"),
            CustomMinimumSize = new Vector2(18, 18),
            SelfModulate = StsColors.gold,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            MouseFilter = Control.MouseFilterEnum.Ignore
        });

        var amount = new Label
        {
            Name = "Amount",
            MouseFilter = Control.MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center
        };
        amount.AddThemeColorOverride("font_color", StsColors.gold);
        amount.AddThemeColorOverride("font_outline_color", Colors.Black);
        amount.AddThemeConstantOverride("outline_size", 4);
        amount.AddThemeFontSizeOverride("font_size", 20);
        gold.AddChild(amount);
        row.AddChild(gold);
        if (row.GetNodeOrNull<Control>("PotionSpacer") is { } potionSpacer)
        {
            row.MoveChild(gold, potionSpacer.GetIndex());
        }

        void UpdateAmount() => amount.Text = player.Gold.ToString();
        player.GoldChanged += UpdateAmount;
        gold.TreeExiting += () => player.GoldChanged -= UpdateAmount;
        UpdateAmount();
    }
}
