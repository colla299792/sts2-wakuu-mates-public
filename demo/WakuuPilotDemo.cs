using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace WakuuPilotDemo;

internal static class WakuuPilotDemo
{
    private const int MaxCardsPerTurn = 13;

    public static async Task RunTurnAsync(
        PlayerChoiceContext choiceContext,
        ICombatState combatState,
        Player player)
    {
        if (!WakuuMode.IsActive || !WakuuMode.Controls(player))
        {
            return;
        }

        int cardsPlayed = 0;

        try
        {
            using (RunManager.Instance.CardSelectorStack.PushSelector(player, new VakuuCardSelector()))
            {
                while (cardsPlayed < MaxCardsPerTurn
                    && !CombatManager.Instance.IsOverOrEnding
                    && !CombatManager.Instance.IsPlayerReadyToEndTurn(player))
                {
                    CardModel? card = PileType.Hand.GetPile(player).Cards.FirstOrDefault(candidate => candidate.CanPlay());
                    if (card == null)
                    {
                        break;
                    }

                    Creature? target = PickTarget(card, combatState, player);
                    WakuuSettingsRegistration.Debug(
                        $"Autoplaying {card.Id} for player {player.NetId} with target {target?.ToString() ?? "none"}.");
                    await card.SpendResources();
                    await CardCmd.AutoPlay(
                        choiceContext,
                        card,
                        target,
                        AutoPlayType.Default,
                        skipXCapture: true);
                    cardsPlayed++;
                }
            }

            if (cardsPlayed == MaxCardsPerTurn)
            {
                Log.Warn($"[WakuuMate] Pilot demo reached the {MaxCardsPerTurn}-card turn limit for player {player.NetId}.");
            }
        }
        catch (Exception exception)
        {
            Log.Error($"[WakuuMate] Pilot demo failed during player {player.NetId}'s turn after playing {cardsPlayed} cards. {exception}");
        }

        if (CombatManager.Instance.IsOverOrEnding
            || CombatManager.Instance.IsPlayerReadyToEndTurn(player))
        {
            return;
        }

        PlayerCombatState? playerCombatState = player.PlayerCombatState;
        if (playerCombatState == null)
        {
            Log.Warn($"[WakuuMate] Pilot demo could not end player {player.NetId}'s turn because its combat state was cleared.");
            return;
        }

        try
        {
            RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
                new EndPlayerTurnAction(player, playerCombatState.TurnNumber));
        }
        catch (Exception exception)
        {
            Log.Error($"[WakuuMate] Pilot demo could not queue the end-turn action for player {player.NetId}. {exception}");
        }
    }

    private static Creature? PickTarget(CardModel card, ICombatState combatState, Player player)
    {
        return card.TargetType switch
        {
            TargetType.AnyEnemy => combatState.HittableEnemies.FirstOrDefault(),
            TargetType.AnyAlly => player.RunState.Rng.CombatTargets.NextItem(
                combatState.Allies.Where(creature =>
                    creature.IsAlive
                    && creature.IsPlayer
                    && creature != player.Creature)),
            TargetType.AnyPlayer => player.Creature,
            _ => null
        };
    }
}
