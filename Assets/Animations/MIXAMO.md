# Mixamo Walking Animations Guide

Add idle and walk animations to the Student character using [Mixamo](https://www.mixamo.com) (free Adobe account).

## Why Mixamo?

The Student GLB has a skeleton but **no animations**. Mixamo auto-rigs humanoid characters and provides free walk/idle clips that work with Unity's Humanoid system.

## Mixamo error: "Unable to map your existing skeleton"

**Do not upload `student.fbx` directly.** That file already contains a Blender skeleton (`DEF-*` bones). Mixamo Auto-Rigger only works on **mesh-only** characters with **no bones**.

| File | Has skeleton? | Mixamo upload? |
|------|---------------|----------------|
| `student.fbx` | Yes (Blender rig) | No — causes this error |
| `basemesh.fbx` | Yes | No |
| `student_mesh_for_mixamo.obj` | No | Yes — use this |

## Step 1 — Export mesh-only file for Mixamo

In Unity, run:

**Tools > School Explorer > Export Student Mesh For Mixamo**

This creates:

```
Assets/Animations/Mixamo/Upload/student_mesh_for_mixamo.obj
```

Then:

1. Go to [mixamo.com](https://www.mixamo.com) and sign in.
2. Click **Upload Character**.
3. Upload **`student_mesh_for_mixamo.obj`** (not student.fbx).
4. Wait for **Auto-Rigging** — drag the chin/wrist/ankle markers if needed on the chibi.
5. Click **Next** until rigging completes.

### Manual alternative (Blender)

If the OBJ export looks wrong:

1. Import `student.fbx` in Blender.
2. Delete the **Armature** object (keep only the mesh).
3. Export as **FBX** or **OBJ** with no armature checked.
4. Upload that file to Mixamo.

## Step 2 — Download character + animations

After rigging succeeds on Mixamo:

1. Download the **rigged character** once:
   - Format: **FBX for Unity**
   - Skin: **With Skin**
   - Save to `Assets/Animations/Mixamo/Student_Rigged.fbx`

2. Download these **animations** (search in Mixamo):

| Animation | Suggested search | Example |
|-----------|------------------|---------|
| Idle      | "Idle" or "Breathing Idle" | Idle |
| Walk      | "Walking" | Standard Walk |

**Download settings for each:**

- Format: **FBX for Unity (.fbx)**
- Pose: **T-Pose** (only for the first character download if you get one With Skin)
- Skin:
  - **With Skin** — download **once** for the rigged character (optional, helps get Avatar)
  - **Without Skin** — use this for Idle and Walking animation files
- Keyframe Reduction: **none**
- FPS: **30**

Save files into:

```
Assets/Animations/Mixamo/
```

Example names:

```
Assets/Animations/Mixamo/Idle.fbx
Assets/Animations/Mixamo/Walking.fbx
```

## Step 3 — Import settings in Unity

For **each FBX** in the Project window:

1. Select the FBX → **Inspector**
2. **Rig** tab:
   - Animation Type: **Humanoid**
   - Avatar Definition: **Create From This Model** (character with skin)  
     OR **Copy From Other Avatar** (animation-only files → pick the Student/Mixamo avatar)
3. **Animation** tab:
   - Uncheck **Import Animation** if the file has no animation (mesh-only)
   - For animation files: ensure **Import Animation** is checked
4. Click **Apply**

## Step 4 — Auto-setup in Unity

Run:

**Tools > School Explorer > Setup Mixamo Animator**

This will:

- Find Idle and Walk clips in `Assets/Animations/Mixamo/`
- Create `Assets/Animations/PlayerAnimator.controller` (Speed 0 = idle, Speed 4 = walk)
- Wire the **Player** prefab with `Animator` + `PlayerAnimator`

## Step 5 — Test

1. Open `Assets/Scenes/SchoolOpenWorld.unity`
2. Press **Play**
3. Move with **WASD** or the on-screen joystick — the Student should idle when still and walk when moving.

## How it works in code

| Script | Role |
|--------|------|
| `ThirdPersonMover.cs` | Moves the character; exposes `HorizontalSpeed` |
| `PlayerAnimator.cs` | Sets Animator `Speed` parameter from movement |
| `PlayerAnimator.controller` | Blends Idle ↔ Walk based on `Speed` |

## Troubleshooting

### Character still slides without animating

- Check **Player** prefab has **Animator** with a controller and valid **Avatar**
- Run **Tools > School Explorer > Fix Player Pink Material** if materials broke

### Animations look wrong / twisted

- Use the **Mixamo-rigged FBX (With Skin)** as the player model — it matches the animations
- After importing `Student_Rigged.fbx`, run **Tools > School Explorer > Setup Mixamo Animator**
- The original `studentpr.glb` skeleton differs from Mixamo; animations won't fit it without the Mixamo rig

### Pink character after switching to Mixamo FBX

- Run **Tools > School Explorer > Fix Player Pink Material**
- Or assign glTF/URP materials manually on the new mesh

### Walk speed doesn't match animation

- Select **Player** → `ThirdPersonMover` → adjust **Move Speed** (default 4)
- Select `Assets/Animations/PlayerAnimator.controller` → open **Locomotion** blend tree → set walk threshold to match **Move Speed**

## Optional — More animations

Add more Mixamo clips (Run, Jump) to `Assets/Animations/Mixamo/`, then extend the Animator Controller blend tree or add states in the Unity Animator window.
