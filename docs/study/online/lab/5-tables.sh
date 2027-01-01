#!/bin/bash
# LAB 5. Look into the database of YOUR PC, then remove the lab account.   bash 5-tables.sh
ask() { echo; echo "candle=> $1"; docker exec last-candle-postgres-1 psql -U candle -d candle -c "$1"; }
ask "select u.name as account, c.name as hero, c.calling, c.level from users u join characters c on c.user_id = u.id where u.name = 'LabRuna'"
ask "select left(password_hash, 22) || '...' as password_hash, login_version from users where name = 'LabRuna'"
ask "select left(token_hash, 12) || '...' as token_hash, expires_at > now() as valid from game_tokens t join users u on u.id = t.user_id where u.name = 'LabRuna' limit 1"
ask "select place, name, text from chat where text = 'Hello from lab 3' order by id desc limit 1"
ask "delete from users where name = 'LabRuna'"
ask "select count(*) as heroes_left from characters where name = 'Lab Isolde'"
