# Parshuram arena player

Active rigged source: Assets/3DModels/Parshuram_BaseModel/Parshuram_BaseModel.fbx.
The importer uses a scale of 150 to match player height. The player uses Parshuram_PlayerAvatar.asset, built from the imported meter-scale rest transforms. The FBX-generated avatar reports humanScale 109.492; the corrected player avatar reports 1.094921.
ParshuramPlayer, ShastraPlayer and the ForestArena PlayerArmature use the new mesh and avatar while retaining combat, movement, weapon and camera bindings.

Outfit meshes are in Assets/3DModels/Parshuram_BaseModel/Outfit. They reuse the existing sage hair, cream dhoti with red border, saffron sash and rudraksha materials. Clothing is rebound to the new skeleton; the covered body triangles are removed from a derived body mesh. The original FBX remains intact. Hair follows the head; clothing and jewelry follow their assigned bones. Legacy fit/physics components were removed from the replacement pieces because they restore meshes authored for the previous body.

The old base model has been deleted from Assets after Unity dependency checks found no remaining scene, prefab, material or asset references. Backup: Artifacts/ModelArchive/2026-11-04/OldParshuramBase.zip.
The unused young_parshuram folder is also deleted. Backup: Artifacts/ModelArchive/2026-11-04/Unused_YoungParshuram.zip. Restore that backup before using the historical recovery snapshot Assets/_Recovery/0 (6).unity.
Chapter1_parsuram_young remains because Chapter1JamadagnisAshram uses it.

Front and back outfit review images: Screenshots/Parshuram_Outfit_Front.png and Screenshots/Parshuram_Outfit_Back.png.


Weapon grip initialization preserves the rig transforms and rebinds the Animator after HumanPoseHandler sampling; this prevents spawn-position offsets from entering the new avatar's cached body pose.


Verification: Unity script compilation succeeded. Play mode advanced beyond frame 2500 with humanoid scale 1.094921, hips near local Y 1.07, and no missing bones on the replacement renderers. Animated front/back renders were inspected: Screenshots/Parshuram_PlayMode_Verified.png and Screenshots/Parshuram_PlayMode_Back.png. Returned to Edit mode after verification.

