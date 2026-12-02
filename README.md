# Stardust (Unity VR)

A VR experience with two Virtual Subjectivenesses (VS) in one Virtual Environment (VE). The Destroyer breaks dead asteroids to free rock, ice and crystal. The Builder uses them to bring floating islands to life.

Unity 6.6(6000.6.4f1), URP, Meta XR SDK, Meta Quest 3 with controllers.

## The two VSs

|      | VS1: Destroyer                                                    | VS2: Builder                                                                         |
| ---- | ----------------------------------------------------------------- | ------------------------------------------------------------------------------------ |
| Who  | A giant (x20). The game starts here.                              | Human size, standing among the islands.                                              |
| Sees | Asteroids within reach, the islands far below like a small model. | The islands up close (grass, lake, creatures), the asteroids high in the sky.        |
| Does | Punches asteroids open with blue hands to free the materials.     | Pulls, grabs and places the materials with gold hands, pours water, plants crystals. |
| Feel | Power, low and dark ambience.                                     | Care and detail, warmer ambience.                                                    |

Both VSs are in the same VE, just at a different size: the giant looks down at the islands, the Builder looks up at the asteroids they broke. You switch once, instantly: you are human size among the islands and continue as the Builder.

## Flow

1. Destroyer: punch each of the 3 asteroids 3 times (rock, then ice, then crystal). That gives 9 pieces, exactly enough for the 3 islands. Then press A / B / X / Y or grab the gold cube to become the Builder. There is no way back.
2. Builder: the 3 islands are around you (left, front, right), each with its rock, ice and crystal floating above it. Put the rock in the gold ring, pour the ice into the blue ring, hold the crystal still in the violet ring.
3. Reveal: starts by itself when all 3 islands are alive. Threads of light connect each island to its asteroid, and the closing line appears: "Destroying leaves a mark. So does creating. What will yours be?"

What grows:

- Rock: soil, grass, small flowers
- Ice: lake, reeds, bushes, mushrooms, butterflies, then a stream and waterfall, then fish and dragonflies
- Crystal: lotus, lily pads, trees, fireflies
- All 3 islands alive: a deer of light that jumps between the islands

## Usability and interfaces

Controls: trigger = pull / punch, grip = grab, A / B / X / Y or grab the gold cube (grip) = switch to VS2 (once), hold MENU for 2 s = restart.

How the interface helps each role:

- The hands show who you are: big blue hands for the Destroyer, gold hands for the Builder.
- Destroyer: each hit changes the asteroid's look (rock, ice, crystal, broken) and gives a short vibration. Pressing the trigger near an asteroid also counts as a punch, for players who can't swing hard.
- Builder: everything is within reach without walking or a joystick. The islands are around you and each island's materials float right above it. The rings use the same colours as the materials (gold rock, blue ice, violet crystal), and the crystal ring only appears once the lake is there, so the order is shown, not explained.
- Hints stay in the top-left of the view and look the same in every step: role and step, goal, how, progress dots, buttons. When step 1 is done a gold "NEXT" line tells you how to switch. In step 2 each island shows three dots in the material colours.
- The title on the hint panel ("VS1 DESTROYER" / "VS2 BUILDER") and the colour of the hands tell you which VS you are in.
- Hard to get stuck: the switch only works once step 1 is done, so pressing A / B / X / Y by mistake does nothing. Lost materials come back by themselves, there are always enough to finish, and holding MENU restarts.

## Global experience

- Two moods in one story. As the Destroyer you are huge and powerful, with low, dark sound. As the Builder you are small and careful, with warmer sound and small details up close.
- What you destroy becomes what you build: every piece you punch out of an asteroid ends up as part of an island.
- Each material makes something grow right away (grass, a lake with fish, a lotus and a tree), and when all three islands are alive a deer of light appears and jumps between them.
- The same world seen at two sizes: the islands are a small model at the giant's feet, and later the asteroids hang huge above the Builder.
- The ending ties it together: threads of light link each island to the asteroid it came from, and the closing line reads "Destroying leaves a mark. So does creating. What will yours be?"
- Look and sound: nebula sky with twinkling stars and shooting stars. Each role has its own ambience, plus sounds for punching, pulling, placing, pouring, growing and the ending.

## How it works

