# CosmicRumble: Vision
Last updated: 2026-12-10 · Status: approved (2026-12-06)

## One sentence
Turn-based artillery duels (2-8 players) on tiny planets where every shot bends through local gravity, played in a funny, toylike, cartoon-spectacle arena.

## Pillars (priority order; the higher one wins a conflict)
1. **The clever bent shot.** I feel smart when I read the gravity and a curved shot lands. (CLAUDE.md:4, store-listing.md:25, 33-34) `[flexible]`
2. **Playful chaos, never grim.** Explosions are big and flashy but cartoon, funny and family-friendly: no blood, no realism. (ART_MASTER_PROMPT.md:100-102, 122-124) `[firm]`
3. **One more round.** Short turns (15 s) and quick duels make me want another match and a bit more progress (trophies, chests, costumes). (README.md:11, TODO.md:341-377) (inferred) `[test]`
4. **Everyone stays in the fight.** A match is never ruined by one player dropping or by waiting; host migration is required. (TODO.md:1266-1271) `[flexible]`
5. **A battlefield I can wreck.** Terrain breaks and stays broken, so the arena changes as the match goes on. (store-listing.md:41-43) (inferred as a pillar) `[test]`

## The finished game (1.0)
- Android first (landscape only), 2-8 players online; modes 1v1, FFA 3-8, 2v2, 3v3, 4v4, 2v2v2v2; Quick Match stays 1v1 ranked, party modes friendly only. (TODO.md:1524-1525, 1639-1641, 1967-1972, 1994-1996) `[firm]`
- Offline hotseat and Training with passive bots; Training grants no rewards. (TODO.md:587-611) `[firm]`
- 5 characters x 3 costume tiers = 15 costumes (user decision, cut from 150); 10 weapons and abilities, SuperJump included; 50 achievements; 14 quests. (TODO.md:272-276, 489-492; MasterPrompt.md:375-445; weapon count: user 2026-12-06) `[firm]`
- 7 UI languages (EN, TR, ZH, ES, JA, KO, DE). (README.md:5, TODO.md:527-535) `[flexible]`
- Map variety (2-3 planet layouts; today 1). (TODO.md:142-146) `[test]`
- iOS after Android; Steam is frozen and may never happen. (TODO.md:268, 1524-1525) `[flexible]`

## Never
- Realistic, bloody or dark visuals. (ART_MASTER_PROMPT.md:100-102)
- Ads (IAP only, gem packs). (store-listing.md:51, data-safety.md:22-23)
- A fake wind readout: the game has no wind mechanic, so the HUD shows none. `[flexible]` (docs/UI_DESIGN_KIT.md:124-126; a current fact, not a ban on wind)
- Ending everyone's match because one player dropped. (TODO.md:1266-1271)
- Separate Steam and mobile matchmaking pools. (TODO.md:1102-1106)
- Rewards or progression from Training; bots in ranked. (TODO.md:610-611, 175-176)

## Open questions
- Gem pricing and chest odds, before the closed test starts (decided by: user)
- Steam go/no-go and iOS track (decided by: user)
- Server-side economy validation before or after launch (decided by: user)
- Is "one more round" progression enough to retain players (decided by: data)

## Change log
- 2026-12-06: first draft extracted from the project docs; pillars are inferred, not user-approved.
- 2026-12-06: approved by the user in one batch, with the recommended answers to the open questions.
- 2026-12-10: the user removed "Ads" from the Never list; ads are now allowed alongside IAP. Same day: opt-in rewarded ads only; interstitials and banners are banned.
- 2026-12-10: the user reversed that the same day: no ads of any kind, the Never item is restored as it was.
