# Normal Delubrum Reginae regression checks

Run against a Release build of the plugin from this fork. The executable creates a local WorldState for territory 936 and CFC 760. It does not connect to the game or require recordings.

```powershell
dotnet run --project tools/DelubrumNormalTests -c Release -p:BmrDir="C:\path\to\the\plugin\directory"
```

The directory must contain BossModReborn.dll and RebornMaterial.dll. Set DALAMUD_HOME to the directory containing the matching Dalamud SDK assemblies when using a non-default SDK.

The cases feed synthetic events through BossModuleManager. They check the six encounters, repeated hint queries, cancellations, late or out-of-order signals, arena changes, per-player safe zones, individual actor lifetimes and phase cleanup. A failing case sets a nonzero exit code. To compare builds, run the checks in separate output directories and verify the copied plugin DLL matches the input.

The tests do not reproduce a player's movement. A live recording of an encounter can end before its later mechanics, so a passing synthetic case establishes handler behavior only.
