# Hydatos offline checks

Build the x64 Release version of BossModReborn first. Run these commands from the repository root with the .NET 10 SDK.

```powershell
$env:DOTNET_PROCESSOR_COUNT = '2'
dotnet build tools/HydatosTests/HydatosTests.csproj -c Release -m:1
dotnet tools/HydatosTests/bin/Release/net10.0-windows10.0.26100.0/HydatosTests.dll
```

Set `DALAMUD_HOME` to override the Dalamud SDK directory. Pass `-p:BmrDir=...` to the build command to select a different plugin build.

The tests send synthetic world-state events through the built plugin's module manager. They check Frostmane's FATE entry and exit, mid-cast recovery, range changes, charge, target priorities and Northern Tiger attacks. They also check Gorpokkur casts alongside Daphne's mechanics, including interruption, party targeting and cleanup. A failed check exits with an exception. The tests need no game client, account, recordings or game data.

The Frostmane checks distinguish the two charge widths and Tail Swing ranges. They cover diagonal charge endpoints after coordinate quantization, both edges of Big Ripper Claw, mid-cast re-entry and cancellation on death.
The Khalamari checks cover target-following lanes, the Xzomit knockback, Waterga III, approaching bubbles, the switch to a fixed Riptide pull, overlapping Watery Graves and cleanup after boss death. They exercise a soft preference to avoid clipping nearby Xzomits, including overlapping enemies and a forced escape through splash range.
The Stegodon checks cover all four charge variants, forward knockbacks, the Siphon pull and instant Tusk Butt, nearby Primelephas casts and target tracking. Pathfinding checks exercise a soft preference for melee positions that keep nearby enemies out of splash range while preserving escape routes.

The Molech checks cover knockback shapes, orders, charge endpoints, overlapping Adulator swings, a final cast after boss death, cleanup and nearby Wings of Woe targeting. They also check delayed Deeproot hits on moving targets, Odious Air and positioning to avoid pulling Val Nullchu. Mixed Deeproot checks verify independent timing, clearance and cleanup when another target is inside or outside the party. The Tristitia checks cover the Phuabo transition, partial casts, Shock Spikes, dispels, Meteor range and both Dualcast orders. They exercise critical Meteor positioning across short gaps and local navigation map edges, including target changes, interruptions, FATE boundaries and dispels. A module error such as a duplicate component activation fails the test.

The Piasa checks cover both Feathercut variants, plume selection from the cast position, escape before sleep, Wingbeat while asleep and avoiding incidental hits on nearby Gastornis. They also check moving plumes, missed Feathercuts, early and late sleep bursts, cleanup if a burst is missing, surviving plumes during Molt and Feather Breeze cancellation on death. Wind Unbound tests cover entry during a cast, stable timing, party members crossing the range boundary and cancellation on death.

The King Goldemar checks cover FATE entry and exit, Thundris Shriek damage predictions within 50 yalms, moving Hellclap targets, pathfinding into the shared safe area of two knight donuts, and simultaneous ground circles that outlast the boss's Dunur Strike cast. The donut's inner radius is a conservative estimate. The tests also exercise Spinning Kick, overlapping Lightning Bolts, Accursed Pox and Burst, petrification, interruption, grenade mutation and positioning to avoid an incidental pull.

The Provenance Watcher checks cover entering during flight, escaping three lanes without an attack target, the two raidwide ranges, Chillstorm's inner edge, Charybdis pulses, overlapping hazards, both Hot Tail hits, four-hit Akh Morn stacks and death during a cast. They verify that early and late Ice and Levin confirmations update the center and timing of Chillstorm without postponing a pending hit.

The Daphne checks exercise Spellwind and gaze range, concurrent tentacles and cross attacks, delayed Netherwater resolution for a solo player, unreachable or unsafe stack targets and ambient enemies. Val Mole and Val Mantis checks cover overlapping casts, mutation, range filtering and a positioning preference that yields to stacks and mandatory dodges.
The Leuke checks cover joining during Mean Thrash, the three Sweet Nectar directions and ranges, Main Trap's original target, FATE changes and death during a cast.
The Barong checks cover cast directions and bounds, Pyroclastic Surge and its optional instant repeat, cleansable Burns, auto-attack retaliation and a Lava Dome escape past untargetable fires. They verify that positioning stays within melee range and leaves the boss's target in place. They also check Encinder's range and party mask, moving Firespit markers, overlap with Volcanic Glow and live fires, late entry, individual fire removal and cancellation on death.

The Ceto checks cover idle enemies before entry, four simultaneous gazes, the guard's jump and the helper's delayed pull, moving Fire Toss targets, post-pull spacing and casts that outlast the boss. They verify that a confirmed jump can pull after FATE completion, nearby Fire Toss casts that overlap the pull keep following their targets, and a new cast cannot prolong the encounter. Cancellation, despawn, timeout, an ordinary exit and entry into another FATE must clear the module.
The Ovni checks cover solo and party targeting, the initial Ion Shower hit and stun, the timing and cleanup of all three Ion Storm pulses, mid-mechanic entry, pull distance, Megastorm's safe center, targeted circles, cone angle, dispel and Vitriolic Barrage range.

Personal Ion Shower checks include the available run distance before stun, nearby players outside the party, competing melee goals, overlapping hazards, the FATE boundary and cleanup.
When checking local recordings separately, compare the player's active FATE with the boss's combat interval. Frostmane can be visible and casting while the player is outside the event. In that case the module should stay inactive and automatic hints should remain available.