Everything is in one scene, `Assets/_Project/Scenes/Universe.unity`. Scripts are in `Assets/_Project/Scripts` (Core, Destroyer, Builder).

```
Universe
├─ GameSystems          GameFlowManager, PerspectiveSwitcher, FragmentKeeper, SwitchButton
├─ XR Rig (OVRCameraRig)            the player; scaled x20 as Destroyer, x1 as Builder
│  ├─ CenterEyeAnchor
│  │  └─ HintCanvas     HudFollow, FlowHints (hints in the top-left)
│  ├─ LeftHandAnchor / RightHandAnchor
│  │  ├─ DestroyerHand  HandVelocityTracker, DestroyerButtonAssist, HandPose (blue)
│  │  └─ BuilderHand    HandVelocityTracker, FragmentAttractor, FragmentGrabber, HandPose (gold)
│  └─ CentralArtifact   the gold cube, grab to switch (VS1 only, gone after the switch)
├─ Asteroids
│  └─ Asteroid_1..3     Asteroid: Shell / Inside / Core / Broken, one shown at a time
├─ Islands
│  └─ Island_1..3       Island, LifeGrowth, Critters
│     ├─ Slot_Ground_Rock / Slot_Lake_Ice / Slot_Lotus_Crystal    IslandSlot
│     └─ Life           everything that grows (moss, reeds, bushes, fish, lotus, tree, fireflies)
├─ Reveal               RevealThreads
├─ Anchors              where the Builder / Destroyer stand
├─ Stars, Starlight     sky, ShootingStars
├─ Audio                SoundDirector
└─ FadeCanvas           black fade (off: the switch is instant)
```

How the parts work together:

1. The game starts in step 1. `PerspectiveSwitcher` (on GameSystems) scales the XR Rig to x20 and turns on the DestroyerHands, so the asteroids are within reach and the islands are far below.
2. A DestroyerHand hits an Asteroid. `HandVelocityTracker` gives the speed in real m/s, so the x20 scale doesn't matter. A fast hit opens the next layer and spawns a rock, ice or crystal fragment, which drifts to a spot above its island (Asteroid_1 goes to Island_1, and so on).
3. After the third layer the Asteroid sends `onOpened`. When `GameFlowManager` has counted 3, the switch is unlocked. Pressing A / B / X / Y (`SwitchButton`) or grabbing the CentralArtifact (grip while the hand is inside it) asks for it.
4. `PerspectiveSwitcher` scales the rig back to x1, moves it to the Builder's spot and swaps to the BuilderHands, all at once. It is the same scene, nothing is loaded or copied, which is why both VSs share one VE.
5. The BuilderHands pull fragments with the trigger and grab them with the grip. Each IslandSlot accepts one material. The Island turns on the matching part of Life (`LifeGrowth`), and when all three slots are filled it sends `onAlive`.
6. When `GameFlowManager` has counted 3 alive islands it starts step 3, and `RevealThreads` draws the threads of light.

Added at runtime (not in the scene): `GlowDeer` (the deer), `RestartButton` (hold MENU), `ControllerAnchorFallback` (keeps the hands on the controllers). Without a headset, `DesktopRigSimulator` on the XR Rig lets you play with mouse and keyboard.

## Assets

```
Assets
├─ _Project                  everything we made
│  ├─ Scenes                 Universe.unity
│  ├─ Scripts                Core (flow, switch, input, hints, sound), Destroyer, Builder
│  ├─ Prefabs                Asteroid, Island, Fragment_Rock / Ice / Crystal
│  ├─ Materials              our materials, Skybox (nebula sky)
│  ├─ Shaders                hands of light, light threads, water, stream, stars, wings, hint text
│  ├─ Audio                  ambience and sound effects (.wav)
│  ├─ Art/Stream             stream and waterfall meshes
│  └─ Editor                 Quest build settings (controllers only, compileSdk fix)
├─ 3D_Game_Assets_Flora      grass, flowers, ferns, reeds, bushes, mushrooms, trees, stones
├─ Asteroids pack            asteroid models and textures
├─ Mid Moon Studio           floating island model
├─ Floreswa                  fish models
├─ SineVFX                   crystal model
├─ Nebula Skyboxes           nebula sky texture
└─ Oculus, XR, Plugins, Resources, Settings    Meta XR / OpenXR / URP settings
```
