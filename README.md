# Base2DPlatforms

A Unity 2D platformer. Play the scene `Assets/Scenes/TimeAttack` and reach the green flag.

## How to start

1. Clone the repository and open the project folder in Unity **6000.3.10f1**.
2. Open the scene `Assets/Scenes/TimeAttack`.
3. Press Play.

If the scene is missing, choose **Curso → Crear nivel Time Attack** in the Unity menu. The scene is first in Build Settings, so the restart button loads it again.

## Controls

A jump works only while the character is standing on the ground. The character turns to face the direction of movement.

| Action | Keyboard |
| --- | --- |
| Move left | `A` or Left Arrow |
| Move right | `D` or Right Arrow |
| Jump | `Space`, `W`, or Up Arrow |

## What to do

Three hearts are shown at the top left. The coin counter is at the top right.

Reach the **green flag** at the end of the level. The screen then shows **¡Nivel completado!**. Coins are optional.

The level has two forks. A jump takes the upper path. Staying on the ground drops you onto the lower path. The paths meet again, then a shared stretch leads to the finish.

- **Red flag** — a checkpoint. It works once, turns yellow, and becomes the place you return to after a hit or a fall.
- **Coins.** There are **13** coins. The counter at the top right reads `0/13`.
- **Half heart** restores half a life.
- **Spring** launches you upward when you land on it from above.
- **Enemies** walk along platforms or fly. Jumping on one from above defeats it and bounces you up. A hit from the side removes one heart.
- **Spikes** remove one heart.
- **Falling** off the level removes one heart and sends you back to the last checkpoint. With no checkpoint yet, you return to the start.

After you lose a heart, the character blinks for a short time. Hits do not land while the character is blinking.

## If you lose

When no hearts are left, the screen shows **Sin vidas**. The **Reintentar** button starts the level again.
