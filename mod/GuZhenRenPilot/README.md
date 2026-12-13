# Gu Zhen Ren Advisor

In-game run advisor and optional auto-pilot for the Slay the Spire 2 Gu Zhen Ren character.

- **F9:** carry out one decision.
- **F8:** toggle continuous play. It is off when the mod loads.
- The status bar shows the current mode and the last chosen action.

It covers combat card play and targeting, events, map routing, rewards, card rewards, shops, rest sites, treasure rooms, and the base game's card-selection overlays. The policy uses readable heuristics tailored to the character; it is not a SpireNet checkpoint and has not been trained on Gu Zhen Ren runs. Treat it as a playable first version and verify decisions in game.

Build with .NET 9:

```powershell
dotnet build mod/GuZhenRenPilot/GuZhenRenPilot.csproj -c Release
```

Set `Sts2Dir` if the game is installed outside the default Steam path. The build deploys the mod DLL and manifest to the game's `mods/GuZhenRenPilot` directory.

The mod uses visible game state and game-provided legal actions. It does not inspect hidden draw order or random seeds. Continuous play requires the user to enable it with F8.
