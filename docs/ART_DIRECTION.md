# CosmicRumble: Art Direction (working notes)

Last updated: 2026-12-23 · Status: **character direction chosen (the Flow cast); the rest is open**

On 2026-12-23 the user chose the Flow cast as the direction. Everything not listed as chosen here is
still open, and `docs/VISION.md` still wins every conflict. On 2026-12-10 the
user said that every earlier art decision was temporary and reopened the whole question (world,
drawing style, UI look). That includes the "Galactic Rumble Show" theme of 2026-07-30, the style
direction picked on 2026-09-10, `ART_MASTER_PROMPT.md` and the current look of `UiTheme.cs`.
Treat those as history, not as rules.

## Chosen direction: the Flow cast (user, 2026-12-23)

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

**The five in the game (user, 2026-12-23): Nova, Ember, Tika, Grav, Vell.** Wren, Orn, Riko and Sable
are spares.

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

## In-match form: tests (2026-12-23)

**Chosen by the user: 3 heads tall, dark clothing as on the concept sheet, and no white outline**
(rejected the same day); only the drawing's own dark outline. A squat, huge-headed Nova (the placeholder's proportions) was
drawn and rejected by the user as too fat.

First test:

Nova was redrawn as a side-view sprite at 3, 2.5 and 2 heads tall and scaled to the size a character
has in a match: about 99 px on a 1080p phone (1.1 world units, camera size 6) and 60 px zoomed out.

- The face, eyes and hair read best at 2 heads tall; at 3 heads the face is lost at 60 px.
- At every proportion the navy jacket and dark trousers sink into the dark space background. Only the
  hair and face stand out. The in-match version needs a light rim or outline and lighter clothing
  values than the concept sheets.
- All three are narrower than the current placeholder, so they look smaller at the same height.
- The mock-up used a plain dark backdrop and one still pose.

Second test, the rejected squat Nova in strict side profile, composited at 99 px on the game's own `planet.png` at
scene scale (still not a capture from the running game):

- The body shape was rejected; the colour and outline findings below still hold.
- The match background today is a flat mid blue (camera colour in `SampleScene`), not dark space. A
  bright blue jacket reads well on dark space but weakly on that blue.
- A thick off-white border around the silhouette separates the character on both backgrounds.
  **Rejected by the user: no white outline.**

Third test, the chosen Nova drawn on the player's character in a live offline match (1920x1080, camera
size 6, one still pose):

- Hair, face and silhouette read on the real planet and background (this shot still had the border).
- The figure is slimmer than the placeholder, so it covers less of the unchanged capsule collider.
- Walking, aiming with a weapon and facing left were not tested.

The other four were drawn the same day in the same style. **All five were approved by the user.** They
were checked in a live offline match without the white outline:

- All five silhouettes are easy to tell apart. Tika and Grav keep their own shapes at the same height.
- Vell is the weakest: thinner body and smaller face than the rest, partly because her tall hair uses
  up the shared height. She wears dark leggings instead of the bare legs on her sheet.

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

- The three costume tiers of each of the five characters.
- The match background: today's flat blue or dark space.
- Planets: since 2026-12-24 a crater has a dark outline, a bright lip and a shadow (`CraterRim.cs`;
  the holes that `planet_with_hole_1280.png` starts with are baked with the same rim). The user has
  not seen it yet. A designed interior (cross-section) is still untested.
- UI look, VFX, avatars: nothing derived yet. (App icon: done, Nova, `Assets/Art/AppIcon/`.)
- `docs/VISION.md` says "toylike"; this cast reads as cool anime instead. The direction is
  now chosen, so that wording needs the user's decision.
- The old in-match placeholder `player_15.png` is no longer used by the player prefab (2026-12-23);
  the unused file is still in the repository.
