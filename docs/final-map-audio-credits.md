# Final Map audio credits

The game WAVs live in `Assets/Resources/FinalMap/Audio`. The sources below were published under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). The approved audition WAVs were copied into the project without further editing.

- **BMacZero (Brian MacIntosh)**, [Mechanical Sounds](https://opengameart.org/content/mechanical-sounds).
- **YCbCr**, [Generator (loop)](https://opengameart.org/content/generator-loop).
- **rubberduck**, [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx).
- **sinny**, [old elevator door](https://opengameart.org/content/old-elevator-door).
- **Kenney**, [Interface Sounds](https://kenney.nl/assets/interface-sounds).

| Game WAV | Source | Processing |
| --- | --- | --- |
| `PlatePress.wav` | BMacZero, `lightclunk1.wav` | File renamed |
| `PlateRelease.wav` | BMacZero, `lightclunk2.wav` | File renamed |
| `BridgeLock.wav` | BMacZero, `clank1.wav` | Blended with a pitched-down, low-pass-filtered copy |
| `LiftStart.wav` | BMacZero, `mechanical2.wav` and YCbCr, `loop_generator_1.mp3` | Mechanical engagement with a rising motor layer |
| `LiftRun.wav` | YCbCr, `loop_generator_1.mp3` | Filtered and crossfaded into a seamless loop |
| `LiftArrive.wav` | YCbCr, `loop_generator_1.mp3` and rubberduck, `metal_slam_01.ogg` | Fading motor and pitched-down stop impact |
| `DarkPassageOpen.wav` | sinny, `old_elevator_door.mp3` | Trimmed and faded |
| `OpticalPickup.wav` | BMacZero, `rattle1.wav` | Trimmed and faded |
| `OpticalInstall.wav` | rubberduck, `metal_sheet_05.ogg` and `metal_hit_03.ogg` | Blended contact and latch sounds |
| `OpticalRemove.wav` | BMacZero, `squeakyclick1.wav` and rubberduck, `metal_sheet_01.ogg` | Blended release and scrape sounds |
| `ReceiverOn.wav` | Kenney, `click_001.ogg` and `bong_001.ogg` | Click and filtered, pitched-down resonance |
| `RecordStart.wav` | Kenney, `click_001.ogg` | Single pitched click |
| `RecordSaved.wav` | Kenney, `confirmation_001.ogg` | Pitched and faded |
| `PlaybackStart.wav` | Kenney, `click_001.ogg` | Two clicks with different pitch |

Playback volumes, attenuation distances, and the lift loop fade are in `Assets/Scripts/FinalSceneAudio.cs`.

## Second-floor additions

| Game WAV | Source | Processing |
| --- | --- | --- |
| `DoorOneClear.wav` | rubberduck, `metal_close_01.ogg` and BMacZero, `lightclunk1.wav` | Trimmed and layered contact and latch sounds |
| `DoorTwoClear.wav` | Same sources as `DoorOneClear.wav` | Pitched down and faded |
| `MirrorCircuitOn.wav` | Kenney, `click_001.ogg` and `bong_001.ogg` | Click and two filtered tones |

The second floor shares the bridge, plate, lift, optical interaction, and local receiver WAVs listed above.

## Third floor and ending

| Game WAV | Source | Processing |
| --- | --- | --- |
| `ReceiverBrake.wav` | rubberduck, `metal_spring_02.ogg` and BMacZero, `mechanical2.wav` | Filtered and layered friction and clamp |
| `BeamConfirmed.wav` | Kenney, `glass_001.ogg` | Slight pitch and high-frequency softening, with a brief lead-in |
| `ExitPassable.wav` | rubberduck, `metal_slam_01.ogg` and BMacZero, `clank1.wav` | Pitched and layered gate impact and latch |
| `MEEnding.wav` | Kenney, `bong_001.ogg` | Filtered, pitched layers and quiet decays |

Third-floor optical item interactions reuse the earlier pickup and socket WAVs. The ending uses a separate 2D audio source and the existing player listener.

## Jry scene and movement audio

`TestFinalScene` uses `FinalSceneAudio` and the existing player listener. In the integration branch, the ME cue plays once when `TapeEndingSequence` begins.

| Game WAV | Source and processing |
| --- | --- |
| `ConcreteStep1–4.wav` | [GboxMikeFozzy, Footsteps](https://opengameart.org/content/footsteps-0), edited and leveled subway footstep recordings 01, 03, 04, 06 |
| `MetalStep1–4.wav` | GboxMikeFozzy footfalls with rubberduck metal-sheet, hit and spring accents |
| `LandingNormal.wav`, `LandingHeavy.wav` | [MentalSanityOff, Jump Landing Sound](https://opengameart.org/content/jump-landing-sound), edited, with a footstep layer on the heavy version |
| `CrateStart.wav`, `CrateMoving.wav`, `CrateStop.wav` | [AntumDeluge, Scrapes](https://opengameart.org/content/scrapes), trimmed, filtered and looped where needed |
| `RoomWater.wav`, `RoomVent.wav` | [rubberduck, 100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2), water 02 and machine 01, filtered and crossfaded |

The listed movement and ambience source packs are CC0. The combined examples on the audition page are listening references.
