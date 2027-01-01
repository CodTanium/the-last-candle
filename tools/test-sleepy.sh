#!/bin/bash
# Logs in from the game at a server that still sleeps. Needs the server (homepage/) and Unity open.   bash tools/test-sleepy.sh
cd "$(dirname "$0")/.."; export NGIN=1; (cd homepage && node server/test/bot.mjs make) || exit 1
node tools/sleepy.mjs & S=$!; N="bash AgentScripts/ng.sh"; cd src/game; touch Temp/notitle
$N eval 'UnityEditor.EditorApplication.isPlaying=false; return 1;' >/dev/null; sleep 1; $N eval 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Generated/Village.unity"); return 1;' >/dev/null; $N run Tour Tour.Play >/dev/null
for i in $(seq 20); do sleep 1.5; $N run SleepyTest SleepyTest.Go | tail -1 | grep -q " on" && break; done
for i in $(seq 40); do sleep 2; r=$($N run SleepyTest SleepyTest.Read 120); echo "$r" | grep -q "running" || break; done; echo "$r"
$N run Tour Tour.Stop >/dev/null; kill $S 2>/dev/null; cd ../../homepage && node server/test/bot.mjs clean
