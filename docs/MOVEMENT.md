# How people move

**What:** the numbers behind walking and running, and how the game uses them.
**Where:** numbers `Runtime/BodyRules.cs` · trunk `Runtime/BodyGait.cs` · legs and feet `Runtime/FootLock.cs` · wrists and elbows `Runtime/HandGrip.cs` · test `AgentScripts/MoveTest.cs`
**Before this page:** [CLAUDE.md](../CLAUDE.md) (project rules) · [TOOLS-AND-PLUGINS.md](TOOLS-AND-PLUGINS.md) (commands)

## 1. The gait table
One row for each speed; the game blends between them. **Bold = measured in a study.** The rest is our own choice between the measured rows.

| Speed | Steps a minute | Stride | A foot stands | Pelvis turns | Chest turns | Lean | Knee folds |
|---|---|---|---|---|---|---|---|
| 0.40 m/s slow walk | **70** [1] | **0.91 m** in the study; 0.69 m here, from speed and steps | **72%** [1] | **11°** [1] | **12°** [1] | 1° | 55° |
| 0.93 m/s walk | **104** [1] | **1.27 m** in the study; 1.07 m here | **65%** [1] | 15° | 9° | 2° | 58° |
| 1.47 m/s brisk walk | **126** [1] | **1.55 m** in the study; 1.40 m here | **62%** [1] | **19°** [1] | **6°** [1] | 3° | 60° |
| 3.50 m/s jog | 165 | 2.55 m | **38%** [2] | 14° | 20° | 5° | 90° |
| 6.00 m/s run (the hero) | 186 | 3.87 m | 32% | 16° | 26° | 7° | 105° |
| 9.42 m/s sprint | **264** [3] | **4.30 m** [3] | 24% | 20° | 30° | 9° | 120° |

- **Lean:** elite runners stay upright while others lean more the faster they go, about 1° for each m/s [4]. We chose a little more, because the camera looks from above. Speeding up adds up to 10°, braking takes up to 9°.
- **Pelvis against chest:** in walking the chest reaches its turn later than the pelvis [1]. In running, studies find the upper trunk a little *ahead* of the pelvis [5]. The game turns them against each other at every speed, as the owner asked; that also reads better from above.
- **Not found:** measured steps for sideways walking, turning and stopping. Those use the same table.

## 2. Limits of the joints

| Joint | Limit | From |
|---|---|---|
| Elbow | folds up to 145° | 140° to 150° [6][7] |
| Knee | folds up to 140° | 150° [6] |
| Wrist | 70° to the palm, 60° back, 20° to the thumb, 30° to the little finger | [6][7] |
| Foot on a slope | tilts up to 25° | own choice, inside the range of the ankle |
| Chest correction | up to 35° | own choice |

## 3. What happens in every frame
1. The clip plays (`HeroRun`, `Walk_Loop`), at the pace of the table.
2. `BodyMotion`: blows, looks, breath.
3. `BodyGait`: the hip of the leading leg comes forward, the chest turns the other way, the head stays calm. The hero also gets the lean of the table; monsters keep their own bearing.
4. `FootLock`: **the leg in the air** is moved from the hip, the knee folds, the foot follows. **The foot on the ground** is held in place and stands on the real height and slope; the pelvis sinks for the lower foot and never rises.
5. `HandGrip`: hands on the weapon, then the limits of wrist and elbow.

`BodyRules.On = false` shows the old motion.

## 4. Measured, before and after
`t.sh MoveTest 40` plays both, one after the other (2026-12-29, hero).

| | Before | After |
|---|---|---|
| Lean, running at 6 m/s | 19.6° | 6.6° |
| Most knee fold, running | 130° | 106° |
| Pelvis and chest (+1 together, -1 against) | +1.00 | -0.95 |
| Wrist past its limit while hitting | 37° | 0° |
| Steps a minute and stride, running | the old foot lock let go and grabbed again, so its steps could not be counted | 176 and 4.10 m |

**Still open:** a foot is locked for 11% of the running stride, the table says 32%.

## Sources
1. [Trunk and pelvis in walking at 0.40, 0.93 and 1.47 m/s, Waseda University](https://waseda.repo.nii.ac.jp/record/22647/files/Honbun-6095.pdf)
2. [Biomechanics of Running, CSJM University](https://gyansanchay.csjmu.ac.in/wp-content/uploads/2022/02/Biomechanics-of-Running.pdf)
3. [Step length and frequency in the 100 m sprint, ISBS](https://ojs.ub.uni-konstanz.de/cpa/article/view/5455/4989)
4. [Preece: spine and pelvis of elite runners](https://salford-repository.worktribe.com/output/1404607/how-do-elite-endurance-runners-alter-movements-of-the-spine-and-pelvis-as-running-speed-increases) (summary read)
5. [Li: upper trunk and pelvis in treadmill running, ISBS 2015](https://ojs.ub.uni-konstanz.de/cpa/article/view/6591/5952)
6. [Range of motion by joint, WikEM](https://wikem.org/wiki/Range_of_motion_by_joint)
7. [Average ranges of joint movement, table 3.5.1, Australian DVA](https://clik.dva.gov.au/book/export/html/78034) (summary read)
8. [Foot placement with two-bone IK, ozz-animation](https://guillaumeblanc.github.io/ozz-animation/samples/foot_ik) (the method for the feet)
