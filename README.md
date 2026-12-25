# Voxel Glow Shader for Unity

A Shader Graph for creatures made of glowing cubes, inspired by the film *Pixels*. Every cube flickers on its own, the
light looks like it comes from inside the body, and a creature can build itself out of loose cubes and break apart
again. The demo has an elephant and a giraffe, both generated in code.

![Unity 6000.3](https://img.shields.io/badge/Unity-6000.3-black?logo=unity)
![URP](https://img.shields.io/badge/Render%20Pipeline-URP-blue)
![Shader Graph and HLSL](https://img.shields.io/badge/Shader-Shader%20Graph%20%7C%20HLSL-blue)
![MIT License](https://img.shields.io/badge/License-MIT-green)

![A glowing voxel giraffe and elephant building themselves out of cubes, shimmering and breaking apart](Docs/Images/demo.webp)

## Features

- **Inner glow:** brightest around a point inside the body and darker further out. It shifts with the camera, so the
  light looks like it's inside the creature instead of painted on the surface.
- **Cube outlines:** a thin bright line around every cube, so the blocks stay readable where the glow is flat.
- **Per-cube shimmer:** every cube pulses with its own timing and speed, and a few flash brightly at random.
- **Build and break apart:** one slider takes a creature from nothing to fully built, with the cubes growing in at
  different times.
- **Per-cube tint:** vertex colours tint whole cubes, for dark eyes, giraffe patches and white tusks.
- **One mesh, one material:** each creature is a single mesh, and only the cube faces you can see are kept.
- **Shader Graph and HLSL:** the same shader both ways, with the same property names, so a material can switch between
  them and keep its settings.

## Try it

1. Clone the repository and open the folder with **Unity 6000.3** (made with 6000.3.22f1) from Unity Hub.
2. Open `Assets/VoxelGlow/Scenes/VoxelGlowDemo.unity` and press Play.

Select **Voxel Elephant** or **Voxel Giraffe** to change the cube size, or edit the materials in
`Assets/VoxelGlow/Materials` to try other colours.

There are two tools under **Tools > Voxel Glow**:

| Tool | What it does |
|---|---|
| Build Demo Scene | Rebuilds the demo scene, its materials and its post-processing |
| Capture Demo Frames | Renders one loop to numbered PNGs in `Recordings`, without entering Play mode |

## Use it in your project

1. Copy `Assets/VoxelGlow` into a URP project. The `Scenes` folder is optional.
2. Turn on HDR and add a Volume with **Bloom**. The shader is unlit and outputs HDR colours, so bloom does the glowing.
3. Add a `VoxelAnimal` component to an empty GameObject and give it one of the glow materials.

To make your own creature, describe it with a few rounded shapes and turn it into a mesh:

```csharp
VoxelShape snowman = new VoxelShape()
    .Ellipsoid(new Vector3(0, 0.6f, 0), Vector3.one * 0.7f, Color.white)
    .Ellipsoid(new Vector3(0, 1.6f, 0), Vector3.one * 0.45f, Color.white);

Mesh mesh = VoxelMesher.Build(snowman, voxelSize: 0.08f, seed: 1, mesh: null, out _);
```

Set the material's **Glow Origin** to roughly the middle of the body. `VoxelAnimal` does this for the two demo animals.

The shader needs the extra data that `VoxelMesher` stores in the mesh, so it won't look right on a regular model.

## How it works

![The Shader Graph, with numbered groups for the per-cube timing, glow, tint and build effect](Docs/Images/shader-graph.png)

The final colour is a few layers added together, then tinted.

### Knowing which cube a pixel is on
A shader only works on one pixel at a time, so anything that belongs to a whole cube has to come from the mesh.
`VoxelMesher` stores it on every corner of the cube:

| Channel | Contents | Used for |
|---|---|---|
| `uv0` | 0 to 1 across each cube face | Outline |
| `uv1` | Two random numbers per cube | Pulse timing and speed, sparkles, build order |
| `uv2` | The cube's centre | Glow, and growing the cube in place |
| `color` | Tint. Alpha below 1 fades it out to white | Eyes, patches, tusks |

The random numbers are worked out from the cube's position in the grid, so the pattern stays the same every time the
mesh is rebuilt.

### Outline
`abs(uv - 0.5) * 2` is 0 in the middle of a face and 1 at its border. Raising that to a high power leaves only a thin
line next to the border.

### Glow
Brightness depends on the distance to a point inside the body. The position is shifted along the view direction first,
which is what makes the light look like it's inside. It's also moved towards the centre of its cube, so the glow follows
the cubes instead of being one smooth gradient.

### Shimmer
Each cube has its own sine wave. One random number sets where in the wave it starts and the other sets its speed.

### Build effect
The vertex stage shrinks each cube towards its own centre, and the random number decides when it starts to grow. Growing
from the cube's centre keeps it in place. From the creature's centre, the cubes would all slide out from one spot.

## Material settings

| Setting | Description |
|---|---|
| Centre / Rim Colour | HDR colours for the hot middle and the edges of the body |
| Voxel Edge Colour | Colour of the outlines and sparkles |
| Base Strength | Minimum brightness, so dim cubes never go fully dark |
| Glow Origin | Where the light comes from, in object space |
| Glow Spread / Strength | Size and falloff of the glow |
| Refraction | How far inside the body the light looks |
| Snap Glow To Voxels | 0 = smooth gradient, 1 = close to one flat brightness per cube |
| Edge Sharpness / Cut | Thickness of the outlines |
| Edge Pulse / Speed | How much and how fast the outlines pulse |
| Shimmer / Speed / Jitter | Brightness range and speed of the pulse, and how much the speed varies between cubes |
| Sparkle Rate / Strength | How many cubes flash, and how brightly |
| Assemble | 0 = not built yet, 1 = fully built |
| Assemble Spread / Rise | How staggered the build is, and how far the cubes drop into place |

## Project layout

| Path in `Assets/VoxelGlow` | Contents |
|---|---|
| `Shaders/VoxelGlowGraph.shadergraph` | The shader, used by the demo |
| `Shaders/VoxelGlow.shader` | The same shader in HLSL, for reading and diffing |
| `Scripts/VoxelShape.cs` | Describes a creature with ellipsoids and capsules |
| `Scripts/VoxelMesher.cs` | Turns a shape into one mesh of cubes |
| `Scripts/VoxelAnimals.cs`, `VoxelAnimal.cs` | The elephant and giraffe, and the component that builds them |
| `Scripts/VoxelGlowDemo.cs` | The demo loop and camera |
| `Scripts/Editor` | The two tools under **Tools > Voxel Glow** |

The graph and the HLSL version aren't linked, so a change to one has to be made in the other too.

## Background

I first made this look in Shader Graph for an unreleased VR game. In that version the pulse was set per material, so
cubes sharing a material all pulsed together. This is a new version where every cube has its own timing.

## License

The code is released under the [MIT License](LICENSE). *Pixels* belongs to its owners.

## Author

Made by [Danny Tran](https://github.com/dannytran-dev).
