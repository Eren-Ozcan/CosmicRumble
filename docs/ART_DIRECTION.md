# CosmicRumble: Art Direction (working notes)

Last updated: 2026-12-10 · Status: **candidate, not decided**

Nothing in this file is binding. `docs/VISION.md` still wins every conflict. On 2026-12-10 the
user said that every earlier art decision was temporary and reopened the whole question (world,
drawing style, UI look). That includes the "Galactic Rumble Show" theme of 2026-07-30, the style
direction picked on 2026-09-10, `ART_MASTER_PROMPT.md` and the current look of `UiTheme.cs`.
Treat those as history, not as rules.

## Candidate direction (kept on file, not locked)

The user's own character concept sheets from September 2026, made in Google Flow. Nine
characters, each with a turnaround, an expression grid, a palette and action poses:

| Name | Type |
| --- | --- |
| Nova | young cosmic traveller, silver hair, navy jacket with a yellow lining |
| Wren | silver-haired woman in a long navy coat |
| Sable | small, agile, green-haired |
| Orn | heavyweight in navy and orange gear |
| Riko | scrappy pirate with a ponytail |
| Vell | lavender drifter with a ringed grey planet |
| Tika | small alien creature |
| Grav | heavy repair robot |
| Ember | red-haired fighter from a volcanic planet |

What the sheets have in common:

- Anime-influenced 2D drawing, two-tone cel shading, clean outlines.
- Dark navy and black clothing with cyan energy lines, plus one accent colour per character
  (Nova yellow, Ember orange, Vell lavender).
- Every character carries a small planet of their own and visible gravity energy, which ties the
  cast to the game's core mechanic, the gravity-bent shot.
- Dark space backgrounds with purple and blue nebulae.
- Distinct archetypes rather than a uniform: a traveller, a heavyweight, a pirate, a creature, a
  robot.

The implied world: travellers who sense and bend gravity. No fiction has been written for it.

The sheets are not in this repository (concept and marketing art stays out of the public repo).
They are in the user's Flow account; the exact location is in the session memory, not here.

## What the user said they want (2026-12-10)

- A character that appeals to everyone and has personality without putting anyone off. The
  example given was the default hero of a well-known brawler game: clean likeable face, one
  memorable hairstyle, one signature accessory, casual clothes, confident stance.
- The overall feel of mainstream competitive mobile games, without copying any of them.
- Not cozy.

## Tried on 2026-12-10 and rejected

Kept so the same ground is not covered twice.

| Attempt | Verdict |
| --- | --- |
| Worlds: feuding neighbours on tiny home planets, snack galaxy, toy box | "not good" |
| World "cosmic gold rush" (rival miner crews), painterly key frames | only fit for store art |
| Cut-paper style board (four scenes, two palettes) | too cozy |
| Four hard tones: comic ink, neon arcade, ink print, graffiti sticker | none chosen |
| Glossy mainstream mobile set (match screen, lineup, menu) | characters wrong, generic, looked AI-made |
| Flat two-tone caricature miners, giant-head and stocky proportions | rejected |
| Three stylised hero candidates in casual clothes (3D cartoon render) | "much better" |

The gold rush world was dropped by the assistant after the user pointed to the Flow cast; the
user has not confirmed that.

## Open questions

- Is the Flow cast the direction, or only Nova as a reference point?
- Which five of the nine characters make the game (the design needs 5 characters x 3 tiers)?
- The in-match version: the sheets use tall proportions that will not read at the size a
  character has on a phone. A simplified, bigger-headed in-match form has not been designed.
- Planets: destruction cuts 2D holes, so a planet probably has to be drawn as a cross-section
  with a designed interior, not as a lit ball. Not tested in this style.
- UI look, VFX, icons, avatars: nothing derived yet.
- `docs/VISION.md` says "toylike"; this cast reads as cool anime instead. If the direction is
  chosen, that wording needs the user's approval to change.
- The in-match placeholder `Assets/Art/Sprites/Characters/player_15.png` resembles a well-known
  platform-game character and should be replaced before release, whatever direction wins.
