# AXIS-FALL: Game Design Document

| | |
|---|---|
| **Genre** | Multiplayer first-person arena shooter |
| **Hook** | Portals change which way is down, for you alone |
| **Players** | Up to 8 online, free-for-all |
| **Platforms** | Windows and Linux |
| **Input** | Keyboard and mouse; gamepad, including the Steam Controller through Steam Input |
| **Engine** | Unity 6 (URP), Netcode for GameObjects, Unity Relay |
| **Distribution** | itch.io, updated through the itch app |
| **Status** | Playable prototype, version 0.1.x |
| **Last updated** | 1 January 2027 |

This document says what the game is and why. [CLAUDE.md](CLAUDE.md) says how it is built. Numbers here were
read from the code on the date above; where the two disagree, the code is right and this document needs updating.

It is a living document, updated along with the game. Sections 1 to 11 describe the game as it is now, section 12 holds what
is planned or undecided, and section 13 keeps the history, including ideas that were cut.

**Status labels:** *Built* means it is in the project. *Untested* means it is built but has not been confirmed in play.
*Marked only* means maps are prepared for it but no rules exist. *Not started* and *Cut* mean what they say.

## Contents

1. [Vision](#1-vision)
2. [Portals and gravity](#2-portals-and-gravity)
3. [Movement](#3-movement)
4. [Combat](#4-combat)
5. [Game modes and match flow](#5-game-modes-and-match-flow)
6. [Maps](#6-maps)
7. [Comfort and orientation](#7-comfort-and-orientation)
8. [Controls](#8-controls)
9. [Interface](#9-interface)
10. [Art and audio](#10-art-and-audio)
11. [Multiplayer and distribution](#11-multiplayer-and-distribution)
12. [Status and what's next](#12-status-and-whats-next)
13. [Decision log](#13-decision-log)

---

## 1. Vision

AXIS-FALL is a fast arena shooter where every surface can become a battlefield. Each player has their own gravity.
Step through a portal and the wall you were looking at may become your floor, while the player you were fighting now
stands sideways above you.

The founding rule, from the original brief: **do not treat portals as ordinary teleportation points.** They change the
player's relationship with gravity and the space around them.

### Pillars

1. **Down is personal.** Movement, aiming, jumping and falling work the same on a floor, a wall or a ceiling.
2. **Portals are openings, not teleporters.** You see through them, keep your momentum through them and shoot through
   them. Passing through should be seamless, with no flash, snap or cut.
3. **Fight in three dimensions.** Maps offer attacks from any direction, and long views of players at other orientations.
4. **Momentum is a skill.** Bunny hops, slides, bullet jumps and the grapple chain together, and portals preserve speed.
5. **Strange, never sickening.** The space may be impossible, but the view stays readable and gentle. Ideas that fail
   this are changed or cut.

### Core loop

Spot a route or a target, use a portal or the grapple to get an angle on it, fight, then move before someone does the
same to you. Death costs three seconds, so the loop restarts quickly.

---

## 2. Portals and gravity

### The gravity rule

**The direction you are falling carries through the portal.**

- **Drop into a floor portal** and you keep falling out of the exit, away from it. You land on the surface the exit
  *looks at*, which is the one you saw through the portal, not the one the exit is mounted on.
- **Walk through a doorway** and you come out upright relative to the exit door, whatever its orientation.
- The result snaps to the nearest axis within 30 degrees, so small tilts do not leave you leaning.

The same rule applies to players, props, grenades and rockets. It took several rounds of playtesting to settle.
The original brief had gravity follow the exit portal's own surface; that version was replaced.

### Portal behaviour

| Behaviour | Design |
|---|---|
| View | A live view of the other side. The Tesseract shows portals seen through portals, up to three deep |
| Momentum | Speed carries through and turns with the portal |
| Shots | Hitscan shots, rockets and grenades pass through |
| Explosions | Blast damage reaches through a nearby opening if the line is clear |
| Grapple | Aiming at a portal doesn't hook anything: the rope cannot pass through |
| Look | A clean opening with a thin coloured edge. The glowing frame and shimmer were removed on request |
| Placement | Fixed by the map. Players do not place portals |

### Three kinds of gravity

| Kind | How it works | Maps |
|---|---|---|
| **Fixed** | Changes only through a portal | Atriums, Pavilions, Hollow Fortress, Portal Test Lab, Skybridge (except on its fold) |
| **Spin and ring** | Points out from or in toward a centre and turns as you walk round. Only a portal flips it | Möbius Spin, Möbius Gyroscope |
| **Walk anywhere** | Follows rounded edges, so you can walk from floor to wall to ceiling | The Tesseract, The Turning Cube |

---

## 3. Movement

Movement is quick and stacks: each technique feeds speed into the next.

| Move | Values | Notes |
|---|---|---|
| Run / sprint | 7 / 11 m/s | |
| Crouch | 5 m/s | Raised after it felt too slow |
| Jump | 9 m/s, about 1.8 m high | 0.12 s of grace after leaving an edge |
| Gravity / fall limit | 22 m/s² / 45 m/s | |
| Walkable slope | Up to 50 degrees | |
| Bunny hop | Builds up to 20 m/s | Hold jump to hop on landing. Faster speed from portals or the grapple is kept, not added to |
| Slide | Starts at 8 m/s, adds 3, up to 15 m/s | Speeds up downhill; ends below 4.5 m/s |
| Bullet jump | 15 m/s where you look, at least 9.5 m/s up | Jump out of a slide; 0.5 s between launches |
| Rocket jump | 17 m/s away from the blast, about 11 m high | Jump and fire at your feet; costs about 25 health |

There is no air drag. Momentum lasts until you land.

### Rocket jumping

Your own rocket pushes on your middle, not your feet, so one that lands a step away still lifts you. Straight down gives
height; firing behind you while running trades height for distance, about 30 m. Jumping just before or just after the blast works
equally well. It works off walls and ceilings and in any gravity. Blasts can't push you past 45 m/s.

### Grappling hook

Hold to hook any solid surface you can aim at, with no practical range limit. Letting go drops you with your speed intact.

- It should feel like a strong haul, not "string the player is holding on to". It yanks at 7 m/s, then pulls at
  48 m/s², more than twice gravity, up to 26 m/s.
- You can pump a swing. Top speed while hooked is 38 m/s.
- A crosshair indicator shows what can be hooked.
- On the Pavilions you can hook the repeating scenery and keep swinging, but looping downward still counts as falling.

---

## 4. Combat

### Health

- 100 health. After 5 seconds without damage it returns at 20 per second.
- Respawn takes 3 seconds, at the spawn point farthest from other players, with 1.5 seconds of protection.

### Weapons

Everyone carries all three guns and two grenades. There are no pickups or loadouts.

| | Pulse Rifle | Rocket Launcher | Rail Sniper |
|---|---|---|---|
| **Role** | All-round, tracking | Area damage, knockback, rocket jumping | Long range, precision |
| **Type** | Hitscan, automatic | Projectile, 40 m/s, flies straight | Hitscan, single shot |
| **Damage** | 14 body, 28 head | 90 at the centre, 15 at the edge | 50 body, 125 head |
| **Kills in** | 8 body or 4 head shots | 2 hits | 2 body shots or 1 headshot |
| **Magazine / reload** | 30 / 1.9 s | 4 / 2.4 s | 4 / 2.6 s |
| **Time between shots** | 0.11 s | 0.85 s | 1.1 s |
| **Aiming** | Iron sights | Iron sights | Scope; very inaccurate from the hip |
| **Other** | | 4 m blast, 15 m/s knockback, 30% self-damage | 500 m range |

**Grenades:** two per life, 2.2 s fuse, 95 damage at the centre and 12 at the edge, 5.5 m blast, 14 m/s knockback,
50% self-damage. They bounce, follow the thrower's gravity and go through portals. Hold the button to throw further,
from 9 m/s for a tap (about 5 m) to 28 m/s after 1 second (about 35 m). It leaves your hand, and the fuse
starts, when you let go. A bar under the crosshair shows the charge.

Aiming slows you to 75% of run speed. Moving or being in the air widens spread, except on the launcher.

### Ways to die

| Cause | Credit |
|---|---|
| Shot or blast | The attacker |
| Touching a force field (Skybridge) | Same as a void fall |
| Falling into the void | Whoever hit you in the last 6 seconds; otherwise it counts as a suicide |
| Falling endlessly round a Pavilion: after 3 falls in 10 s, each further one costs 5 health, grappling or not | Same as a void fall, if it takes the last of your health |
| Breaking out of a Pavilion's repeating space (should not happen) | Same as a void fall |
| Your own explosive, or the respawn key | Suicide |
| Crushed by a turning layer (The Turning Cube) | No points lost |

---

## 5. Game modes and match flow

### Modes

- **Free play** *(built)*: no score to reach and no end.
- **Deathmatch** *(built)*: everyone for themselves. A kill scores 1 and a suicide costs 1. The first to the kill limit
  wins, or the leader when time runs out. A tie for first goes to sudden death: the next sole leader wins.
  - Kill limit: 10 to 50 or off; default 25.
  - Time limit: 5 to 30 minutes or off; default 10.
- **King of the hill** *(marked only)*: The Tesseract's Core room is its hill.
- **Teams** *(marked only)*: The Tesseract's Shell spawns are tagged for two teams. Nothing uses the tags yet.
- **Capture the flag and racing** *(not started)*: came up as uses for the Corkscrew map, which was cut.

### Match flow

```
Main menu -> Lobby -> Mode vote -> Stage vote -> 3 s countdown -> Match -> Results (12 s) -> Lobby
                      15 s         20 s
```

1. A host creates a lobby and shares its join code.
2. When everyone is in, the host presses Next.
3. Everyone votes on the mode. The host sets the deathmatch limits here.
4. Everyone votes on the stage, shown as pictures with names in rows of five.
5. The stage loads. Players can look round but not move, shoot or be hurt until the countdown ends.
6. After a deathmatch, everyone sees the results and returns to the lobby.

A vote ends 3 seconds after everyone has voted. Ties, and votes nobody took part in, are settled at random. The host can end a vote early.

---

## 6. Maps

Each map is built round one spatial idea. A good map should make that idea clear within a minute of play.

| Map | The idea | Gravity | Falling off | Status |
|---|---|---|---|---|
| Tri-Gravity Atrium | Three gravities share one hall | Fixed | No void | Built |
| Tri-Gravity Atrium Large | Six gravities, one per face | Fixed | No void | Built |
| Endless Pavilion | A space that repeats forever | Fixed | Endless fall, small damage | Built |
| Shifting Pavilion | The same, rebuilt every match | Fixed | Endless fall, small damage | Built |
| Hollow Fortress | Six full arenas facing inward | Fixed | No void | Built |
| Skybridge | A folded station and sideways bridges | Fixed; follows the fold | Visible force fields | Built |
| Möbius Spin | Two rings with opposite gravity | Spin | Space, but only far out | Built |
| Möbius Gyroscope | Three rings, both faces, one circuit | Ring | Space, but only 200 m out | Built, untested |
| The Tesseract | Rooms joined like a 4D cube | Walk anywhere | No void | Built |
| The Turning Cube | A puzzle cube that turns under you | Walk anywhere | Only if flung far away | Built |
| Portal Test Lab | 24 rooms, one per portal case | Fixed | | Built, for testing |

### Tri-Gravity Atrium and Large

Inspired by the idea behind M. C. Escher's *Relativity*. A stone hall with staircases that are floors to one player and
walls to another. The original is 32 m across with three gravity directions. The large version is 44 m, puts the
central cube in the exact middle and gives all six faces their own stairs and platforms.

### Endless Pavilion and Shifting Pavilion

Inspired by the Infinity Castle from *Demon Slayer*. Wooden rooms facing every direction, linked by bridges and beams, in
a 64 m space whose edges wrap round so it goes on forever. The Endless Pavilion is the same every match so it can be learned; the
Shifting Pavilion gets a new layout each match.

### Hollow Fortress

A 72 m hollow cube of Japanese timber architecture round an open void. All six inner faces are complete arenas, each with
a central shrine, corner towers, upper walkways and shoji screens that break and grow back after 30 seconds. Each face has
its own colour: warm orange floor, deep red ceiling and four moonlit blues for the walls.

### Skybridge

A space station whose deck folded back over itself, leaving floor and ceiling 40 m apart. About ten scaffolding bridges
join them. On a bridge, down is sideways into its deck, and airlock doors at both ends get you on and off. The floor
and ceiling are laid out differently on purpose.

The fold is a way across on foot: walk onto it from the floor and it carries you round to the ceiling, or back, with your
gravity turning as you go. It is a floor only to players whose gravity already pulls them into it, including anyone who falls
onto it from a bridge. Grapple away from its middle half and it stays your floor, so
you fall back onto it. To everyone else, such as players whose gravity points out to space, it is just a roof or a wall. The
three open sides are capped with glowing red force fields that kill on touch. There is no other death zone you can reach.

### Möbius Spin

Two concentric rings. Gravity points outward on the outer one and inward on the inner one, so each side sees the other
upside down. A full-width gate joins them and can be entered from either direction. Four round tubes lead from the inner
ring to a glass hub, whose long sightlines make it the natural sniper's nest.

The outside of the station is part of the map: you can grapple between the rings, under them and round the hub. Space only kills
you 200 m from the axis, or 100 m along it. A solid steel spindle runs out of both ends of the hub and can be hooked.

### Möbius Gyroscope

Three rings on perpendicular axes, nested like a gyroscope's gimbals. Both faces of every ring are walkable. Twelve
gates join them into one loop: keep walking the same way and you visit all six faces and return to where you
started, about 1,390 m in all. Glass lanes in the floors show players on the other side beneath your feet. The rings do not move.

The space round the rings is part of the map. There is no air drag, so a fast jump or a grapple can put you in orbit for as long
as you like, and space only kills you 200 m from the centre. The glowing core is sealed in a solid glass ball: you hit it and can
hook it, and hitscan shots pass through as they do through the floor glass.

### The Tesseract

Eight 26 m cube rooms joined the way the cells of a 4D hypercube are: Core, Shell, North, South, East, West, Above and
Below. Every room has six doors, one to every room except its opposite. Each room has a colour, and each door is trimmed
in the colour of the room behind it. Sound carries through the doors.

### The Turning Cube

A hollow cube 42 m across, made of 26 pieces round a fixed core, fought over outside and in. Every 20 seconds a random outer layer makes
a quarter turn over 4 seconds, after a 3 second warning. Players on the layer are carried round, with gravity holding them
to it; players caught in its path are crushed. Doorways link the outside and inside of each face, and the machinery that
drives the turns is visible in the middle.

### Map design rules

- Give people something to see: open views of other players at other orientations.
- Colour tells you where you are and where a portal leads.
- Never land someone on another portal, and never chain drops by accident.
- Doorways leave you upright.
- Portals should have a tactical purpose. A map built purely as an illusion was cut because it did not suit a shooter.

---

## 7. Comfort and orientation

Comfort is a requirement, not a setting. It has already decided which maps exist and how the camera moves.

- **Portal passes are seamless.** Any flash, blip or snap is treated as a bug.
- **Gravity changes are eased.** Where you are looking stays steady while the horizon rolls round it.
- **Curves turn the view with the floor.** On rings and in tubes you keep looking ahead without correcting by hand.
- **No turntable spin.** A turning cube layer tilts you but does not spin your view.
- **You are warned.** An arrow and an edge glow show the new "down" before a portal changes your gravity. Maps where doors always
  leave you upright switch this off.
- **Colour is a compass.** Faces, rooms and rings have their own colours.

A new map or mechanic that causes discomfort is changed or cut, however good the idea.

---

## 8. Controls

These are the defaults. Players can change them under Settings > Controls: each action has two keys or
mouse buttons and two controller buttons, saved on that computer. A key only ever does one thing, so giving it to another
action swaps the two. They can be changed mid-match from the pause menu. Looking, moving with the left stick, and Esc or Menu to pause are fixed.

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move / look | WASD or arrow keys / mouse | Left stick / right stick, trackpad or gyro |
| Sprint | Shift | Click left stick |
| Jump, hold to bunny hop | Space | A |
| Crouch, slide | Ctrl or C | B |
| Fire / aim | Left / right mouse | RT / LT |
| Reload | R | X |
| Switch weapon | 1, 2, 3 or wheel | Y, D-pad left and right |
| Grenade, hold to throw further | G | RB |
| Grapple (hold) | F | LB |
| Scores (hold) | Tab | View |
| Respawn, costs a point | K | Hold D-pad down |
| Release mouse / pause | Esc | Menu |
| FPS counter | F3 | In Settings |
| Back to start, test maps only | H | D-pad up |

Gamepad support is *built, untested* on real hardware. A Steam Controller needs the game to be started through Steam.

---

## 9. Interface

- **In play:** crosshair that widens with spread, health, ammo and grenades, grapple indicator, hit markers (white for a hit, gold for a headshot,
  red for a kill), an arrow toward whoever hit you, and a kill feed.
- **Gravity:** the warning described above, plus a text readout of gravity and speed.
- **Menus:** main menu, settings, lobby, both votes and results. All can be used with a controller, and text fields
  open an on-screen keyboard.
- **Settings:** mouse sensitivity, volume, fullscreen, FPS counter, key and button bindings, and for the controller look
  speed, deadzone, invert and on/off. Open from the main menu, the lobby and the pause menu. The match
  keeps going while they're open: you stand still and can be hit. On-screen prompts show the player's own bindings.

The interface is functional rather than designed. It has had no visual design pass.

---

## 10. Art and audio

**Direction:** clean, readable shapes with strong colour and light. The brief asked for futuristic sci-fi, and the
stations, the Tesseract and the weapons follow it. The Atriums and the Japanese-inspired maps take their own themes.

- Geometry, weapons and players are built from simple shapes. There are no imported models or animations.
- Glowing trim, lanterns and lit edges carry most of the mood and the wayfinding.
- Each weapon has an accent colour: cyan rifle, orange launcher, violet sniper, green grenade.
- All sound is generated in code: weapons, portal hum and whoosh, gravity shift, footsteps, hits, and the cube's klaxon and grinding.
- There is no music.

---

## 11. Multiplayer and distribution

**Fairness**

- Your own movement runs on your machine, so it responds at once. The host checks speed, gravity changes and portal passes.
- The host decides hits, rewinding up to 0.35 seconds so you hit what you aimed at.
- One player hosts. There are no dedicated servers, matchmaking or public lobby list.

**Joining:** a lobby code, over Unity Relay, with no port forwarding. Players on different versions cannot join each other and
are told why. Names can be up to 16 characters.

**Releases:** one tool builds Windows and Linux and uploads both to itch.io, where the itch app updates players automatically.
It also copies zips to Google Drive.

---

## 12. Status and what's next

### Needs playtesting

- Möbius Gyroscope: gate feel, comfort on the tight inner ring, and frame rate with 24 portal surfaces.
- Rocket jumping as a player who joined (not the host), and whether it makes any map too easy to cross.
- Gamepad support on a real controller, including rebinding its buttons, on Windows and especially Linux.

### Prepared but not built

- King of the hill, starting with The Tesseract's Core.
- Teams: scoring, friendly fire, team colours and spawns.

### Open questions

These are not decided. They are listed so they get decided on purpose.

1. **Which comes next:** teams, king of the hill, or polish on what exists?
2. **How many maps?** Eleven is a lot to vote on. Should the Portal Test Lab stay in the public stage vote?
3. **Balance:** should everyone keep all three guns, or should maps have pickups?
4. **Turning Cube middle layers:** left out for now, with the option to return to it.
5. **Music, player models and an interface pass:** in scope, or is the plain look the style?
6. **Release goal:** is this a game for friends, a free itch release, or something larger such as Steam?

---

## 13. Decision log

| Date | Decision | Why |
|---|---|---|
| 8 Nov 2026 | Fall direction carries through portals | Landing on the surface you saw through the portal made sense; other rules were disorienting |
| 8 Nov 2026 | Portals became clean openings | Glow and shimmer got in the way of a seamless pass |
| 8 Nov 2026 | Added a warning before gravity changes | Requested, so a change of gravity is not a surprise |
| 10 Nov 2026 | Cut the Impossible Gallery | An illusion that did not fit a shooter |
| 10 Nov 2026 | Cut the original Gravity Arena | Removed on request |
| 10 Nov 2026 | Two Pavilions, fixed and shifting | One to learn, one to be surprised by |
| 10 Nov 2026 | Releases moved to itch.io | Players get updates without downloading again |
| 11 Nov 2026 | Grapple moved to F, right mouse aims | Every gun can aim down its sights |
| 11 Nov 2026 | Sniper kills with one headshot or two body shots | Requested; the scope makes it pay off at range |
| 11 Nov 2026 | Every visible portal shows its view | A limit of eight was tried for speed and rejected |
| 12 Nov 2026 | Cut the Chasm map | Built to compare with the Hollow Fortress; not quite what was wanted |
| 15 Nov 2026 | Möbius Spin replaced the first Möbius Station | Then enlarged, with smoother tubes and a gentler camera |
| 17 Nov 2026 | Cut the Corkscrew | Risk of motion sickness |
| 21 Nov 2026 | Only the Turning Cube's outer layers turn | Doors and spawns stay on their faces |
| 21 Nov 2026 | Turning layers crush, at no cost in points | A hazard, but not the player's own mistake |
| 24 Nov 2026 | Mode and stage are voted on, with timers | The group chooses and nobody holds up the match |
| 31 Dec 2026 | The Möbius Gyroscope's rings stay still | Comfort |
| 31 Dec 2026 | Controls can be changed in Settings | Requested |
| 31 Dec 2026 | Settings can be opened during a match | Requested |
| 31 Dec 2026 | The Rocket Launcher replaced the Plasma Launcher, with rocket jumping | Requested |
| 31 Dec 2026 | Holding the grenade button throws further | Requested |
| 31 Dec 2026 | Endless falls on the Pavilions no longer kill outright; long ones cost 2 health a loop | Instant death was too restrictive with the grapple, and fall speed is capped so you can always break out. The damage stops players falling forever to avoid being shot |
| 31 Dec 2026 | Orbiting the Möbius Gyroscope is allowed forever | It becomes a feature instead of a death |
| 31 Dec 2026 | The Gyroscope's deadly space starts at 200 m, not 80 m | Room to grapple further out without worrying about dying |
| 31 Dec 2026 | The Gyroscope's core is solid instead of deadly | Requested |
| 31 Dec 2026 | Pavilion fall damage raised from 2 to 5 a loop, and the grapple no longer resets the count | At 2 you died far too slowly, and a quick hook could reset it over and over |
| 31 Dec 2026 | Möbius Spin: no death zone inside the inner ring, and deadly space pushed far out | Death zones felt too restrictive with the grapple |
| 1 Jan 2027 | Skybridge's fold can be walked to change sides; to players whose gravity doesn't pull them into it, it stays a roof | Requested |
| 1 Jan 2027 | Skybridge's invisible death zones replaced, for now, by visible force fields on the open sides | Requested, as part of loosening the death zones |
| 1 Jan 2027 | Grappling off the middle of Skybridge's fold keeps the fold as your floor | Snapping to the floor or ceiling there felt wrong; halfway between the two is nicer |
