# FireSafetyAR-26111
AR Fire and Emergency Safety Drill - Project 26111

## Credits
- Exit sign model: library-maze-exit-sign-green-baked-1024.glb (Sketchfab) – licence to be confirmed
- Fire Extinguisher 2 – Cameron "cron" Fraser (OpenGameArt), CC BY-SA 4.0
- Free Stylized Smoke Effects Pack – Maiami Studio (Unity Asset Store EULA)
- Particle Pack – Unity Technologies (Unity Asset Store EULA)

## Scenario 1 – Fire in the classroom (Unity 6000.6.7f1, AR Foundation 6.6, ARKit + ARCore)

Open `Assets/Scenes/FireDrill_Scenario1.unity` (or rebuild it with **Fire Safety > Build Scenario 1 Scene**). All code is in `Assets/FireSafety/`, all tunable numbers, the layout and the 9 Vietnamese quiz questions are in `Assets/FireSafety/Data/scenario_data.json`.

Flow (Vietnamese UI): Start → choose scenario (Scenario 2 "Smoke in the corridor" is Coming soon) → scan the floor → tap S (start) and E (Door B, 3–8 m away) → 3 s countdown → drill → result → quiz.

During the drill the learner acts physically:
- **Stay low:** the smoke layer descends from 0.95·H to 0.65·H in 25 s; above it the air bar empties in 12 s (fail: smoke inhalation), crouching refills it.
- **Avoid the fire:** the danger zone grows from 1.0 to 1.5 m in 60 s (−10 per entry); the 0.5 m core is a fail (burned).
- **Decision points (−10 each):** going towards burning Door A, tapping the backpack to take it, tapping the extinguisher for a fire that has already spread, and walking back inside after Door B. Stopping 1.5 s next to the backpack costs −10; walking past does not.
- **Finish:** pass Door B, then hold 3 s at the assembly point. PASS = no fail, Door B, assembly point and score ≥ 70; stars at 90/80/70; score = 100 − 10·hazards − 10·wrong − 0.5·max(0, t − 90).

Each run is logged to `drill_log.csv` in `Application.persistentDataPath`.

Tools: **Fire Safety > Preview Scenario 1 Layout** (builds the layout in the editor for a 5 m room), **Fire Safety > iOS > Build Xcode project**, **Fire Safety > Android > Build APK**. EditMode tests: Window > General > Test Runner (18 tests).
