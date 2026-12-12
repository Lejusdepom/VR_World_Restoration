# Scoop Shovel — user guide

A steel scoop shovel with wooden shaft and D grip, for construction, gardening and survival environments.

One assembled scoop shovel; 6 mesh parts, 2,970 triangles, one PBR material. Dimensions: width 0.280 m, depth 0.217338 m, height 1.196372 m. Blender X/Y/Z = width/depth/height; Unity X/Y/Z = width/height/depth. Metres, real scale. Editable source: 1,482 quads and 6 triangles (1,497 vertices). Export meshes: 2,970 triangular faces, 1,497 Blender-imported vertices; Unity splits UV/normal boundaries into 2,673 vertices. No rig, animations or LODs. One UV channel, non-overlapping atlas, no UDIMs. Four 2048 x 2048 source PNG maps: BaseColor, Metallic, Roughness, Normal (OpenGL +Y). One additional 2048 x 2048 URP Metallic/Smoothness map.

## Blender / FBX / OBJ
Open source/Scoop_Shovel.blend for the editable quad mesh, or export/Scoop_Shovel.blend for fixed triangulation. Blender 5.0.1 was used. FBX and OBJ are already triangulated. Keep export and textures as sibling folders. For OBJ retain the MTL beside the OBJ. OBJ/MTL material support varies: connect BaseColor as sRGB, Metallic and Roughness as Non-Color, Normal as Non-Color through a normal-map node. Use Metallic/Roughness PBR; do not use the normal image as a height map. Blender textures are packed as well as supplied separately. Geometry-only formats have no collision objects.

## Unity URP
Tested version: Unity 6000.6.1f1, URP 17.6.0. Import Scoop_Shovel_Unity_URP.unitypackage into an URP project, then drag Assets/Scoop_Shovel/Prefabs/Scoop_Shovel.prefab into a scene. Open Demo/Scoop_Shovel_Demo.unity for a lighting example. If your project has no render pipeline configured, assign Settings/PC_RPAsset to Graphics and Quality; keep an existing project pipeline if already configured. The URP dependency is required and is not bundled as third-party package code.

The prefab root has position/rotation 0 and scale 1, ground-centre pivot, +Y up and scoop opening toward +Z. The visual child contains the axis conversion. Three approximate primitive colliders (two boxes and one capsule) are supplied, with no Rigidbody or interaction controller. They approximate the overall tool and are not an exact simulation of the open scoop or D handle. Root is not marked Static. Unity contains three 2K textures: BaseColor, Normal and MetallicSmoothness. MetallicSmoothness uses red=Metallic, alpha=1-Roughness, green/blue=0. Import without sRGB, assign to URP/Lit Metallic Map, use Metallic Alpha as smoothness source and Smoothness=1. Normal is imported as Normal Map; BaseColor uses sRGB. Material tint and map strength can be adjusted normally.

## Contents and use
Blender, FBX/OBJ, Unity URP, source PBR maps, packed Unity map, presentation images and documentation. One tool, no extra variations, rig, LOD, scripts or gameplay. Blender studio lighting is not a separate game asset. Unreal integration has not been tested; FBX/OBJ and source PBR maps are supplied for manual setup. Read your marketplace licence for permitted use; asset redistribution as a standalone product is not licensed by this guide.

## Production disclosure
AI-assisted Python scripting was used for geometry generation and material preparation, under human references, repeated design review and manual fastener placement. Presentation images are Blender renders of the delivered geometry. No scanned surfaces or AI-generated raster images are included.
