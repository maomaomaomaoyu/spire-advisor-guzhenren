using System.Reflection;
using Godot;
using MegaCrit.Sts2.Core.AutoSlay.Helpers;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.Events;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.CardSelection;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace GuZhenRenPilot;

internal static class PilotLoop
{
    private static readonly Rng Rng = new(0x475A52);
    private static ulong _finishedShopRoom;

    public static string LastAction { get; set; } = "ready";

    public static async Task RunOneStepAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        if (CombatManager.Instance?.IsInProgress == true)
        {
            await HandleCombatStepAsync(ct);
            return;
        }

        if (NOverlayStack.Instance?.Peek() is Node overlay)
        {
            if (await HandleOverlayAsync(overlay, ct))
            {
                return;
            }
        }

        var runState = RunManager.Instance?.DebugOnlyGetState();
        if (runState is null)
        {
            LastAction = "waiting for a run";
            await Task.Delay(300, ct);
            return;
        }

        var roomType = runState.CurrentRoom?.RoomType ?? RoomType.Unassigned;
        switch (roomType)
        {
            case RoomType.Event:
                if (await HandleEventStepAsync(runState, ct)) return;
                break;
            case RoomType.Shop:
                if (await HandleShopStepAsync(runState, ct)) return;
                break;
            case RoomType.RestSite:
                if (await HandleRestSiteStepAsync(runState, ct)) return;
                break;
            case RoomType.Treasure:
                if (await HandleTreasureStepAsync(ct)) return;
                break;
        }

        if (NMapScreen.Instance is { IsOpen: true } mapScreen)
        {
            await HandleMapStepAsync(runState, mapScreen, ct);
            return;
        }

