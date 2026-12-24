# Unity port (in progress)

- **Done:** `Assets/BunnyBerserk/Core/`, the full raid rules from `prototype/index.html` in engine-free C# (bunny stances, firing, foxes, carrots). All numbers are in `Tuning.cs`. Tests: `dotnet run --project tools/coretests` from the repo root.
- **Done:** `Assets/BunnyBerserk/Models/`, the rabbit FBX and its base colour texture. The clip takes are named exactly like the `BunnyClip` enum.
- **To do:** `Runtime/` and `Editor/` hold only assembly definitions. Still needed: views that draw `RaidSim`, camera (zoom, twist to rotate), touch and mouse input, HUD, an FBX importer setup, a scene, and a 0/50/100/200 animated character stress test with frame rate and battery drain readouts.
- **Axes:** the prototype's Z is flipped here. The camera looks along +Z and the carrot bed is at (2, 2).
- **Not opened in Unity yet.** No editor version is pinned; commit `ProjectSettings/` and the `.meta` files after the first open.
