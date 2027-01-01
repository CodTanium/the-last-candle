# What a fight does to the ground

**What:** two layers. Until level 50 the ground itself breaks, and stays broken. From level 50 magic circles wake up on top of it.
**Where:** broken ground `Runtime/Scars.cs` + `Shaders/Scar.shader` · magic circles `Runtime/GroundMark.cs` + `Shaders/Sigil.shader` · protected zone `Runtime/Pz.cs` · tests `AgentScripts/ScarTest.cs`, `MarkTest.cs`
**Before this page:** [CLAUDE.md](../CLAUDE.md) (project rules) · [MOVEMENT.md](MOVEMENT.md) (how the hero moves)

## 1. The purpose (owner, 2026-12-30)
> Magic circles are the reward for **level 50**. Until then only the ground shows the fight: damaged stone, pushed-away stones, the impact, and it is permanent.

| Hero | What a heavy blow or spell leaves |
|---|---|
| Level 1 to 49 | broken ground |
| Level 50 and up | broken ground **and** a glowing circle: five levels, by how great the blow is |
| In a protected zone (**pz**, the town) | nothing; nobody can attack there |

## 2. Broken ground
| Ground | What happens | Where |
|---|---|---|
| Stone | cracked and sunken slabs, stones pushed out of the hole | crypt, fortress, arena |
| Sand | a crater with a rim | colosseum |
| Earth | torn soil, clods | jungle, elder realm |
| Ice | long pale cracks | frost realm |
| Metal | dents | submarine |

- **Permanent:** kept per map, also in the save (60 places a map). A second blow on one spot makes the hole deeper.
- **No glitches with things:** the damage is painted on flat floor only (not on crates, walls, feet or water). Each loose stone looks for a free, flat place first and has no collider, so nobody trips.
- **Limits:** 180 places a map; the oldest goes first.

## 3. The five circles (from level 50)
| Level | Blow |
|---|---|
| 1 | a hard cut |
| 2, 3 | a skill |
| 4, 5 | a great spell |

Eight kinds: fire, frost, storm, shadow, holy, blood, poison, arcane.
