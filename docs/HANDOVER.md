# Bunny Berserk: handover to the Ubuntu server

For the Claude session that finishes the Unity port. Branch: `claude/rabbit-defense-gds-0ptjvh`.

## Start here

1. **Check the machine.** Unity must be installed. If there is no Unity editor, you are in a cloud container: stop and tell the user.
2. **Use a separate clone** of `hexcoria/BunnyBeserk`. The same machine is used for another game, Hexcoria. Do not touch that project, its branches or its open editor.
3. **Run the rules tests** (needs the .NET 8 SDK): `dotnet run --project tools/coretests`. Expect 15 `ok` lines and `All passed`.
4. **Open `unity/`** with the Unity version Hexcoria uses. No version is pinned yet.
5. Work through "To do" below. Commit and push to this branch. Do not open a pull request unless the user asks.

Only one session should work on this branch at a time. The cloud session has stopped.

## What the user has decided

- **Engine: Unity, native mobile and PC**, chosen for performance and battery life on phones. The browser prototype is now only the reference for how things should feel.
- **Stance:** the bunny moves on all fours and rears up to use equipment.
- **Moving while shooting** is allowed, and each shot fires several seeds.
- **Carrots:** the first hit makes a fox drop its carrot. The bunny collects it and returns it to the bed.
- **Camera:** pinch to zoom, two-finger twist to rotate.

Not decided: consoles or Steam, largest wave size, and the open design questions in section 9 of `docs/GDS.md` (fail state, whether hedges can block paths, turret ammo and others). Ask before building anything that depends on them.

## Where things are

| Path | What it is |
|---|---|
| `docs/GDS.md` | Design spec, review notes, suggested first playable build |
| `prototype/index.html` | Working three.js prototype: the behaviour to match |
| `unity/Assets/BunnyBerserk/Core/` | Raid rules in plain C#, no Unity references. Done and tested |
| `unity/Assets/BunnyBerserk/Models/` | Rabbit FBX and base colour texture |
| `unity/Assets/BunnyBerserk/Runtime/`, `Editor/` | Assembly definitions only |
| `tools/coretests/` | Tests for the rules |
| `assets/models/README.md` | Rig, bones, clips, Unity import notes |
| `tools/bunny/HANDOVER.md` | How the rabbit was made in Meshy and Blender, and how to rebuild it |

The prototype can be played at https://claude.ai/artifact/2mcCWbuLgjcTtEsVKsZe7M (private to the user).

## How the port is structured

`RaidSim` owns all game state. Each frame, build a `BunnyInput`, call `sim.Step(dt, input)` with `dt` capped at 0.05, then draw what the sim says. Keep rules out of the MonoBehaviours, so the tests keep covering them.

- **Numbers** are all in `Tuning.cs`.
- **Fixed arrays:** foxes, carrots and seeds sit in fixed slots, so views can be pooled by index. `Step` allocates no memory; keep the views the same.
- **Animation:** `Bunny.Clip` is an enum whose names match the FBX takes exactly. Cross-fade when it changes.
- **Heading** is Unity yaw in radians. **Z is flipped** from the prototype: the camera looks along +Z and the bed is centred on (2, 2).
- `FoxPoofed` fires with the position for the smoke puff.

## To do

1. **FBX import:** Generic rig, Bake Axis Conversion on, loop time on `idle_up`, `aim_up`, `strafe_up`, `idle_fours`, `hop` and `run`. Do this in an editor script so it is repeatable.
2. **Scene:** meadow, burrow, carrot bed, light, camera. The fox can be simple shapes, as in the prototype, until a real model exists.
3. **Weapon:** on `hand_R` when upright, `weapon_stow` on all fours. The prototype's local offsets are for glTF bone axes, so check them by eye.
4. **Camera:** zoom and rotate. Movement stays relative to the screen after rotating.
5. **Input:** touch stick, fire button, pinch and twist. WASD, Shift, mouse, wheel and Q/E on PC. Without a cursor, leave `HasAim` false and the sim aims at the nearest fox.
6. **HUD:** carrots, carrying, poofed, stolen. Respect the phone's safe area.
7. **Stress test:** 0/50/100/200 animated characters, with average and worst frame time, battery drain per hour, and a 30/60 fps switch.
8. **Check** in the editor, then on the user's phone. Commit `ProjectSettings/` and the `.meta` files.

## Watch out for

- **Battery is not automatic.** Set `Application.targetFrameRate`, cap render resolution, and keep shadows cheap. Measure drain on the phone rather than assuming it is fine.
- **The bunny is too heavy for crowds:** 12,499 triangles. Using it as the stress-test enemy is a worst case. Aim for 1,500 to 3,000 triangles per real enemy.
- **Short limbs:** the paws barely meet in front of the chest when aiming. A known limit of the Meshy model.
- **Unverified:** the FBX and `unity/` have never been opened in Unity. In the prototype, two-finger twist was never tested on a real phone.
- **Render pipeline** is not chosen. Matching Hexcoria is a sensible default.
- **Repo size:** about 26 MB of model and texture files in the working tree. Consider Git LFS before exporting many new versions.
