# AXIS-FALL (Unity project "ClaudeTest")

Multiplayer FPS where portals change your gravity. Unity 6000.6.8f1, URP, Netcode for GameObjects 2.13.3,
Unity Relay (com.unity.services.multiplayer 2.4.1), old Input Manager. All game code is in `Assets/GravityPortals`.
GitHub: benslav/AXIS-FALL-W-AI (branch `main`).

**Game design:** [GDD.md](GDD.md) says what the game is and why (pillars, rules, weapon and movement values, modes, maps, cut
ideas, open questions). Read it before design work. It is a living document; keep it true as part of the same change:
- Update it when a change alters something it describes: a value, control, rule, mode, map or status. Bug fixes, refactors
  and other work players wouldn't notice don't need an entry. Bump its "Last updated" date.
- Add a decision log row when the user decides, cuts or reverses something, with their reason. If they gave none, write
  "Requested"; don't invent one.
- Pillars, open questions and plans are the user's: propose changes to those and wait for a yes. Move an open question
  into the design once they answer it.
- Tell the user in a line what changed in it. Commit it with the change it describes, only when they ask for a commit.

## How the game works (non-obvious rules)

- **Portal gravity rule** (`Portal.GravityAfterPass`): your *fall direction carries through the portal*
  (TransferRotation applied to gravity), snapped to the nearest axis within 30 degrees. Drop into a floor portal ->
  you land on the surface the exit faces; walk through a door upright -> you come out upright relative to the exit
  door. Players, props, bolts and the server's validation all use this one function. The user iterated on this
  rule a lot; don't change it without being asked.
- **Seamless passes**: you arrive at the exact mirrored spot (no push-out; the exit surface stays ignored while
  you step out). The local player's camera uses its own smoothing (`GravityPlayerController.RenderPosition`,
  Rigidbody interpolation off locally) that is carried through the portal on a pass. Portal cameras match the main
  camera's HDR/MSAA, skip post-processing, clip exactly at the exit surface (oblique matrix, never the plain
  fallback), and the surface switches to `ZTest Always` in the last 15 cm so the wall behind can't flash in past
  the near clip. Each of these fixed a visible blip the user reported; keep them.
- **Networking**: owner-simulated movement, server-validated (speed, gravity only changes via a real portal pass,
  pass must start at the entrance and end at its exit). Server-authoritative hits with lag compensation
  (`NetworkGravityPlayer.StateAt`). Props/rockets are server-simulated, except
  the push a joined player's own rocket gives them: `PreviewBolt` applies it on their machine (`PredictSelfBlast`) and the
  server skips it, or a rocket jump would lose height to the round trip. The rocket prefab is still named `PlasmaBolt`;
  its looks come from `Rocket` at runtime.
- **Session flow**: `MainMenu` scene (build index 0) is also the lobby. Its NetworkManager persists across maps
  (`SessionFlow`); the copies that arrive with each map scene are destroyed (`NetworkHud.Awake`,
  `SessionFlow.Awake`). Players are spawned by `SessionFlow` when a map finishes loading (session NetworkManager
  has no PlayerPrefab). Opening a map scene directly still uses that map's own NetworkManager + `NetworkHud`
  (direct IP / Relay) for testing. `ConnectionApproval` does version check + names for both paths.
- **Lobby flow** (`LobbyState.Phase`, server-run timers): Lobby screen (code, players; the host presses Next) ->
  game mode vote (15 s) -> stage vote (20 s, cards in rows of 5: picture above name, sized to fit without scrolling) -> the map loads and every match
  starts with a 3 s countdown (`LobbyState.CountingDown`: players spawned, can look but not move, shoot or be hurt;
  `HoldFire` also covers a decided deathmatch). A vote ends 3 s after everyone has voted; ties and no votes go to a
  random one of the tied; the host can End vote now and sets the deathmatch limits on the mode vote screen.
  After a match everyone is back on the Lobby screen. Stage pictures are `Resources/MapThumbnails/<scene>.png`,
  rendered from each map's overview camera by `MapThumbnailRenderer` (Tools > Gravity Portals > Render Map
  Thumbnails; also once on its own after a compile when its `Version` goes up and no scene is dirty; Shifting
  Pavilion shows its fallback-seed layout). Rerun it after changing a map; cards without a picture show a colour.