        LastAction = $"waiting in {roomType}";
        await Task.Delay(250, ct);
    }

    private static async Task HandleCombatStepAsync(CancellationToken ct)
    {
        var runState = RunManager.Instance!.DebugOnlyGetState();
        var player = LocalContext.GetMe(runState)!;
        var combatState = CombatManager.Instance!.DebugOnlyGetState();
        var playerState = player.PlayerCombatState;

        if (combatState is null || playerState?.Phase != PlayerTurnPhase.Play)
        {
            LastAction = "waiting for combat input";
            await Task.Delay(120, ct);
            return;
        }

        var playableCards = PileType.Hand.GetPile(player).Cards
            .Where(card => card.CanPlay(out _, out _))
            .OrderByDescending(card => GuZhenRenPolicy.ScoreCombatCard(card, player, combatState))
            .ToList();

        if (playableCards.Count == 0)
        {
            LastAction = $"ending turn {playerState.TurnNumber}";
            PlayerCmd.EndTurn(player, canBackOut: false);
            await Task.Delay(180, ct);
            return;
        }

        var card = playableCards[0];
        var target = GuZhenRenPolicy.SelectTarget(card, combatState);
        LastAction = $"play {card.GetType().Name}";
        await CardCmd.AutoPlay(new BlockingPlayerChoiceContext(), card, target);
        await Task.Delay(140, ct);
    }

    private static async Task<bool> HandleOverlayAsync(Node overlay, CancellationToken ct)
    {
        if (overlay is NRewardsScreen rewardsScreen)
        {
            await HandleRewardsAsync(rewardsScreen, ct);
            return true;
        }

        if (overlay is NCardRewardSelectionScreen cardRewardScreen)
        {
            await HandleCardRewardAsync(cardRewardScreen, ct);
            return true;
        }

        var handlerName = overlay.GetType().Name switch
        {
            "NDeckUpgradeSelectScreen" => "DeckUpgradeScreenHandler",
            "NDeckTransformSelectScreen" => "DeckTransformScreenHandler",
            "NDeckEnchantSelectScreen" => "DeckEnchantScreenHandler",
            "NDeckCardSelectScreen" => "DeckCardSelectScreenHandler",
            "NSimpleCardSelectScreen" => "SimpleCardSelectScreenHandler",
            "NChooseACardSelectionScreen" => "ChooseACardScreenHandler",
            "NChooseABundleSelectionScreen" => "ChooseABundleScreenHandler",
            "NChooseARelicSelection" => "ChooseARelicScreenHandler",
            "NCrystalSphereScreen" => "CrystalSphereScreenHandler",
            _ => null
        };

        if (handlerName is null)
        {
            return false;
        }

        LastAction = $"resolve {overlay.GetType().Name}";
        await InvokeBuiltInScreenHandlerAsync(handlerName, ct);
        return true;
    }

    private static async Task HandleRewardsAsync(NRewardsScreen screen, CancellationToken ct)
    {
        var player = LocalContext.GetMe(RunManager.Instance!.DebugOnlyGetState())!;
        var buttons = UiHelper.FindAll<NRewardButton>(screen)
            .Where(button => button.IsEnabled)
            .Where(button => button.Reward is not PotionReward || player.HasOpenPotionSlots)
            .OrderByDescending(button => GuZhenRenPolicy.ScoreReward(button.Reward))
            .ToList();

        if (buttons.Count > 0)
        {
            LastAction = $"claim {buttons[0].Reward?.GetType().Name ?? "reward"}";
            await UiHelper.Click(buttons[0]);
            await Task.Delay(220, ct);
            return;
        }

        var proceed = UiHelper.FindFirst<NProceedButton>(screen);
        if (proceed is { IsEnabled: true })
        {
            LastAction = "leave rewards";
            await UiHelper.Click(proceed);
            await Task.Delay(180, ct);
        }
    }

    private static async Task HandleCardRewardAsync(NCardRewardSelectionScreen screen, CancellationToken ct)
    {
        var player = LocalContext.GetMe(RunManager.Instance!.DebugOnlyGetState())!;
        var candidates = UiHelper.FindAll<NCardHolder>(screen)
            .Where(holder => holder.CardModel is not null)
            .OrderByDescending(holder => GuZhenRenPolicy.ScoreDeckCard(holder.CardModel!, player))
            .ToList();

        if (candidates.Count == 0)
        {
            LastAction = "waiting for card reward";
            await Task.Delay(150, ct);
            return;
        }

        var bestScore = GuZhenRenPolicy.ScoreDeckCard(candidates[0].CardModel!, player);
        var skip = UiHelper.FindFirst<NProceedButton>(screen);
        if (bestScore < 18 && skip is { IsEnabled: true })
        {
            LastAction = "skip weak card reward";
            await UiHelper.Click(skip);
        }
        else
        {
            LastAction = $"take {candidates[0].CardModel!.GetType().Name}";
            candidates[0].EmitSignal(NCardHolder.SignalName.Pressed, candidates[0]);
        }
        await Task.Delay(220, ct);
    }

    private static async Task<bool> HandleEventStepAsync(RunState runState, CancellationToken ct)
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var eventRoom = root.GetNodeOrNull("/root/Game/RootSceneContainer/Run/RoomContainer/EventRoom");
        if (eventRoom is null)
        {
            return false;
        }

        var player = LocalContext.GetMe(runState)!;
        var options = UiHelper.FindAll<NEventOptionButton>(eventRoom)
            .Where(button => button.IsEnabled && !button.Option.IsLocked)
            .Where(button => button.Option.WillKillPlayer is null || !button.Option.WillKillPlayer(player))
            .OrderByDescending(button => GuZhenRenPolicy.ScoreEventOption(button, player))
            .ToList();

        if (options.Count == 0)
        {
            return false;
        }

        var choice = options[0];
        LastAction = $"event {choice.Event.GetType().Name}: {choice.Option.Title.GetFormattedText()}";
        await UiHelper.Click(choice);
        await Task.Delay(240, ct);
        return true;
    }

    private static async Task<bool> HandleRestSiteStepAsync(RunState runState, CancellationToken ct)
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var room = root.GetNodeOrNull<NRestSiteRoom>("/root/Game/RootSceneContainer/Run/RoomContainer/RestSiteRoom");
        if (room is null)
        {
            return false;
        }

        var player = LocalContext.GetMe(runState)!;
        var options = UiHelper.FindAll<NRestSiteButton>(room)
            .Where(button => button.Option.IsEnabled && button.IsEnabled)
            .OrderByDescending(button => GuZhenRenPolicy.ScoreRestOption(button.Option, player))
            .ToList();

        if (options.Count > 0)
        {
            LastAction = $"rest: {options[0].Option.GetType().Name}";
            await UiHelper.Click(options[0]);
            await Task.Delay(240, ct);
            return true;
        }

        if (room.ProceedButton is { IsEnabled: true } proceed)
        {
            LastAction = "leave rest site";
            await UiHelper.Click(proceed);
            await Task.Delay(180, ct);
            return true;
        }

        return false;
    }

    private static async Task<bool> HandleShopStepAsync(RunState runState, CancellationToken ct)
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var room = root.GetNodeOrNull<NMerchantRoom>("/root/Game/RootSceneContainer/Run/RoomContainer/MerchantRoom");
        if (room is null)
        {
            return false;
        }

        var roomId = room.GetInstanceId();
        if (_finishedShopRoom == roomId)
        {
            if (room.ProceedButton is { IsEnabled: true } proceed)
            {
                LastAction = "leave shop";
                await UiHelper.Click(proceed);
                await Task.Delay(180, ct);
                return true;
            }
            return false;
        }

        room.OpenInventory();
        var player = LocalContext.GetMe(runState)!;
        var slots = room.Inventory.GetAllSlots()
            .Where(slot => slot.Entry.IsStocked && slot.Entry.EnoughGold)
            .Select(slot => new
            {
                Slot = slot,
                Score = GuZhenRenPolicy.ScoreShopSlot(slot, player)
            })
            .OrderByDescending(item => item.Score)
            .ToList();

        if (slots.Count > 0 && slots[0].Score >= 22)
        {
            LastAction = $"buy {slots[0].Slot.GetType().Name}";
            // Route the purchase through the game's synchronizer. Calling the entry's
            // unsynchronized purchase method directly can desync multiplayer runs.
            await RunManager.Instance!.MerchantSynchronizer.PurchaseLocalEntry(slots[0].Slot.Entry);
            await Task.Delay(240, ct);
            return true;
        }

        _finishedShopRoom = roomId;
        var back = UiHelper.FindFirst<NBackButton>(room);
        if (back is { IsEnabled: true })
        {
            LastAction = "close shop inventory";
            await UiHelper.Click(back);
            await Task.Delay(180, ct);
            return true;
        }

        return false;
    }

    private static async Task<bool> HandleTreasureStepAsync(CancellationToken ct)
    {
        var root = ((SceneTree)Engine.GetMainLoop()).Root;
        var room = root.GetNodeOrNull<NTreasureRoom>("/root/Game/RootSceneContainer/Run/RoomContainer/TreasureRoom");
        if (room is null)
        {
            return false;
        }

        var chest = room.GetNodeOrNull<MegaCrit.Sts2.Core.Nodes.GodotExtensions.NClickableControl>("Chest");
        if (chest is { IsEnabled: true, Visible: true })
        {
            LastAction = "open treasure";
            await UiHelper.Click(chest);
            await Task.Delay(250, ct);
            return true;
        }

        var relic = UiHelper.FindAll<NTreasureRoomRelicHolder>(room)
            .FirstOrDefault(holder => holder.IsEnabled && holder.Visible);
        if (relic is not null)
        {
            LastAction = "take treasure relic";
            await UiHelper.Click(relic);
            await Task.Delay(220, ct);
            return true;
        }

        if (room.ProceedButton is { IsEnabled: true } proceed)
        {
            LastAction = "leave treasure";
            await UiHelper.Click(proceed);
            await Task.Delay(180, ct);
            return true;
        }

        return false;
    }

    private static async Task HandleMapStepAsync(RunState runState, NMapScreen mapScreen, CancellationToken ct)
    {
        var player = LocalContext.GetMe(runState)!;
        var points = UiHelper.FindAll<NMapPoint>(mapScreen)
            .Where(point => point.IsEnabled)
            .OrderByDescending(point => GuZhenRenPolicy.ScoreMapPoint(point, player))
            .ToList();

        if (points.Count == 0)
        {
            LastAction = "waiting for map choices";
            await Task.Delay(160, ct);
            return;
        }

        LastAction = $"map {GuZhenRenPolicy.DescribeMapPoint(points[0])}";
        await UiHelper.Click(points[0]);
        await Task.Delay(240, ct);
    }

    private static async Task InvokeBuiltInScreenHandlerAsync(string handlerName, CancellationToken ct)
    {
        const string prefix = "MegaCrit.Sts2.Core.AutoSlay.Handlers.Screens.";
        var assembly = typeof(MegaCrit.Sts2.Core.AutoSlay.AutoSlayer).Assembly;
        var handlerType = assembly.GetType(prefix + handlerName, throwOnError: true)!;
        var handler = Activator.CreateInstance(handlerType)!;
        var method = handlerType.GetMethod("HandleAsync", BindingFlags.Public | BindingFlags.Instance)!;
        var task = (Task)method.Invoke(handler, [Rng, ct])!;
        await task;
    }
}
