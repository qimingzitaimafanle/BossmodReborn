# Pyros offline checks

Build BossModReborn for Release x64 first. From the repository root, run

```powershell
dotnet run --project tools/PyrosTests/PyrosTests.csproj -c Release
```

The runner loads the compiled plugin and checks that the default module manager activates all 18 primary actors for FATEs 1388 through 1404, including the switch from the Weeping Willow to Lumber Jack. It sends synthetic casts, effects, icons and statuses through the plugin's WorldState and checks the resulting shapes, targets, timings, knockbacks and AI hints. A failed check exits with an exception.

Use a .NET 10 SDK and the same Dalamud libraries as the plugin build. The default library directory is `%APPDATA%\XIVLauncher\addon\Hooks\dev`. Set `DALAMUD_HOME` to override it or pass `-p:BmrDir=...` to point at another plugin build directory. The synthetic checks require no game client, account, game data or replay files.

To run the complementary checks against local recordings, use [EurekaReplayCheck](../EurekaReplayCheck/README.md) with the `Pyros` argument.
