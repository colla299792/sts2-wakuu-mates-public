using STS2RitsuLib;
using STS2RitsuLib.Settings;
using STS2RitsuLib.Utils.Persistence;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Characters;
using MegaCrit.Sts2.Core.Saves;

namespace WakuuPilotDemo;

public enum WakuuModePreset
{
    WakuuMates,
    AllWakuu
}

public sealed class WakuuSettings
{
    public WakuuModePreset DefaultMode { get; set; } = WakuuModePreset.WakuuMates;

    public int DefaultTeammateCount { get; set; } = 3;

    public bool EnableWakuuMode { get; set; } = true;

    public bool DebugLog { get; set; }

    public Dictionary<int, string>? TeammateCharacterIds { get; set; } = [];

    internal CharacterModel ResolveTeammateCharacter(int teammateNumber, IReadOnlyList<CharacterModel> unlockedCharacters)
    {
        if (TeammateCharacterIds?.TryGetValue(teammateNumber, out string? characterId) == true)
        {
            CharacterModel? character = unlockedCharacters.FirstOrDefault(candidate => candidate.Id.Entry == characterId);
            if (character != null)
            {
                return character;
            }
        }

        return ModelDb.Character<Ironclad>();
    }
}

internal static class WakuuSettingsRegistration
{
    public const string ModId = "WakuuMates";
    private const string SettingsKey = "settings";

    public static WakuuSettings Current =>
        RitsuLibFramework.GetDataStore(ModId).Get<WakuuSettings>(SettingsKey);

    public static void Debug(string message)
    {
        if (Current.DebugLog)
        {
            Log.Debug($"[WakuuMate] {message}");
        }
    }

    public static void Register()
    {
        using (RitsuLibFramework.BeginModDataRegistration(ModId))
        {
            RitsuLibFramework.GetDataStore(ModId).Register(
                key: SettingsKey,
                fileName: "settings.json",
                scope: SaveScope.Global,
                defaultFactory: () => new WakuuSettings(),
                autoCreateIfMissing: true);
        }

        var modeBinding = new ModSettingsValueBinding<WakuuSettings, WakuuModePreset>(
            ModId,
            SettingsKey,
            SaveScope.Global,
            settings => settings.DefaultMode,
            (settings, value) => settings.DefaultMode = value);
        var teammateCountBinding = new ModSettingsValueBinding<WakuuSettings, int>(
            ModId,
            SettingsKey,
            SaveScope.Global,
            settings => settings.DefaultTeammateCount,
            (settings, value) => settings.DefaultTeammateCount = value);
        var enabledBinding = new ModSettingsValueBinding<WakuuSettings, bool>(
            ModId,
            SettingsKey,
            SaveScope.Global,
            settings => settings.EnableWakuuMode,
            (settings, value) => settings.EnableWakuuMode = value);
        var debugBinding = new ModSettingsValueBinding<WakuuSettings, bool>(
            ModId,
            SettingsKey,
            SaveScope.Global,
            settings => settings.DebugLog,
            (settings, value) => settings.DebugLog = value);

        RitsuLibFramework.RegisterModSettings(ModId, page => page
            .WithTitle(ModSettingsText.Literal("假如我的队友都是瓦库"))
            .WithModDisplayName(ModSettingsText.Literal("瓦库队友"))
            .AddSection("start", section => section
                .WithTitle(ModSettingsText.Literal("新模式"))
                .AddEnumChoice(
                    "default_mode",
                    ModSettingsText.Literal("默认模式"),
                    modeBinding,
                    mode => ModSettingsText.Literal(mode == WakuuModePreset.WakuuMates ? "队友都是瓦库" : "全员瓦库"))
                .AddIntSlider(
                    "default_teammate_count",
                    ModSettingsText.Literal("瓦库队友数量"),
                    teammateCountBinding,
                    minValue: 1,
                    maxValue: 3)
                .AddToggle(
                    "enable_wakuu_mode",
                    ModSettingsText.Literal("启用瓦库模式入口"),
                    enabledBinding)
                .AddToggle(
                    "debug_log",
                    ModSettingsText.Literal("调试日志"),
                    debugBinding))
            .AddSection("teammates", section =>
            {
                section.WithTitle(ModSettingsText.Literal("队友角色"));
                for (int teammateNumber = 1; teammateNumber <= 3; teammateNumber++)
                {
                    AddTeammateCharacterSetting(section, teammateNumber);
                }
            }));
    }

    private static void AddTeammateCharacterSetting(ModSettingsSectionBuilder section, int teammateNumber)
    {
        var binding = new ModSettingsValueBinding<WakuuSettings, string>(
            ModId,
            SettingsKey,
            SaveScope.Global,
            settings => ModelDb.Contains(typeof(Ironclad))
                ? settings.ResolveTeammateCharacter(teammateNumber, GetUnlockedCharacters()).Id.Entry
                : ModelDb.GetId<Ironclad>().Entry,
            (settings, value) => (settings.TeammateCharacterIds ??= [])[teammateNumber] = value);

        section.AddDynamicChoice(
            $"teammate_{teammateNumber}_character",
            ModSettingsText.Literal($"队友 {teammateNumber}"),
            binding,
            () => GetUnlockedCharacters()
                .Select(character => new ModSettingsChoiceOption<string>(
                    character.Id.Entry, ModSettingsText.LocString(character.Title, character.Id.Entry)))
                .ToArray());
    }

    private static CharacterModel[] GetUnlockedCharacters()
    {
        // RitsuLib also evaluates dynamic choices during registration, before the game models are loaded.
        return ModelDb.Contains(typeof(Ironclad))
            ? SaveManager.Instance.GenerateUnlockStateFromProgress().Characters.ToArray()
            : [];
    }
}
