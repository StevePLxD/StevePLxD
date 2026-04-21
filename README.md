# Ball Arena – Unity 2D

100 balls battle on a closed arena for 30 seconds. Blue team vs Red team, each with two distinct skills.

---

## Skills

| Team | Skill 1 (Active) | Skill 2 (Passive) |
|------|-----------------|-------------------|
| **Blue** | **Dash** – lunges at nearest enemy at full speed (CD 3-6 s) | **Shockwave** – every enemy hit radiates a push wave to nearby reds |
| **Red**  | **Shield** – absorbs the next incoming hit (CD 4-7 s) | **Magnet** – periodically steers toward the nearest blue (CD 1.5-3.5 s) |

Hit-stop: time briefly freezes (0.08 s) on every enemy collision so bounces stay crisp.

---

## Setup (< 2 minutes)

1. **Create a new Unity 2D project** (Unity 2021 LTS or newer).
2. Copy the four scripts into `Assets/Scripts/`:
   - `Ball.cs`
   - `BallRegistry.cs`
   - `GameManager.cs`
   - `GameBootstrap.cs`
3. Open `SampleScene` (or create an empty 2D scene).
4. Create an **empty GameObject** (GameObject → Create Empty), name it `Bootstrap`.
5. Add the **GameBootstrap** component to it.
6. Press **Play** – everything is generated at runtime.

No prefabs, no extra assets, no packages needed beyond the default Unity install.

---

## Tunable parameters (Inspector on Bootstrap GameObject)

| Field | Default | Description |
|-------|---------|-------------|
| Match Duration | 30 s | Length of one fight |
| Hit Stop Seconds | 0.08 s | Freeze duration on collision |
| Arena Half W/H | 8.5 / 4.6 | Arena size in world units |
| Balls Per Team | 50 | 50 blue + 50 red = 100 total |
| Ball Radius | 0.26 | Visual and physics radius |

---

## How winner is decided

At time-up (or when one team is fully eliminated) the team with the **highest total HP remaining** wins.
The game ends in dramatic slow-motion (0.25× speed).
