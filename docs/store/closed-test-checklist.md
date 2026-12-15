# CosmicRumble — what is left before the closed test

Written 2026-12-23. "Checked" means it was read from the code, the live site or the Play API on
that day. "Open the Console" means it could not be seen from here and has to be looked up there.
Steps marked **owner OK** face outward: ask the owner right before doing each one.

## Where it stands

| Item | State | How it is known |
|---|---|---|
| Play app `com.yilkgames.cosmicrumble` | Exists, no release on any track | Play API, `play_publish.py check` |
| Upload access for the publish script | Works | same call |
| Upload keystore | Exists in the private studio repo | folder checked |
| Signed AAB, version code 1 | **Outdated** (2026-09-06): built before the new characters, maps and menus | file date |
| Target API 36, 16 KB pages | Met by the old AAB; the installed SDK is the same | manifest and `.so` files read |
| Advertising ID permission | Not in the old AAB | manifest read |
| Privacy and deletion pages | Live, both describe CosmicRumble | pages read |
| Privacy link in the game | Present (`LegalLinks.cs`) | code |
| Chest odds shown before buying | Present | code, smoke test |
| Gem prices | Decided: three packs on sale | `iap-pricing.md` |

## 1. In the project, before the build

- [x] **App icon.** Nova on a plain sky, chosen by the owner on 2026-12-23. The files are in
  `Assets/Art/AppIcon/` and fill every Android icon slot (adaptive, round, legacy). Not yet seen on
  a phone: look at it on the home screen after the first build.
- [x] **Account deletion inside the game.** Settings > Account > DELETE ACCOUNT, for guests too
  (`AccountDeletion.cs`, `AccountDeletionUI.cs`). What it deletes is in `data-safety.md`.
- [ ] **Account deletion page.** The live page still sends CosmicRumble players to the email route.
  Add the in-game route once a build with it is out. (**owner OK**, the site is deployed by hand)
- [ ] **Minimum Android version.** `AndroidBuildTool.cs` sets API 23. Play's automatic protection
  rejected API 23 for Arrow Crack. Raise it to 24, or keep that protection off.
- [ ] **Version code.** 1 is free, because nothing was ever uploaded. Raise it only after an upload.
- [ ] **Paid costumes look the same in a match** (TODO D4). Testers who are not licence testers pay
  real money, so either finish the tier art or keep the gem products inactive during the test.
- [ ] **Phone pass** on the new build: menus, a bot match, the tutorial, the back button on
  Android 16, sign-in, an online match with two devices.

## 2. Build

- [ ] Signed AAB with `Tools > Android > Build Signed AAB`. (**owner OK**)
- [ ] Check the signature against the upload key, the target API, the 16 KB alignment and the
  permissions; revert what Unity changed on the side.

## 3. Play Console (studio account)

- [ ] **Store listing:** copy is ready in `store-listing.md` (EN, TR). The 512x512 icon
  is ready in the private pictures repo (`CosmicRumble/app-icon/`). The feature graphic and phone
  screenshots do not exist yet; they go to the same place. (**owner OK** to save)
- [ ] **App content**, open the Console and look at "Completed" first: privacy policy, ads (none),
  app access, target audience 13+, content rating, data safety (`data-safety.md`), advertising ID
  (none), government, finance, health.
- [ ] **Content rating:** answer yes to in-app purchases, to random items bought with paid currency
  (the epic chest) and to online play between users.
- [ ] **Trader status for the app:** yes, with `https://yilkgames.com/privacy-policy/#terms`.
- [ ] **Countries.** Leave Brazil out: paid random rewards are banned there in games minors are
  likely to use, and the epic chest costs gems. Check Belgium's rule before including it; it was
  not verified for this list.
- [ ] **Closed track:** testers list "Kapalı test testers", feedback `yilkgamesstudio@gmail.com`.
  The testers on that list are not emailed (owner rule, `STUDIO.md`).
- [ ] **Upload and send for review** with `play_publish.py`, dry run first. It cannot be undone.
  (**owner OK**)

## 4. After the first upload

- [ ] **Play signing key:** add its SHA-1 as a second Android credential in Play Games Services,
  otherwise sign-in fails silently for builds that come from Play.
- [ ] **Three gem products:** `gem_pack_100`, `gem_pack_550`, `gem_pack_1200`. IDs are permanent.
  (**owner OK**)
- [ ] **Receipt validation:** paste the licence key, turn the define on, build again and prove it
  with a licence tester (`iap-receipt-validation.md`). Do this before the products are active.
- [ ] Buy the smallest pack once from the closed track (STORE-02).

## 5. Unity Dashboard (production environment)

- [ ] Create and enable three event schemas; names and types are in `TODO.md`, E3. Without them the
  events are dropped, and the test cannot answer the retention question.
- [ ] After the first testers play, confirm that one of each event arrives as valid.
- [ ] Optional: deploy `submit-match-result` (`docs/cloud-code-setup.md`). Until then a modified
  client can inflate its trophies.

## Host crash: does it block this version?

Recommendation: **no, ship the closed test with it.** When the host quits normally the match goes on
after 3.6 to 5.9 s. Only a crash or a killed app freezes it for 111 to 114 s, because the lobby
service takes 99 to 108 s to notice a dead host. The match does resume, and nobody loses trophies.
A player's own device cannot shorten that wait, so a fix means changing how a dead host is detected
and testing it with several devices. The closed test can show how often it happens. Decide again
before production, because pillar 4 says nobody should sit waiting. (owner decision)

## The 14-day clock

Production access needs at least 12 testers who stay opted in for 14 days in a row. The studio's
other three closed tests use the same list and had 0, 1 and 2 testers on 2026-12-23, so publishing
the build does not start the clock by itself.
