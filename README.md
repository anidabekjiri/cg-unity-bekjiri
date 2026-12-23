# Forest Explorer: The Last Campfire 🔥🌲

**▶ Live version (Unity Play):** https://play.unity.com/api/v1/games/game/39a93a8b-ff40-4e6f-96fb-425e592fcb3c/build/latest/frame  
**🎬 Demo video:** _(add video link)_  
**📦 Release v1.0:** _(add release link)_

**Team:** Anisa Abdulla (ID: _add_) · Anida Bekjiri (ID: _add_)  
**Course:** Computer Graphics – Unity Course Project, winter semester 2026/27, Asst. Amra Abazi  
**Engine:** Unity 6 (6000.6.6f1), URP

## Description

This is a small 3D game in a forest. It is based on our Milestone 1 theme *Forest Explorer*.
An explorer is lost in the forest and the sun is going down.
To be safe at night, she has to find 5 pieces of glowing firewood around the camp.
Then she has to find the matches in the supply crate and light the campfire.
While you play, the sun really goes down: the light becomes orange, then dark, and fireflies come out.
If you light the fire before night, you win. If not, you lose and can try again.
With this game we wanted to show all the topics from the course in one project.

## Screenshots

| | |
|---|---|
| ![Afternoon](Docs/Screenshots/01_camp_afternoon.jpg) | ![Dusk](Docs/Screenshots/02_campfire_at_dusk.jpg) |
| The camp in the afternoon | The camp at sunset |
| ![Fire](Docs/Screenshots/03_fire_lit.jpg) | ![Night](Docs/Screenshots/04_night_fireflies.jpg) |
| The fire is lit | Night with fireflies |

![Map view](Docs/Screenshots/05_map_view_orthographic.jpg)  
Map view (orthographic camera) and the debug menu with FPS.

![Gameplay: open the crate, find the matches and light the fire](Docs/Screenshots/gameplay.gif)

## Controls

| Key | What it does |
|---|---|
| W A S D | walk |
| Shift | run |
| Space | jump |
| Right mouse + move | turn the camera |
| Mouse wheel | zoom (field of view) |
| Left click on crate / campfire | use it |
| Left click somewhere else | throw a pinecone |
| M | map view (orthographic camera) |
| F | flashlight on / off |
| Esc | pause menu |
| F1 | debug menu (FPS) |
| F2 / F3 | shadows on/off, post-processing on/off |
| F4 | skip 30 seconds (for testing) |

## Topic mapping

Scene: `Assets/Scenes/ForestCamp.unity`

### Transformations

| Requirement | Where | Short explanation |
|---|---|---|
| [M] Hierarchy | `WaterWheel → Axle → Paddle → Bucket`, `WaterWheel.cs` | Only the axle turns in code. The paddles turn because they are its children (local space). The buckets use world rotation, so they stay straight. |
| [M] Move, rotate, scale with `Time.deltaTime` | `Firewood_1..5`, `FirewoodPickup.cs` | The firewood goes up and down, turns and gets bigger and smaller. |
| [M] Quaternions | `PlayerController.cs`, `BezierMover.cs`, `WaterWheel.cs` | We use `LookRotation`, `Slerp` and `AngleAxis`. See "Why quaternions" below. |
| [M] Projection switch / FOV | `Main Camera`, `CameraController.cs` | M switches between perspective and orthographic. The mouse wheel changes the FOV. |
| [M] MVP paragraph | below | |
| [B] Vertex displacement shader | `WindFoliage.shader`, `Water.shader` | Trees and grass move with the wind on the GPU. The water has small waves. |
| [B] Camera made with vectors | `CameraController.cs` | We build the camera directions with cross products, not with `LookAt`. |

### Modeling

| Requirement | Where | Short explanation |
|---|---|---|
| [M] Own Blender model | `Blender/CampModels.blend`, `Tent.fbx`, `Lantern.fbx` (+ pine, rock, grass) | Tent and lantern made in Blender, UV unwrapped, normals fixed, exported as FBX. |
| [M] Procedural mesh | `Terrain`, `TerrainGenerator.cs` | The ground is made in code with Perlin noise: vertices, triangles, UVs and normals. |
| [M] Bézier curve | `BirdPath`, `BezierCurve.cs`, `BezierMover.cs` | Our own De Casteljau code. A bird flies on this closed curve. |

### Texture mapping

| Requirement | Where | Short explanation |
|---|---|---|
| [M] UV unwrapped model | Tent (Fabric textures) | Smart UV Project in Blender, no stretched UVs. |
| [M] PBR material | `Stone.mat` | Albedo, normal map and metallic/smoothness map. |
| [M] Tiling | Terrain, `Bark.mat`, `TentFabric.mat` | The ground texture repeats every 4 m. |
| [M] Animated UV | `Pond`, `Water.shader` | Two normal maps move over time. |
| [M] Procedural texture | `BarkTexture.cs` → `ProceduralBark.png` | Bark texture made in code with Perlin noise. |
| [M] Skybox | `Sky.mat` (panoramic) | See note below. |

**Filtering and mipmaps:** The ground uses trilinear filtering, anisotropic level 8 and mipmaps, because we see it from a low angle and without this it looks blurry or flickers. The sky has no mipmaps, because it is always seen at full size.

### Shading

