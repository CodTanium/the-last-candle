#!/bin/bash
# Plays online for real: login, chat, a second player, the server restarts, the save comes back. Needs the server (homepage/) and Unity open.
#   bash tools/test-online.sh        pictures: src/game/Temp/shots/on_*.png
cd "$(dirname "$0")/.."; H=homepage; G=src/game; export NGIN=1
(cd $H && node server/test/bot.mjs make) || exit 1
(cd $H && node server/test/bot.mjs walk) > $G/Temp/bot.log 2>&1 & BOT=$!
N="bash AgentScripts/ng.sh"; cd $G; mkdir -p Temp/shots; touch Temp/notitle
$N eval 'UnityEditor.EditorApplication.isPlaying=false; return 1;' >/dev/null; sleep 1
$N eval 'UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Game/Generated/Village.unity"); return 1;' >/dev/null; $N run Tour Tour.Play >/dev/null
for i in $(seq 20); do sleep 1.5; $N run OnlineTest OnlineTest.Go | tail -1 | grep -q " on" && break; done
for i in $(seq 90); do
  sleep 2; if $N run OnlineTest OnlineTest.Step | grep -q restart; then (cd ../../$H && docker compose --env-file .env restart game) 2>&1 | tail -1; fi
  r=$($N run OnlineTest OnlineTest.Read 120); echo "$r" | grep -q "^running\|: running\|\"running" || break
done
echo "$r"; $N run Tour Tour.Stop >/dev/null; kill $BOT 2>/dev/null; cd ../../$H && node server/test/bot.mjs clean
