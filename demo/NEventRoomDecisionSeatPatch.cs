using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Ancients;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

// Target: NEventRoom.OptionButtonClicked(EventOption, int). Requirement: R4. Verified game version: v0.113.1.
// Purpose: Keep non-shared player events available one seat at a time before leaving the room.
[HarmonyPatch(typeof(NEventRoom), nameof(NEventRoom.OptionButtonClicked), [typeof(EventOption), typeof(int)])]
internal static class NEventRoomDecisionSeatPatch
{
    private static readonly FieldInfo? RoomEventField = AccessTools.Field(typeof(NEventRoom), "_event");
    private static readonly FieldInfo? LayoutEventField = AccessTools.Field(typeof(NEventLayout), "_event");
    private static readonly FieldInfo? AncientEventField = AccessTools.Field(typeof(NAncientEventLayout), "_ancientEvent");
    private static readonly MethodInfo? RefreshEventStateMethod = AccessTools.Method(
        typeof(NEventRoom),
        "RefreshEventState",
        [typeof(EventModel)]);
    private static readonly MethodInfo? SetTitleMethod = AccessTools.Method(
        typeof(NEventRoom),
        "SetTitle",
        [typeof(MegaCrit.Sts2.Core.Localization.LocString)]);
    private static bool Prepare()
    {
        bool targetsFound = DemoPatchTarget.Has(
                typeof(NEventRoom),
                nameof(NEventRoom.OptionButtonClicked),
                [typeof(EventOption), typeof(int)])
            && RoomEventField != null
            && LayoutEventField != null
            && AncientEventField != null
            && RefreshEventStateMethod != null
            && SetTitleMethod != null
            && DemoPatchTarget.Has(
                typeof(EventSynchronizer),
                nameof(EventSynchronizer.GetEventForPlayer),
                [typeof(Player)]);

        if (!targetsFound)
        {
            Log.Error("[WakuuMate] Event seat switching is missing a required UI target. Event-room refresh is disabled.");
        }

        return targetsFound;
    }

    private static bool Prefix(EventOption option)
    {
        if (!WakuuMode.IsActive || !option.IsProceed)
        {
            return true;
        }

        EventModel? nextEvent = RunManager.Instance.EventSynchronizer.Events
            .FirstOrDefault(eventModel => !eventModel.IsFinished);
        if (nextEvent?.Owner == null)
        {
            return true;
        }

        WakuuDecisionSeat.Select(nextEvent.Owner);
        return false;
    }

    internal static void RefreshForPlayer(NEventRoom room, Player player)
    {
        if (!WakuuMode.IsActive || room.Layout is not { } layout)
        {
            return;
        }

        EventModel selectedEvent = RunManager.Instance.EventSynchronizer.GetEventForPlayer(player);
        EventModel? previousEvent = RoomEventField?.GetValue(room) as EventModel;
        if (previousEvent == null || ReferenceEquals(previousEvent, selectedEvent))
        {
            return;
        }

        if (RefreshEventStateMethod == null || SetTitleMethod == null || RoomEventField == null || LayoutEventField == null)
        {
            Log.Error("[WakuuMate] Event seat switching could not refresh the current event UI.");
            return;
        }

        Action<EventModel>? stateChangedHandler = Delegate.CreateDelegate(
            typeof(Action<EventModel>),
            room,
            RefreshEventStateMethod) as Action<EventModel>;
        if (stateChangedHandler == null)
        {
            Log.Error("[WakuuMate] Event seat switching could not bind the event refresh callback.");
            return;
        }
        previousEvent.StateChanged -= stateChangedHandler;
        selectedEvent.StateChanged += stateChangedHandler;

        RoomEventField.SetValue(room, selectedEvent);
        LayoutEventField.SetValue(layout, selectedEvent);
        SetTitleMethod.Invoke(room, [selectedEvent.Title]);
        RefreshEventStateMethod.Invoke(room, [selectedEvent]);

        if (selectedEvent is AncientEventModel ancientEvent && layout is NAncientEventLayout ancientLayout)
        {
            RefreshAncientDialogue(ancientEvent, ancientLayout);
        }
    }

    private static void RefreshAncientDialogue(
        AncientEventModel ancientEvent,
        NAncientEventLayout layout)
    {
        if (AncientEventField == null || ancientEvent.Owner == null)
        {
            Log.Error("[WakuuMate] Ancient event seat switch could not update the dialogue owner.");
            return;
        }

        AncientEventField.SetValue(layout, ancientEvent);

        ModelId characterId = ancientEvent.Owner.Character.Id;
        AncientStats? stats = SaveManager.Instance.Progress.GetStatsForAncient(ancientEvent.Id);
        int characterVisits = stats?.GetVisitsAs(characterId) ?? 0;
        int totalVisits = stats?.TotalVisits ?? 0;
        IEnumerable<AncientDialogue> validDialogues = ancientEvent.DialogueSet.GetValidDialogues(
            characterId,
            characterVisits,
            totalVisits,
            !ancientEvent.AnyCharacterDialogueBlacklist.Contains(ancientEvent.Owner.Character));
        AncientDialogue? dialogue = Rng.Chaotic.NextItem(validDialogues);
        if (dialogue == null)
        {
            Log.Error($"[WakuuMate] No dialogue was available for ancient event {ancientEvent.Id} and player {ancientEvent.Owner.NetId}.");
            return;
        }

        foreach (AncientDialogueLine line in dialogue.Lines)
        {
            line.LineText?.Add("Act1Name", ancientEvent.Owner.RunState.Acts[0].Title);
        }

        layout.ClearDialogue();
        layout.SetDialogue(dialogue.Lines);
        layout.OnSetupComplete();
    }
}
