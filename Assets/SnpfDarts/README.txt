SNPF DARTS - multiplayer darts prefab for VRChat worlds
=======================================================

PREFABS (Assets/SnpfDarts/Prefabs)
  SnpfDarts_1v1            2 player cap (solo practice works too)
  SnpfDarts_4P             4 player cap
  SnpfDarts_8P             8 player cap
  SnpfDarts_SpectatorBoard stats board for spectators (see SPECTATOR BOARD), copy it as often as you like
Drag ONE of the game prefabs (1v1 / 4P / 8P) into your scene. Rotate/move the root freely, but do not scale it (real metres/millimetres).

REQUIREMENTS
  VRChat Worlds SDK 3.8.1+ (tested layout: 3.10.7), UdonSharp (bundled with the SDK), TextMesh Pro Essentials
  (Window > TextMeshPro > Import TMP Essential Resources). Persistence code is active when the SDK defines
  VRC_ENABLE_PLAYER_PERSISTENCE (automatic in current SDKs).
  After importing the package let UdonSharp recompile (VRChat SDK > Udon Sharp > Refresh All Program Assets if prompted).

LAYOUT (prefab space: origin on the floor under the bullseye, +Z = throwing direction, board face normal = -Z)
  Board         bullseye 1.73 m high (WDF). Move/rotate the whole prefab to place it on a wall.
  OcheLine      foul line, 2.37 m in front of the board. Move it freely (gizmo shows the real distance).
  Pedestal      the three darts the current thrower picks up. Move it freely (its darts respawn where you put it).
  ControlPanel  menu at the foul line. Move/rotate it freely (it is a normal VRChat UI Shape canvas).
  Scoreboard    world-space score display. Move/resize freely.
  PowerMeter    desktop timing bar (moves with the local player's head at runtime).
  Logic / Game  scripts. Leave them where they are.

SPECTATOR BOARD (SnpfDarts_SpectatorBoard)
  A broadcast style stats board: turn number, game mode, the active player's name, their score (or target in Around
  the World, BUST in red, WIN in gold), the darts thrown this turn (D10, T20, 25, BULL, MISS) and who is up next.
  Before a game starts it shows the lobby (seats filled, host); after a win it shows the winner.
  It is separate from the game prefab and has no sync of its own, so you can drop in as many copies as you want
  (duplicate it, move it, scale it, rotate it). Each copy follows ONE game:
    - Boards whose "Game" field is empty are linked to the nearest darts game in the scene automatically when you
      press Play or build the world, so duplicated boards just work.
    - "Snpf Darts > Link Spectator Boards" does the same linking right now and saves it into the scene.
    - With two or more games in a scene, or to override the choice, drag the game ("Game" child of the prefab root,
      component SnpfDartsGame) onto the board's "Game" field. A board with a game assigned is never changed.
    - Selecting a linked board draws a blue line to the board it follows in the Scene view.
  A board showing NOT LINKED has no game in its scene.

HOW TO PLAY
  PLAY tab: pick 301 / 501 / Around the World, press JOIN (first player to join is host), host presses START.
  301/501: 3 darts per turn, double-out by default (host can toggle double-in / double-out in OPTIONS).
  Around the World: 1 to 20, then Bull; any ring of the target advances you by one.
  On your turn pick up a dart from the pedestal:
    VR      point the dart at the board, a rectangular strip shows where it can land. Pull the TRIGGER to lock
            the strip (again to remove it). Swing and let go of the GRIP to throw. Sideways aim error moves the
            landing left/right inside the strip, throw speed moves it up/down (slow = low). Without a lock the
            dart flies on real physics and may miss.
    Desktop look at the board, click to lock the strip, a timing bar appears: use the Drop action when the marker
            is in the middle (too slow = low, too fast = high).
  Stand behind the foul line (toggle in OPTIONS) or the dart is returned.
  Scores, the darts list and the turn status change when a dart lands on the board, not when it is thrown.

