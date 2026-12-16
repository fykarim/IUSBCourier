# IUSB Courier

IUSB Courier is a 3D delivery game I made in Unity 6000.5.10f1 for the 3D Games Programming course (30428, Fall 2026).

You drive a small delivery robot around the IUSB campus. You pick up packages, deliver them to the right buildings, and try to finish each shift before the timer runs out.

## Story

It is finals week and the IUSB campus mail system is down. You are Titan, the last working delivery robot. Get exam papers, lab samples and coffee to the right buildings before each shift ends.

## How to play

The main menu shows the story, how to play, the controls and your best score. Click PLAY or press Enter. The campus loads and a 3, 2, 1, GO! countdown starts, and the robot can move after "GO!".

The game has three shifts: Morning, Afternoon and Evening. To finish a shift, you have to deliver a set number of packages before the timer reaches 0:00.

- You get one job at a time. Each job has a yellow pickup pad and a green drop-off pad.
- Drive onto the yellow pad to pick up the package, then drive onto the green pad to deliver it. The next job shows up about one second later.
- The first job of every shift starts at the Mailroom. After that, the pads are picked at random from the 7 buildings: Mailroom, Library, Gym, Northside Hall, Dorm, Cafe and Admin Office. The pickup and the drop-off are always at least 20 m apart.
- An arrow above the robot points to where you need to go. It is yellow on the way to a pickup and green on the way to a drop-off. The active pad also glows and has a light beam in the same color.
- The job text at the bottom of the screen shows the package, the pickup and drop-off buildings, and the distance. While you carry a package, it also shows the speed bonus you would get right now.
- The top of the screen shows the shift, the deliveries, the timer and the score. In the last 10 seconds the timer turns red and ticks.

The campus has a central plaza, a ring road, paths to each building, and grass lawns. You can drive anywhere on the campus. Paths, the ring road and the plaza are full speed. Grass is slower (75% speed), so cutting across a lawn is shorter but slower. The robot counts as being on a path if any part of it touches the path. A low wall of bushes goes around the campus, so you can't leave the map. Buildings, trees, benches, lamp posts and the bushes are solid, and driving into them slows the robot down.

### Hazards

- Maintenance carts drive on the ring road and the paths. If a cart hits you, you lose 5 seconds and the robot gets knocked back. After that, the robot blinks for 1.5 seconds and can't be hit again during that time.
- Fragile packages (red tape) are worth more points, but they break if a cart hits you while you carry one. A broken package gives no points, and a new job starts.
- Lawn sprinklers turn on for 3 seconds and off for 3 seconds. While a sprinkler is on, its water slows you to 50% speed. Grass and water don't add up, so in the water you always drive at half speed.

### Power-ups

- Coffee cup: 1.5x speed for 5 seconds. It works on top of the grass and water speeds (for example, 1.5 x 75% = 112.5% on grass).
- Clock: +10 seconds on the timer.

There are 3 coffee cups and 3 clocks on the campus. Each one comes back 15 seconds after you take it.

### Shifts

| Shift | Deliveries | Time | Carts (speed) | Sprinklers | Fragile chance |
|---|---|---|---|---|---|
| Morning | 4 | 2:00 | 2 (3.5 m/s) | 2 | 15% |
| Afternoon | 6 | 2:30 | 4 (4.5 m/s) | 3 | 30% |
| Evening | 8 | 3:00 | 6 (5.5 m/s) | 4 | 40% |

The lighting changes with each shift. In the Evening shift the sun is low and orange, and the 8 lamp posts are on.

### Scoring

- Standard package: 10 points
- Fragile package: 25 points
- Speed bonus: 20 minus the seconds between pickup and delivery, so it goes down to 0 after 20 seconds
- Time bonus: 2 points for each second left on the timer when you finish a shift

