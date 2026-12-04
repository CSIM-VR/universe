# Stardust (Unity VR)

A VR experience with two Virtual Subjectivenesses (VS) in one Virtual Environment (VE). The Destroyer breaks dead asteroids to free rock, ice and crystal. The Builder uses them to bring floating islands to life.

Unity 6.6(6000.6.4f1), URP, Meta XR SDK, Meta Quest 3 with controllers.

## The two VSs

|      | VS1: Destroyer                                                    | VS2: Builder                                                                         |
| ---- | ----------------------------------------------------------------- | ------------------------------------------------------------------------------------ |
| Who  | A giant (x20). The game starts here.                              | Human size, standing among the islands.                                              |
| Sees | Asteroids within reach, the islands far below beyond them like a small model. | The islands up close (grass, lake, creatures), the asteroids high in the sky.        |
| Does | Punches asteroids open with blue hands to free the materials.     | Pulls, grabs and places the materials with gold hands, pours water, plants crystals. |
| Feel | Power, low and dark ambience.                                     | Care and detail, warmer ambience.                                                    |

Both VSs are in the same VE, just at a different size: the giant looks down at the islands, the Builder looks up at the asteroids they broke. You start as the Builder on the bare islands, grow into the giant to break the asteroids, then shrink back to build. Each switch first jumps you to the new spot, then you grow or shrink in place for about 3 s (no turning or flying, so it is less dizzy), so the change of size is felt.

## Flow

0. Builder on bare islands: you start human size among 3 islands with no ground, water or life. The materials are locked in the asteroids above, so the hint tells you to press A / B / X / Y and become the giant. You grow to x20 in about 3 s.
1. Destroyer: punch each of the 3 asteroids 3 times (rock, then ice, then crystal). That gives 9 pieces, exactly enough for the 3 islands. Then press A / B / X / Y to go back as the Builder (you shrink back to x1).
2. Builder: the 3 islands are around you (left, front, right), each with its rock, ice and crystal floating above it. Put the rock in the gold ring, pour the ice into the blue ring, hold the crystal still in the violet ring.
3. Reveal: starts by itself when all 3 islands are alive. Threads of light connect each island to its asteroid, and the closing line appears: "Destroying leaves a mark. So does creating. What will yours be?"

What grows:

- Rock: soil, grass, small flowers
- Ice: lake, reeds, bushes, mushrooms, butterflies, then a stream and waterfall, then fish and dragonflies
- Crystal: lotus, lily pads, trees, fireflies
- All 3 islands alive: a deer of light that jumps between the islands

## Usability and interfaces

Controls: trigger = pull / punch, grip = grab, A / B / X / Y = switch (Builder to Destroyer at the start, back to Builder when the asteroids are open), hold MENU for 2 s = restart.

How the interface helps each role:

- The hands show who you are: big blue hands for the Destroyer, gold hands for the Builder.
- Destroyer: the asteroids are dull grey rock. Each hit throws out dark rock chunks, shakes the asteroid, makes it a bit smaller, changes its look (rock, ice, crystal, broken) and gives a short vibration. Pressing the trigger near an asteroid also counts as a punch, for players who can't swing hard.
- Builder: everything is within reach without walking or a joystick. The islands are around you and each island's materials float right above it. The rings use the same colours as the materials (gold rock, blue ice, violet crystal), and the crystal ring only appears once the lake is there, so the order is shown, not explained.
- Hints are placed in the world, up and to the left of where you look and clear of the asteroids and islands (while you grow or shrink they stay in front of you). They look the same in every step: role and step, goal, how, progress dots, buttons. At the start, and when the asteroids are open, a gold "NEXT" line tells you how to switch. In the last building step each island shows three dots in the material colours.
- The title on the hint panel ("VS1 DESTROYER" / "VS2 BUILDER") and the colour of the hands tell you which VS you are in.
- Hard to get stuck: as the Destroyer the switch only works once all 3 asteroids are open, and once you are back as the Builder it does nothing, so pressing A / B / X / Y by mistake does no harm. Lost materials come back by themselves, there are always enough to finish, and holding MENU restarts.