- **Game modes** (`GameMode`/`GameModes`): Free play (open-ended, as before) or Deathmatch, voted in the lobby; the
  host sets the kill and time limits (kept in `LobbyState`, remembered in the host's PlayerPrefs).
  Deathmatch is free-for-all and server-authoritative: `PlayerCombat.score` = kills minus suicides (K, own
  explosives, void falls nobody gets credit for; a Turning Cube crush costs nothing, by choice). The server
  (`LobbyState.ServerBeginMatch` on map load, `ServerScoreChanged` after every death, `Update` for the clock) ends
  it at the kill limit or at time-up (a tie at the top goes to sudden death: the next unique leader wins). Once it's
  over nobody can shoot or be hurt, `MatchHud` shows the winner and the final board, and after
  `GameModes.ResultsSeconds` everyone goes back to the Lobby screen, which shows the last result. Maps opened
  directly have no `LobbyState`, so they're always Free play with no countdown. Teams don't exist yet (spawns and
  `HillZone` are only tagged for them).
- **Input**: gameplay asks `Controls.Down/Held(GameAction)`, never `KeyCode` or `PadButton` directly, and on-screen text uses
  `Controls.Prompt`, so players' own bindings (Settings > Controls, `ControlsMenu`) apply everywhere. A new action needs a
  `GameAction`, a default and label in `ControlBindings`, and a row in `ControlsMenu`. `ControlBindings` is pure data: a key
  has one use (assigning swaps), and only changes from the defaults are saved (PlayerPrefs, by enum name). Not bindable:
  looking, left stick, Esc / Menu, menu navigation (`PadMenu`). `GamepadInput` reads the controller; gameplay ignores it
  while the cursor is free, because its buttons then work the menus.
- **Settings** (`SettingsMenu`, static) are one set of screens shown by `MainMenuUI` (menu, lobby) and `SessionFlow` (pause
  menu), ticked by `SessionFlow`. While open, `Controls` reports nothing pressed and `HandleCursor` stands down; they close
  by themselves when a vote starts or the map changes. New settings go there and should take effect at once.

## Maps are generated by editor scripts

Every map scene is built by a script in `Assets/GravityPortals/Editor` (Tools > Gravity Portals > Build ...).
Each has an `EditorPrefs` version key; bumping its `Version` const makes it rebuild once on the next compile
(which overwrites the scene). Edit the builder, not the scene.

- `GravityArenaBuilder`: shared helpers only (`BuildScene`, `Block`, `Make`, `Link`, materials, prefabs); the Gravity Arena map itself was removed
- `TriGravityAtriumBuilder` (small = 3 gravity families; Large = 6 families, families 3-5 mirror 0-2 through the
  hall centre via `Pt`/`Dir`; mirror doors bridge the two halves)
- `EndlessPavilionBuilder` (wrap-around walls: `Portal.worldWrap` + `WrapAroundCopies`; layout from `PavilionLayout` with a
  fixed seed, `LayoutSeed`)
- `ShiftingPavilionBuilder` (same generator, new layout every match: `ShiftingPavilion` builds it at runtime from
  `LobbyState.MapSeed`, re-rolled on Back to lobby). `PavilionLayout` is pure data and deterministic per seed, so it
  can be checked outside Unity (compile it against `UnityEngine.CoreModule.dll` in a net8 console app; avoid
  engine-only calls like `Bounds.Contains` in the checker)
- `HollowFortressBuilder` (hollow cube, a full arena on all six inner faces round a void; layout data in
  `FortressLayout`, one colour palette per face, breakable shoji screens via `BreakableScreen` + `PlayerCombat`)
- `SkybridgeBuilder` (folded space station: floor and ceiling 40 m apart joined by a hull bend on +X, ~10 scaffolding
  bridges at random spanning floor to ceiling, sideways gravity on their 26 m walkways with airlock doors at both ends;
  floor and ceiling furnished separately at random; layout data in `SkybridgeLayout`, fixed `Seed`). The bend (the "fold") is
  walkable from floor to ceiling: `SpinGravity.fold` (`FoldField`) turns gravity only for those already pulled into it, close to
  its surface (walking on, or landing at up to 70 degrees); to everyone else it's a roof, and gravity off the fold stays fixed
  (leaving it in the air settles on the nearest axis, so from its middle half you keep +X, into the fold).
  A landing that jumps gravity rolls the view like a portal (`GravityPlayerController.settling`). Visible force fields
  (`ForceField.shader`) cap the three open sides and `VoidBounds` kills on touching them. `FallLanes` only steers bridge
  placement: changing it rearranges the map
- `MobiusSpinBuilder` (shown as "Möbius Spin" via `MapList.Pretty`; Skybridge station materials; built at scale
  `MobiusSpinLayout.S` (1.5: tubes 6 m across); spin-gravity
  station: two concentric rings round world Z, outer walkway gravity outward,
  inner corridor gravity inward, one twist gate pair between them (rail to rail, walk through either face: two portals back to back on a hidden slab, front linked to front, back to back); a glass hub walked on its inside; four round
  spoke tubes from holes in the inner ring to holes in the hub (walk anywhere round the wall, rounded lips at both
  ends); a door from the outer ring to the hub's top pole; layout data in `MobiusSpinLayout`). Spin gravity is the scene's
  `SpinGravity` component holding a `SpinField` (pure maths: rings keep their sign, tubes point away from their centre
  line, lips (2.5 m radius) point at the nearest point of their core curve, which is built so the lip meets the
  curved ring floor and the tube wall exactly; hub points out from the
  centre). `SpinGravity.Apply` runs every
  physics step and after a portal pass (players, props); the server checks it along the move
  (`SpinGravity.MatchesAlong`, 6 degrees). On spin maps the view turns with the floor on gradual curves and eases
  through two smoothing stages (`GravityPlayerController.EaseViewOnCurves`, view and aim only, not the body).
  Maps without the component are unaffected. The space round the station is playable: it kills only past 200 m from the axis
  or 100 m along it. A solid spindle (`MobiusSpinLayout.Spindle`) fills the axis outside the hub; keep it solid, because
  gravity flips for anyone crossing the axis. Hub glass colliders carry
  `ShootThrough`: hitscan shots and portal sight checks pass, players and bolts don't
- `MobiusGyroscopeBuilder` ("Möbius Gyroscope": three concentric 14 m wide rings on perpendicular axes (outer Z, middle X,
  inner Y; radii 52/37/22), like a gyroscope's gimbals; layout data in `MobiusGyroscopeLayout`). Both faces of each ring are
  walked: outside = "+", gravity inward; inside = "-", gravity outward. Two full-width two-sided gates per face make 12 half
  laps, joined by `Circuit` into one loop: keep walking the same way and you visit all six faces and end up where you started.
  Glass lanes in the floors (`ShootThrough`) show players on the other face. Gravity is `SpinGravity.gyro` (`GyroField`:
  square to a ring's axis near its band, straight from the centre elsewhere, blended so it never jumps; the sign only flips
  at a gate). Falls inward land on a ring further in or on the core, a solid glass ball (`CoreRadius` 8 m; keep it solid:
  gravity flips for anyone crossing the exact centre); falls outward on a ring further out or into space, which kills only
  past `VoidRadius` (200 m). There is no air drag, so players can orbit forever, which is a feature (the user's choice)
- `TurningCubeBuilder` ("The Turning Cube": a hollow 3x3x3 cube of 14 m pieces, 42 m across, walkable all over
  outside (gravity into the cube, rounded edges) and inside (Tesseract-style `RoomField`); layout data in `CubeLayout`).
  Only the six outer layers turn (never the middle slices: the centres are bolted to the core's axles and only spin,
  so the six door pairs, one per centre piece outside -> inside, and the spawns never leave their face). Turns are a
  pure function of seed + Netcode server time (`CubeSchedule`, exact integer piece matrices; seed = `LobbyState.MapSeed`
  or a fixed one), so nothing is sent; `CubeTurns` moves each piece (kinematic Rigidbody + `CubePiece`) to its
  end-of-step pose in FixedUpdate and draws it at the exact render-time pose in Update. Gravity is `SpinGravity.cube`
  (`CubeField`: a turning layer's slab uses the rest field turned with it). Riders are carried by
  `GravityPlayerController.RideCube` (tilt only, no turntable spin, by the user's choice) and `GravityBody`; the server
  checks gravity at the client's reported clock (`PlayerNetState.Clock`/`Piece`) and crushes non-riders a turning
  piece sweeps through (`PlayerCombat.ServerCaughtByCube`, the user's choice). The user is sensitive to motion
  sickness: keep view turns gentle
- `PortalTestLabBuilder` (24 test rooms; signs show expected landings computed with `GravityAfterPass`)
- `MainMenuBuilder` (menu/lobby scene, `LobbyState` prefab, session prefab list)

When adding or changing map geometry, check it before handing over: overlaps between all boxes (including the
symmetric/mirrored copies), each portal has a host collider behind it and clear space in front, drop/flight paths
are clear, landing spots aren't on another portal, and simulate every portal pass with the gravity rule. These
checks have caught real bugs (two disconnected portal rings, chain drops, clipped fall paths).

## Working in this repo

- The user keeps the Unity Editor open, so batch-mode Unity can't run. Unity compiles/rebuilds when the user clicks
  into the Editor. `Editor.log` is not reliably flushed; don't depend on it.
- **Compile-check outside Unity** with `dotnet build` on a throwaway SDK-style csproj (netstandard2.1, LangVersion 9,
  NoStdLib, DisableImplicitFrameworkReferences) that compiles `Assets/GravityPortals/**/*.cs` and references every
  `<HintPath>` from `Assembly-CSharp-Editor.csproj` (make relative HintPaths absolute) plus
  `Library/ScriptAssemblies/*.dll` (Netcode, Transport, Unity.Services.*). Put it in the scratchpad. Shaders can't be
  checked this way.
- C# 9 only (no file-scoped namespaces, no global usings). One MonoBehaviour per file, file named after the class.
- PowerShell gotchas: variable names are case-insensitive (`$p` overwrites `$P`); here-strings with double quotes
  passed to `git commit -m` get split into pathspecs, so write the message to a file and use `git commit -F`.
  Scripted multi-line string replacements have silently dropped lines before; re-read after them.
- **Commits**: leave Unity's own churn out of commits: `Assets/Settings/URP-*.asset`, `Assets/DefaultVolumeProfile.asset`,
  `Assets/UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/*BurstAot*.json`. Commit `.meta` files with
  their assets. Only commit/push when the user asks.
- **Releases**: Tools > Gravity Portals > Release bumps `PlayerSettings.bundleVersion`, builds Windows + Linux (Mono),
  pushes them to itch.io (`beardedgoblin/axisfall`, channels windows/linux) with the itch app's butler (players update
  through the itch app), and also
  zips them and copies them to `G:\My Drive\AXIS-FALL Builds` (Google Drive for desktop), which the user shares with
  a friend. Players on different versions are refused with a message.
- **Test builds** (private, not a release): Tools > Gravity Portals > Build > Test Build for Syncthing, or `Tools/build-syncthing.sh`
  from a terminal on Linux (works with the Editor open: it builds from a copy in `Builds/.syncthing-project`, including
  uncommitted changes). Both replace `Builds/syncthing-builds/{Windows,Linux}` only when both builds succeed; Syncthing sends that
  folder to the user's devices. The version becomes `<release>-dev.<yyyyMMddHHmm>`, so test builds can't join release players.
  On Linux devices start `Linux/play.sh`: it plays from a checked copy, so syncing never touches a running game. The script
  doesn't run the map builders: after bumping a builder's `Version`, rebuild that scene first (Editor, or batch mode
  `-executeMethod <Builder>.Build`).
