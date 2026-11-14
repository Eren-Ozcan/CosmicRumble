# CosmicRumble

## Vision (summary; full text in docs/VISION.md)
Pillars, in priority order: 1) The clever bent shot 2) Playful chaos, never grim 3) One more round 4) Everyone stays in the fight 5) A battlefield I can wreck
Never: realistic/bloody/dark visuals; forced ads (rewarded opt-in only); ending a match because one player dropped; rewards from Training.
Read docs/VISION.md before designing a new feature or a pillar-related change.
Stop and ask the user when a task conflicts with a firm item or the Never list.
Never edit VISION.md without the user's approval; update this summary in the same step.

## Project
2D multi-planet turn-based combat game (Worms + Crazy Planets style).

- Engine: Unity 2D, C#
- Physics: Custom gravity — Unity's default gravity (`Physics2D.gravity`) is DISABLED
- Character: 360° surface movement, vectorial attraction
- Weapons/Abilities: Pistol, RPG, Shotgun, Grenade, BlackHole, Teleport, Shield, BatHammer, Bomb
- Multiplayer: integrated with Unity NGO and Multiplayer Services (host/join by code) — current phase and what is left are in the "Multiplayer" section of `TODO.md`

## Folder Structure
```
Assets/Scripts/
├── Gravity/      → GravitySource, GravityBody, GravityManager
├── Character/    → PlayerController2D, CharacterHealth, CharacterAbilities
├── Abilities/    → IAbility + all abilities
├── Projectile/   → ProjectileBase hierarchy, TrajectoryPredictor
├── Managers/     → TurnManager, UIManager
├── Planet/       → DestructiblePlanet, BombExplosion
└── UI/           → HealthBarUI, TurnTimerUI, ToggleSkillPanel
```

## Critical Rules (Non-Negotiable)
1. Unity default gravity (`Physics2D.gravity`) is never enabled.
2. Velocity is never set directly — use `AddForce`.
3. Every ability must implement `IAbility`.
4. `FixedUpdate` → physics, `Update` → input/UI.
5. No action may be taken without `TurnManager` approval.
6. Don't say "done" before tests pass.

## Slash Commands
- `/analyze [system|file]` — analyzes the specified system (gravity, turn, trajectory ...) or file in depth, maps the data flow, suggests improvements.
- `/review [file]` — performs a 5-lens code review covering physics, architecture, performance, Unity usage and gameplay.
- `/optimize [file|system]` — reports performance (FPS, GC, object pool) and code quality (SOLID, refactor opportunities) analysis with P0/P1/P2 priorities.
- `/commit` — analyzes staged changes and suggests a semantic commit message.

## Backlog
For deferred work (costumes, quest content, audio content, multiplayer, full key rebinding, cloud save, etc.) see `TODO.md`.

## Store / Marketing Assets

Pictures repo folder: `C:\Projects\pictures\CosmicRumble\`.

## Licensing

Proprietary repo (all-rights-reserved `LICENSE`, Yilk Games); never replace it or
leave a scaffold's LICENSE in the root. Third-party components go in
`THIRD-PARTY-NOTICES.md`. New font, SDK, addon or asset pack: keep its licence text
next to it (`Assets/Fonts/OFL_*.txt` for OFL fonts, a `LICENSE` file for MIT
components), add a row to the notices, and make sure OFL text reaches the shipped
build.

`Assets/TextMesh Pro/Examples & Extras/` was removed: 136 unreferenced demo
files (6.2 MB), whose `Resources/` subfolder forced assets into every build,
including the one font in the package with no accompanying licence text
(`Electronic Highway Sign`). Don't re-import it — if TextMesh Pro is ever
reinstalled, delete that folder again.

## UI Design Kit

All menu/panel/HUD visuals follow the CosmicRumble UI Kit design file. Colours, type
scale and tap sizes live in `Assets/Scripts/UI/UiTheme.cs` — **never** hard-code a
colour in a panel. Every button must pass the play-mode audit
(`Tools > UI > Run Button Audit`), which checks listeners, raycast reachability and the
minimum tap size on the same code path a mouse and a finger use. Details and the design
file's location: `docs/UI_DESIGN_KIT.md`.

## Commits
Every commit must be a real working state (clean build, play-tested when possible). Commit and
push only when the user asks.
