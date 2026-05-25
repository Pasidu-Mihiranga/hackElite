# Chibi Built-In Animations

The Styloo Student model includes these animations (no Mixamo needed):

| Clip | Take name |
|------|-----------|
| Idle | `root_armature_student\|anim_iddle` |
| Idle alt | `anim_iddle.001` |
| Idle crouch | `anim_crouchiddle` |
| Crouch | `anim_crouch` |
| Uncrouch | `anim_uncrouch` |
| Walk | `anim_walk` |
| Run | `anim_run` |
| Jump | `anim_jump` |
| Flip | `anim_flip` |
| Push | `anim_push` |
| Dying | `anim_dying` |

## One-click setup

In Unity run:

**Tools > School Explorer > Setup Chibi Animations**

This:

1. Imports clips from `Assets/Characters/Student/student.fbx`
2. Creates `Assets/Animations/ChibiPlayer.controller` (Idle at Speed 0, Walk at Speed 4)
3. Wires the **Player** prefab with `Animator` + `PlayerAnimator`

## Test

1. Open `Assets/Scenes/SchoolOpenWorld.unity`
2. Press **Play**
3. Stand still → **Idle** animation
4. Move with joystick/WASD → **Walk** animation

## Add run animation (optional)

Open `ChibiPlayer.controller` in the Animator window, add **Run** to the blend tree at Speed 6+, or duplicate the setup script pattern.

## Troubleshooting

- **T-pose / no animation:** Run **Tools > School Explorer > Setup Chibi Animations** again
- **Pink character:** Run **Tools > School Explorer > Fix Player Pink Material**
- **Animations don't play:** Ensure Player has `Animator` with `ChibiPlayer.controller` and a valid **Avatar** from `student.fbx`