The score carries over between shifts. The best score is saved when a game ends (time's up or all shifts done) and is shown in the main menu. If you beat it, the end panel says "New best score!".

### Winning and losing

- Shift complete: you delivered all the packages in time. The panel shows your time bonus and score. Click Next Shift or press Enter.
- Win: you finished the Evening shift. The panel shows your final score, and Play Again starts a new game from the Morning shift with 0 points.
- Lose: the timer reached 0:00. Cart crashes take time off, so they can also make you run out of time. The Time's Up panel shows how many packages you delivered. Retry Shift (or Enter) restarts the same shift with the score you had when it started. Main Menu goes back to the menu.

### Sounds and feedback

There are sound effects for the countdown, a new job, pickup, delivery, power-ups, crashes, bumping into things, a package breaking, the timer ticking, shift complete, time's up, winning, and resuming from pause. Short messages in the middle of the screen tell you what happened, like "Delivered! +28 (speed bonus +18)" or "Crash! -5 s". A status line at the bottom shows "Coffee boost" with the seconds left, and "Wet! Slowed down" when you are in sprinkler water.

The package rides on top of the robot while you carry it. After a delivery, the robot does a small hop and spin and there is a burst of particles on the pad. The robot's wheels turn and its body bobs while it drives. Packages and power-ups float and spin, carts have blinking lights, and sprinklers spray water while they are on.

## Controls

You can use the keyboard, the mouse or a touchpad, and you can mix them.

| Input | Action |
|---|---|
| W / Up arrow | Drive forward |
| S / Down arrow | Reverse |
| A / D or Left / Right arrow | Turn left / right |
| Hold left mouse button (touchpad: press and hold) | Drive toward the pointer |
| C | Switch between the chase camera and the overview camera |
| Z / X | Zoom in / out |
| Mouse wheel or two-finger scroll | Zoom in / out |
| P or Esc | Pause / resume (also works during the countdown) |
| R | Restart the current shift with the score you had when it started (during the countdown, while playing, when paused, or on the Time's Up panel) |
| Enter | Press the main button on the menu and panels (Play, Resume, Next Shift, Retry Shift, Play Again) |

The top speed on a path is 7 m/s, and reverse is half of that. The camera follows behind the robot and moves closer when a building or tree is in the way. You can't switch the camera while the game is paused.

Mouse driving: hold the button and point at a spot on the ground. The robot turns toward it and drives there, and stops when it gets close. If the spot is behind the robot, it turns on the spot first. The mouse can't reverse, so use S or the Down arrow for that. If you press a driving key while holding the button, the key wins.

The pause panel has Resume and Main Menu buttons. The menu and panel buttons can also be clicked with the mouse or touchpad.

Tip: press C for the overview camera to see more of the campus and where the carts are.

## Opening the project in Unity

Requirements:

- Unity 6000.5.10f1 (installed with Unity Hub)
- The packages in `Packages/manifest.json`. Unity downloads them the first time the project opens, so you need internet the first time:
  - Universal Render Pipeline (URP) 17.5.0
  - Input System 1.20.1
  - Unity UI (uGUI) 2.0.0
  - Visual Studio Editor 2.0.26 (only for editing scripts in Visual Studio)
  - Unity's built-in modules for animation, audio, physics, particle systems and UI
- Windows Build Support (Mono), only if you want to make a Windows build

No Asset Store packages or other plugins are used.

Steps:

1. Clone this repository, or use Code > Download ZIP and unzip it.
2. In Unity Hub, click Add > Add project from disk and select the folder that has `Assets`, `Packages` and `ProjectSettings` in it. Open it with Unity 6000.5.10f1.
3. Wait for the first import. It can take a few minutes. The scenes, prefabs, materials and animations are not saved in this repository, so the editor script `Assets/Editor/IUSBCourierSetup.cs` builds them the first time the project is opened. When it is done, the Console shows `[IUSB Courier] Setup finished. Open the MainMenu scene and press Play.`
4. Open `Assets/Scenes/MainMenu.unity` and press Play.
5. The game looks best with the Game view set to 16:9 (for example 1920x1080).

The setup can be run again from the menu IUSB Courier > Rebuild Scenes and Prefabs, but this replaces any changes made to the scenes by hand.

## Windows build

The Windows build is not in this repository (build folders are ignored by git).

To make one:

1. If it is missing, add the Windows Build Support (Mono) module to Unity 6000.5.10f1 in Unity Hub (Installs, gear icon, Add modules).
2. In Unity, open File > Build Profiles and select Windows. Click Switch Platform if Windows is not active.
3. Check that the scene list has `Scenes/MainMenu` first and `Scenes/Campus` second.
4. Click Build and pick an empty folder, for example a new `Build` folder inside the project. Unity makes `IUSB Courier.exe` and its data files there.

The product name and window size (1280x720, windowed) are already set in the project.

To run the build, you need a 64-bit Windows PC and a keyboard. A mouse or touchpad is optional for driving, but you need it to click the Main Menu and QUIT buttons.

1. Open the build folder and double-click `IUSB Courier.exe`. Keep the other files and folders (like `IUSB Courier_Data` and `UnityPlayer.dll`) next to the .exe.
2. If Windows shows "Windows protected your PC", click More info and then Run anyway.
3. The game opens in a 1280x720 window that you can resize.

To quit, go back to the main menu and click QUIT, or close the window.

## Project structure

```
Assets/
  Scripts/        game scripts
  Editor/         IUSBCourierSetup.cs, builds the scenes and prefabs on first open
  Audio/          sound effects and their license
  Fonts/          fonts and their licenses
  CourierInputs.inputactions   input actions for keyboard and mouse
  Scenes/, Prefabs/, Materials/, Animations/, Settings/   created on first open
Packages/
ProjectSettings/
```

Scripts in `Assets/Scripts`:

- `GameManager.cs`: shift settings, countdown, timer, score, pause, end panels, scene changes and best score
- `RobotController.cs`: driving with keyboard and mouse, grass speed, coffee boost, water slow-down, cart knockback and robot animation
- `CameraFollow.cs`: chase and overview camera, zoom, and keeping the camera in front of walls
- `DeliveryManager.cs`: creates jobs and handles pickup, delivery, fragile packages and the job text
- `DeliveryPad.cs`: pad highlight (color, light beam, pulse) and robot detection
- `Package.cs`: package animation, riding on the robot, and breaking into pieces
- `TargetArrow.cs`: the arrow above the robot
- `PatrolCart.cs`: cart movement along its route and hitting the robot
- `Sprinkler.cs`: sprinkler on/off cycle, water effect and slowing the robot
- `RoadSurface.cs`: invisible trigger over a path or the plaza that tells the robot it is not on grass
- `PowerUp.cs`: coffee and clock pickups and their respawn
- `HUDController.cs`: on-screen text, messages, countdown and panels
- `MainMenu.cs`: main menu buttons, best score and the turning robot
- `CourierInputs.cs`: generated by Unity from `CourierInputs.inputactions`

## Credits

Sound effects: "Interface Sounds" by Kenney (www.kenney.nl), CC0 1.0 (public domain).

- Original pack: https://kenney.nl/assets/interface-sounds
- I downloaded the files from a public copy of the pack on GitHub, https://github.com/Calinou/kenney-interface-sounds, and only renamed them.
- The license is in `Assets/Audio/Kenney_InterfaceSounds_License.txt`.

| File in the game | Original file |
|---|---|
| pickup.wav | select_004 |
| deliver.wav | confirmation_002 |
| crash.wav | drop_004 |
| bump.wav | drop_002 |
| package_break.wav | glass_004 |
| powerup.wav | maximize_004 |
| timer_tick.wav | tick_002 |
| countdown.wav | bong_001 |
| go.wav | confirmation_001 |
| level_complete.wav | confirmation_004 |
| game_over.wav | error_006 |
| win.wav | select_006 |
| click.wav | click_001 |
| new_job.wav | question_002 |

Fonts (SIL Open Font License 1.1, license files in `Assets/Fonts/`):

- Titan One by Rodrigo Fuenzalida: https://fonts.google.com/specimen/Titan+One
- Fredoka (SemiBold) by The Fredoka Project Authors: https://fonts.google.com/specimen/Fredoka

3D models and animations: I did not use any external models, textures or animations. Everything (robot, buildings, carts, packages, trees and so on) is made from Unity's basic shapes with simple color materials. The robot animations were made in Unity. The particle effects use the default particle material from URP.

## Tutorial

I did not use a tutorial for this project.