## Global experience

- Two moods in one story. As the Destroyer you are huge and powerful, with low, dark sound. As the Builder you are small and careful, with warmer sound and small details up close.
- What you destroy becomes what you build: every piece you punch out of an asteroid falls with a trail in its colour to its island. As the Builder, each piece you have not touched yet has a faint thread up to the asteroid it came from, and the hints say it too.
- Each material makes something grow right away (grass, a lake with fish, a lotus and a tree), and when all three islands are alive a deer of light appears and jumps between them.
- The same world seen at two sizes: the islands are a small model at the giant's feet, and later the asteroids hang huge above the Builder.
- The ending ties it together: threads of light link each island to the asteroid it came from, and the closing line reads "Destroying leaves a mark. So does creating. What will yours be?"
- Look and sound: nebula sky with twinkling stars and shooting stars. Each role has its own ambience (the Destroyer's is played lower, muffled and louder; the Builder's a bit higher and lighter, set on `SoundDirector`), plus sounds for punching, pulling, placing, pouring, growing and the ending.

## How it works

Everything is in one scene, `Assets/_Project/Scenes/Universe.unity`. Scripts are in `Assets/_Project/Scripts` (Core, Destroyer, Builder).

```
Universe
├─ GameSystems          GameFlowManager, PerspectiveSwitcher, FragmentKeeper, SwitchButton
├─ XR Rig (OVRCameraRig)            the player; scaled x20 as Destroyer, x1 as Builder
│  ├─ CenterEyeAnchor
│  │  └─ HintCanvas     HudFollow, FlowHints (hints placed in the world)
│  └─ LeftHandAnchor / RightHandAnchor
│     ├─ DestroyerHand  HandVelocityTracker, DestroyerButtonAssist, HandPose (blue)
│     └─ BuilderHand    HandVelocityTracker, FragmentAttractor, FragmentGrabber, HandPose (gold)
├─ Asteroids
│  └─ Asteroid_1..3     Asteroid: Shell / Inside / Core / Broken, one shown at a time
├─ Islands
│  └─ Island_1..3       Island, LifeGrowth, Critters
│     ├─ Slot_Ground_Rock / Slot_Lake_Ice / Slot_Lotus_Crystal    IslandSlot
│     └─ Life           everything that grows (moss, reeds, bushes, fish, lotus, tree, fireflies)
├─ Reveal               RevealThreads
├─ Anchors              where the Builder / Destroyer stand (at start the giant is moved to z 20, facing back, so the islands are in view: `islandsInView`)
├─ Stars, Starlight     sky, ShootingStars
├─ Audio                SoundDirector
└─ FadeCanvas           black fade (not used: the switch shows the growth / shrink)
```

How the scripts work together:

![How the scripts work together](Docs/scripts-diagram.png)

Step by step:

1. The game starts in step 0 as the Builder (`builderFirst` on `PerspectiveSwitcher`, on GameSystems). A / B / X / Y starts step 1: the switcher turns on the DestroyerHands, jumps the XR Rig to the Destroyer's spot and then grows it to x20 in place over 3 s (`scaleInPlace`), so the asteroids are within reach and the islands are far below.
2. A DestroyerHand hits an Asteroid. `HandVelocityTracker` gives the speed in real m/s, so the x20 scale doesn't matter. A fast hit opens the next layer and spawns a rock, ice or crystal fragment, which drifts to a spot above its island (Asteroid_1 goes to Island_1, and so on). `FragmentLink` gives it a trail and, for the Builder, a thread back to its asteroid.
3. After the third layer the Asteroid sends `onOpened`. When `GameFlowManager` has counted 3, the switch is unlocked. Pressing A / B / X / Y (`SwitchButton`) asks for it.
4. `PerspectiveSwitcher` swaps to the BuilderHands, jumps the rig to the Builder's spot and shrinks it back to x1 in place over 3 s (`growTransition`, `scaleInPlace`). It is the same scene, nothing is loaded or copied, which is why both VSs share one VE.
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
