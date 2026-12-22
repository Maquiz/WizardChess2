# Wizard Chess art direction: Elemental 3D

Approved 2026-12-22.

## Rules
1. Effects never cover the front of a piece. Flames, wisps, mist and leaves stay behind it, above its head or low at its feet.
2. One element, one material and one colour. Only fire is orange. Lightning is silver with lemon-yellow arcs and has no cracks.
3. Pawns get smaller effects. Board and background stay darker than the pieces.
4. Sound endings stay soft, ice and lightning above all.

| Element | Material | At rest | Move (hit time / total, seconds) |
|---|---|---|---|
| Earth | mossy stone, green glow in cracks | leaves, low dust | heaves, slams, shakes the board (.62 / .90) |
| Fire | charred lava rock | flames behind and on the crown | low fast lunge, scorch mark (.42 / .58) |
| Shadow | black glass, violet rim | spiralling violet wisps and motes | sinks, slides under, swirls up (.63 / 1.05) |
| Lightning | polished silver | small crawling arcs | charges, vanishes, lands with the bolt (.20 / .42) |
| Ice | translucent blue ice, frost | white mist at the base | glides without lifting, frost trail (.55 / .72) |

UI: Cinzel Decorative titles, Alegreya Sans text, near-black violet panels #0d0819, fire edge #ff7a2a, ice edge #8fe6ff, title #ffe9b8.
Armies: gold ring under White, violet ring under Black (default choice).

## Files
- `renders/`: Blender targets. They are not game footage.
- `sounds/`: the master WAV files, synthesised for this project with no samples.
- `movement-demo/`: three.js demo; serve the folder over HTTP. Its shaders and move curves are the reference for the Unity version.
- `source/`: Blender scene (`wiz.py`: lineup, clash or match), sound generators and UI mock-up generator. Paths inside point at the original temp folder.

## Takedowns (attacker down, victim across)

| | Fire | Earth | Lightning | Ice | Shadow |
|---|---|---|---|---|---|
| **Fire** | swells, implodes, then a fireball | glows red-hot, bursts into molten rubble | melts into a puddle | flash-melts into steam | burns away, embers turn violet to orange |
| **Earth** | smothered under dirt | crushed to rubble | grounded, falls over | smashed into chunks | walled in by stones, dragged down |
| **Lightning** | burning whirlwind | split in half | overloads | bursts into rainbow shards | banished by white light |
| **Ice** | snuffed out, crumbles | split from inside by ice | frozen, falls, shatters | drifts away as snow | sinks as black ice |
| **Shadow** | turns violet, swallowed | dragged under | light goes out, one last spark | fills with darkness, bursts | eclipse: collapses to a point, then a ring |

Capture sounds: `take_ATTACKER_VICTIM.wav`, impact at 0.10 s. `check.wav`, `checkmate.wav` (blow at 1.10 s), `king_fall.wav`. Made by `source/gen_takedown_snd.py`.