MY DARTS tab (saved per world, visible to other players)
  Colour (cosmetic, 32 swatches), barrel material (weight + thickness), flight shape and flight material
  (stability, drag, scatter, strip size). The tab shows the resulting weight / speed / stability / grouping and the
  strip size. Heavier or more stable setups give a smaller strip, big or floppy flights give a bigger strip and
  more scatter. VRChat cannot share saved data between worlds, so use the DART CODE: copy "Code: XXX-XXXX" and type
  it into MY DARTS in any other world with this prefab, then APPLY.

TUNING (inspector, prefab root > Logic)
  SnpfDartBallistics  strip base size, drag exaggeration, ideal throw speed/tolerance, lateral tolerance, scatter.
  SnpfDartLoadout     catalog (weights, drag, stability numbers) and the weight/drag model.
  SnpfDartsPanel      "Show Debug" reveals a DEBUG tab with the last throw's numbers.
  SnpfDartPickup      "Vr Hold To Throw" (default on): VR users hold the grip and release to throw. The prefab's
                      pickups are authored with Auto Hold ON (needed for desktop and ClientSim), the script switches
                      Auto Hold off for VR users at runtime. Turn the option off to keep Auto Hold in VR (tap grip
                      to throw). "Vr Aim From Head": aim along the line head -> dart instead of along the dart.

QUEST / ANDROID
  Materials use VRChat/Mobile/Standard Lite, one 2048 px board texture, ~25k triangles, no realtime lights. UI images
  use VRChat's super-sampled UI material (the one the SDK's "Auto Fix" assigns), text uses the TextMesh Pro Mobile
  Distance Field shader (all baked into the prefabs, no scene overrides needed).

FONTS
  All boards (control panel, scoreboard, spectator board, dartboard numerals) use the Eurostar family:
  Regular and Black plus their Extended variants, generated as static TextMesh Pro SDF assets
  (Assets/SnpfDarts/Fonts/Snpf*_SDF.asset, ASCII 32-126). "Snpf Darts > 2. Generate Art Assets" creates them from the
  TTFs in that folder; delete a Snpf*_SDF.asset and run step 2 again to regenerate it. Characters outside ASCII
  (accents, other scripts in player names) fall back to the TextMesh Pro default font, so names still display.
  Player names are never cut off: a long name is squeezed horizontally first, then shrunk, to fit its box.
  The exported .unitypackage contains the SDF assets only, not the TTF files (check the font licence before sharing
  the TTFs themselves).

KNOWN LIMITS
  No teams, no other game modes, no wire bounce-outs, no announcer audio. The strip is only shown to the thrower.
  The thrower's client decides where a dart lands (the usual trade-off for a casual world).

TROUBLESHOOTING
  Text missing / pink text      import TextMesh Pro Essentials, then rebuild.
  Pink meshes                   run "Snpf Darts > 2. Generate Art Assets" again, then rebuild the prefabs.
  Unassigned references         "Snpf Darts > Validate Prefabs" lists every empty field in the generated prefabs.
  Rebuilding                    "Snpf Darts > 3. Build Prefabs" regenerates the four prefabs (your edits to the
                                generated prefabs are overwritten; make your own prefab variants instead).
  Scene tweaks and the package  Changes made to a prefab instance in a scene (overrides, SDK Auto Fix results) live in
                                that scene only. They are not in the prefab assets and not in the exported package.
                                Fixes that should travel belong in SnpfPrefabBuilder (then rebuild and re-export).
  "4. Create Test Scene"        creates a NEW test scene from scratch, overwriting Assets/SnpfDarts/Scenes/
                                SnpfDartsTest.unity (including build settings you added there). After changing the
                                prefabs, open your existing scene instead: prefab instances pick up the rebuilt prefabs.
  Wrong or missing font         delete Assets/SnpfDarts/Fonts/Snpf*_SDF.asset and run step 2 and step 3 again.
