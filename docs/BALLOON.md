# The Sky Bridge and the royal airship

**What:** a flying boat under a silk balloon that takes you from place to place, like a flight path. **Where:** behind the station, at the end of the long wooden bridge. The place `src/game/Assets/Game/Editor/BalloonBuilder.cs`, the flight `Runtime/Flight.cs`, `FlightStop.cs`, `AirShip.cs`, the models `tools/blender/balloon.py`.

Back to: [ROADMAP](ROADMAP.md) · [README](../README.md)

## Play it
1. Go to the station in the north. Right of the platform a stair goes up.
2. Walk 60 metres over the rails and the valley to the round landing.
3. Press **E** by the ship, or talk to Aurelie the Sky Captain.
4. Choose a place. **Space** lands at once.

| Landing place | Ashes | Opens when |
|---|---|---|
| The Sky Bridge | 15 | you have stood there |
| The Farmland | 15 | you have stood there |
| The Castle Ward | 15 | you have stood there |
| A round over the realm | 40 | always |
| Cinderhold, The Drowned Green | 60 | you have been there on foot |

In a storm the ship stays down.

## How it is built
- **The bridge:** a stair of 5.2 metres, planks on trestles that go down to the ground, a gate, lamps, and a landing with a wooden wind rose.
- **The ship:** a boat with a swan's neck, gallery and lamps; an envelope in royal blue and cream with gold suns and lilies, swags and tassels; two wings that beat; a burner that lights the silk from below.
- **The flight:** straight up, a wide bow through five to eight points, and down again. The ship leans into the turn, the burner roars when it climbs, the camera sinks from 30 to 20 degrees.
- **A new landing place:** one line in `Flight.Stops` and one `Landing(...)` in `BalloonBuilder.cs`.

## Where the ideas come from
| Idea | From |
|---|---|
| Blue silk, golden suns, zodiac and royal signs; a sheep, a duck and a rooster as first passengers | [The first flight, 1783 (Palace of Versailles)](https://en.chateauversailles.fr/discover/history/key-dates/first-hot-air-balloon-flight) |
| Swags, fringes, gallery | [Hot-air balloon (Getty)](https://www.getty.edu/publications/artists-things/things/hot-air-balloon/), [Get carried away (Cooper Hewitt)](https://www.cooperhewitt.org/2015/12/11/get-carried-away/) |
| Find a flight point first, pay a little, watch the land go by | [Flight path](https://warcraft.wiki.gg/wiki/Flight_path) and [Flight master (Warcraft Wiki)](https://warcraft.wiki.gg/wiki/Flight_master) |

## Test
`FlightTest`: the stair on foot, room for the ship at all three places, three flights and the round, and the way home on foot afterwards.
