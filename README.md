# Jelly Siege
**[▶ Play in browser](https://saturaspace.com/play/jelly-siege/)**

Swipe from your jelly hives to send blob armies across the sea and take every island from the rival colours.

![Jelly Siege gameplay](media/gameplay.gif)

<p>
  <img src="media/still-swipe.jpg" width="200" alt="Swiping from the blue jelly to a grey island">
  <img src="media/still-swarm.jpg" width="200" alt="Two blue hives pouring into the giant grey island">
  <img src="media/still-war.jpg" width="200" alt="Four colours fighting over the archipelago">
  <img src="media/still-victory.jpg" width="200" alt="Victory screen">
</p>

## How to play

- **Press on a blue jelly and drag** to another island, then let go: every blob in that hive pours out and hops across the sea to it.
- **Slide over more blue jellies** on the way to send them all at once. On a desktop you can also click your jelly, then click the target.
- A blob that reaches an enemy or grey island knocks one off its number. Below zero, the island turns blue. Blobs that reach your own island reinforce it.
- Your islands breed new blobs; big islands with a crown breed faster. Grey islands never grow. Blobs of two colours that meet on the water pop each other.
- **Wipe out every rival colour** to clear the level. Red, yellow and purple jellies play the same game against you and against each other.
- Eight maps, then they come back mirrored and harder. The ↻ button restarts the level. Your level is saved.

## How to open it

1. Unity **6000.5.4f1** (Universal Render Pipeline, Input System).
2. Open the project folder, open `Assets/Scenes/Game.unity`, press Play.

Everything (islands, jellies, sea, UI, sounds) is built from code at start: see `Assets/Scripts/Game.cs` and
`Assets/Scripts/Levels.cs`. The blob armies are drawn with GPU instancing, and blobs of different colours find each
other through a small spatial hash.

## Made by SATURA FOUNDRY

Every day [SATURA FOUNDRY](https://saturaspace.com/games) reads what is trending on Poki and itch.io, and an AI agent
builds a new original game around one rising mechanic in [Satura Space](https://saturaspace.com)
([GitHub](https://github.com/saturadev/satura-space)). This one, SATURA FOUNDRY game #5, was inspired by
[Country Balls World War on Poki](https://poki.com/en/g/country-balls-world-war), the game with the fastest rating
growth on Poki's new list, part of a wave of map conquest games.

A Claude agent compared the trending lists with earlier snapshots, picked the territory conquest mechanic, designed its
own game around it (jelly hives on little islands, blob armies, rival colours that fight each other), built it in Unity
through Satura Space, playtested every level with an autopilot bot and simulated swipes while reading the game state,
and filmed its own gameplay for the trailer.

More games: https://saturaspace.com/games

## Model and cost

Claude Opus 5.5, high effort, in Claude Code: about **45 active minutes**, **$6.08** at Anthropic API list prices
(9,628,582 input tokens incl. cache, 102,092 output tokens). This is an estimate at API prices.

## Credits

- Font: [Lilita One](https://fonts.google.com/specimen/Lilita+One) by Juan Montoreano, SIL Open Font License 1.1.
- Music: generated with Suno for this game (not covered by the MIT licence).
- Sound effects: synthesised in code.
- Code: written for this game. The UI sprite helpers, the frame recorder and the effect shader come from our earlier
  Foundry game [Rubble Rush](https://github.com/saturadev/rubble-rush) (MIT).
- Inspired by Country Balls World War on Poki: https://poki.com/en/g/country-balls-world-war

Code and art: MIT, see [LICENSE](LICENSE).
