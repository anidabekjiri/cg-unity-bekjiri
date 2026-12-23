# Presentation outline (max. 10 slides, 10 minutes)

1. **The Last Campfire** – title, name, course; one screenshot of the camp at sunset.
2. **Idea & goal** – lost explorer, 5 firewood + matches + campfire before night; live demo link.
3. **Transformations** – water-wheel hierarchy (local vs world, buckets stay upright), firewood move/rotate/scale, quaternion Slerp, perspective ↔ orthographic map view, MVP chain diagram.
4. **Modeling** – tent in Blender (wireframe + UV screenshot), procedural terrain (vertex grid + Perlin formula), Bézier bird path (De Casteljau diagram).
5. **Texture mapping** – PBR stone maps (albedo / normal / smoothness), tiling of the ground, scrolling water UVs, procedural bark texture, panoramic skybox, filtering choice.
6. **Shading** – Blinn-Phong shader: N, L, V, H vectors + formula; normal map with TBN; water Fresnel + transparency; wind vertex displacement (bonus).
7. **Rendering** – light types (sun, campfire, lanterns, flashlight), baked lanterns + light probes + reflection probe, post-processing (bloom, ACES, exposure for night), ray casting, performance numbers.
8. **Animation & simulation** – crate keyframes with easing (Animation window screenshot), Jolleen blend tree, pinecone physics + collision events, particles (fire, smoke, sparks, fireflies).
9. **Interaction & application** – controls, menus, audio (day → night), win/lose; GitHub (commits, LFS, release).
10. **What I learned + AI disclosure** – challenges, what I would add next; questions.
