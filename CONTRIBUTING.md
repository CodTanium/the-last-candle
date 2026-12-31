# Help to build The Last Candle

Every help is welcome: code, monsters, maps, sounds, texts, tests and bug reports.

## Report a bug or an idea
Open an [issue](https://github.com/CodTanium/the-last-candle/issues/new/choose). For a bug, say what you did, what happened and what you expected. A picture helps a lot.

## Change something
1. Fork the repo and make a branch.
2. Set the project up as in the [README](docs/GAME.md#build-it-yourself).
3. Make one small change.
4. Test it in Git Bash from the short folder:
   ```bash
   cd ~/TheLastCandle
   bash AgentScripts/ng.sh compile 60
   bash AgentScripts/ng.sh check
   ```
5. Open a pull request. Say what changed and which test you ran.

## Rules
- **Do not change the scenes by hand.** They are made by code in `Assets/Game/Editor`, and the next build overwrites them.
- One MonoBehaviour per file, with the same name as the file.
- Do not edit `Assets/Mirror`.
- **Only art and sound with a free licence** (your own work, CC0 or CC BY). Add a line to [CREDITS.md](CREDITS.md). Packs from the Unity Asset Store are not allowed here, not even the free ones.

## A new monster
Add one line to `Assets/Game/Resources/Data/bestiary.txt`, make its body with `tools/blender/bake-all.sh`, then run `bash AgentScripts/forge-import.sh monsters`.

By sending a change you agree that it gets the [MIT licence](LICENSE). Be kind to each other: see the [code of conduct](CODE_OF_CONDUCT.md).