| Requirement | Where | Short explanation |
|---|---|---|
| [M] Two own shaders | `BlinnPhong.shader`, `Water.shader`, `WindFoliage.shader` | Written in HLSL for URP. |
| [M] Own lighting model | `BlinnPhong.shader` (tent) | Lambert diffuse (N·L) + Blinn-Phong specular (N·H), for the sun and all other lights. |
| [M] Normal mapping | `BlinnPhong.shader`, `Water.shader`, stone and ground | The normal map is changed to world space with the TBN matrix. |
| [M] Transparent / emissive | Water (transparent), lantern glass and firewood (emissive) | |

### Rendering

| Requirement | Where | Short explanation |
|---|---|---|
| [M] 3 light types + shadows | Sun (directional), fire and lanterns (point), flashlight (spot) | Shadow bias 0.03 and normal bias 0.3. With smaller values we got stripes (shadow acne), with bigger values shadows moved away from objects (Peter Panning). |
| [M] Baked lighting | Lanterns are baked, static objects have lightmaps | The sun is realtime because it moves. |
| [M] Light probes + reflection probe | `LightProbes`, `ReflectionProbe` | Probes light the moving player. The water uses the reflection probe. |
| [M] Linear space + post-processing | `PostProcessing` volume | Linear color space, FXAA, ACES tonemapping, bloom, color adjustments, vignette. |
| [M] Ray casting | `PlayerInteraction.cs` | Ray from the mouse with `Physics.Raycast` to use objects and throw pinecones. |
| [M] Performance | whole scene | Frustum culling and baked occlusion culling, low-poly models, GPU instancing. About 42 FPS in the Editor. _(add WebGL FPS)_ |
| [B] Debug menu | `DebugMenu.cs` | F1 shows FPS, F2 shadows, F3 post-processing. |

### Animation & simulation

| Requirement | Where | Short explanation |
|---|---|---|
| [M] Keyframes with easing | `SupplyCrate`, `Crate_Open.anim` | Made in the Animation window: the lid opens to 115° and goes back to 105°, with smooth curves. |
| [M] Rigged character + Animator | `Jolleen`, `Player.controller` | Blend tree idle → walk → run, and a jump. |
| [M] Physics | pinecones, crates, firewood | Rigidbodies, gravity, `OnCollisionEnter` (sound) and `OnTriggerEnter` (pickup). |
| [M] Particles | campfire (flames, smoke, sparks), fireflies, pickup sparkles | |

### Interaction

| Requirement | Where | Short explanation |
|---|---|---|
| [M] Input System | all player scripts | New Input System for keyboard and mouse. |
| [M] Menu, restart, quit | `UI`, `GameManager.cs` | Start menu with controls, pause, win and lose screens. |
| [M] Audio | `AudioManager.cs`, `Assets/Art/Audio` | Forest sounds, night crickets, fire and effect sounds. |

## Model → View → Projection

Every vertex starts in object space (relative to the object itself).
The **model** matrix moves it to world space. For the water wheel bucket this matrix is WaterWheel × Axle × Paddle × Bucket.
The **view** matrix shows the world from the camera, which follows the player.
The **projection** matrix makes the 3D picture flat: perspective in normal view, orthographic in map view (M).
In our shaders this is done by `TransformWorldToHClip` / `GetVertexPositionInputs`.

## Why quaternions

With Euler angles, when one axis turns 90°, two axes can line up and we lose one way to rotate. This is called gimbal lock.
A quaternion saves a rotation as one axis and one angle, so this cannot happen.
`Quaternion.Slerp` also turns smoothly, so the player, the bird and the camera do not jump.

## How to run

1. Install Unity 6000.6.6f1 with Web and Windows build support.
2. Run `git lfs install`, then clone the repository.
3. Open the project in Unity Hub, open `Assets/Scenes/ForestCamp.unity` and press Play.
4. Build: File → Build Profiles → Web (published to Unity Play) or Windows.

## Team contribution

| Member | Work |
|---|---|
| Anisa Abdulla | The game idea, its meaning and the core gameplay (lost explorer, collect firewood, find the matches, light the fire before night). Added the character and made her move with the walk, run and jump animations. The firewood, the campfire and the fire effects in the woods. Testing in Unity and changes, demo video and presentation. |
| Anida Bekjiri | Milestone 1 proposal and the *Forest Explorer* theme. Created the first forest scene: the tent, the forest path and the trees. _(Anida: add anything else you did)_ |

## Credits & licenses

| Asset | Source | License |
|---|---|---|
| Jolleen character and animations | [Mixamo](https://www.mixamo.com) (Adobe) | Free to use (Mixamo terms) |
| Models (tent, lantern, pine, rock, grass) | made for this project in Blender | own project files |
| Textures and sounds | generated with code for this project | own project files |
| URP, Input System, UI | Unity Technologies | Unity Companion License |

## AI-tool disclosure

We used **Claude (Anthropic)** in this project.

- **Environment:** AI helped us most with the forest: the terrain with the hills and the pond, the trees, the grass, the rocks, the wind shader, the water, the textures and the sky.
- **Scripts and shaders:** AI wrote the first versions and explained them to us step by step. We used these explanations to learn the code, because we need to understand all of it.
- **Our work:** the idea and design, testing and changes in Unity, the video and the presentation.

We studied every script and shader and we can explain them.
