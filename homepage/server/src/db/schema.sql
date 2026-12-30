-- PostgreSQL tables of The Last Candle online. Safe to run again: every line says "if not exists".
-- users 1 --- n characters 1 --- n character_items / character_quests / character_skills / character_homes

create table if not exists users (
  id            uuid primary key,
  name          text not null,
  name_key      text not null unique,            -- the name in small letters: "Runa" and "runa" are the same person
  email         text not null unique,
  password_hash text not null,                   -- scrypt, see lib/password.js. Never the password itself
  role          text not null default 'player' check (role in ('player', 'admin')),
  banned        boolean not null default false,
  login_version integer not null default 1,      -- goes up at a new password or a ban: every old login stops working
  created_at    timestamptz not null default now(),
  seen_at       timestamptz
);
alter table users add column if not exists muted boolean not null default false; -- may not write in the chat

create table if not exists characters (
  id           uuid primary key,
  user_id      uuid not null references users(id) on delete cascade,
  name         text not null,
  name_key     text not null unique,
  calling      text not null,                    -- Pilgrim, Reaver, Shade, Mason, Lancer
  look         text not null default '0,0,0,1',  -- outfit,woman,hair,hair colour
  level        integer not null default 1,
  xp           real not null default 0,
  skill_points integer not null default 0,
  ashes        integer not null default 0,       -- the money of the game
  banked       integer not null default 0,
  map          text not null default 'Village',
  depth        integer not null default 1,
  health       real not null default 1,
  farm_level   integer not null default 1,
  played       integer not null default 0,       -- seconds
  flag         text not null default '',         -- why the server finds this save strange ('' = fine)
  save         text not null default '',         -- the game's own save file, word for word
  save_before  text not null default '',         -- the one before it
  created_at   timestamptz not null default now(),
  saved_at     timestamptz
);
create index if not exists characters_user on characters(user_id);
create index if not exists characters_ladder on characters(level desc, xp desc);

create table if not exists character_items (
  character_id uuid not null references characters(id) on delete cascade,
  box          text not null,                    -- worn, bag, stash, farm_bag, farm_stash
  slot         text not null,                    -- worn: "weapon", "head"...   other boxes: the number of the place
  item_id      text not null,                    -- an id in website/data/items.json
  count        integer not null,
  enchant      text not null default '',
  enchant_level integer not null default 0,
  rank         integer not null default 0,       -- smith: sharpened
  tier         integer not null default 0,       -- smith: reforged
  temper       integer not null default 0,
  mods         jsonb not null default '[]',      -- [{ "stat": "Armor", "flat": 12, "pct": 0 }]
  primary key (character_id, box, slot)
);

create table if not exists character_quests (
  character_id uuid not null references characters(id) on delete cascade,
  quest_id     text not null,
  state        integer not null,                 -- 0 not begun, 1 active, 2 ready, 3 done
  progress     integer[] not null default '{}',
  primary key (character_id, quest_id)
);

create table if not exists character_skills (
  character_id uuid not null references characters(id) on delete cascade,
  kind         text not null,                    -- tree, mastery, farming
  skill_id     text not null,
  rank         integer not null,
  primary key (character_id, kind, skill_id)
);

create table if not exists character_homes (
  character_id uuid not null references characters(id) on delete cascade,
  home_id      text not null,
  floor        text not null default '',
  wall         text not null default '',
  things       integer not null default 0,
  primary key (character_id, home_id)
);

create table if not exists game_tokens (
  token_hash text primary key,                   -- SHA-256 of the token. A stolen database gives no logins
  user_id    uuid not null references users(id) on delete cascade,
  expires_at timestamptz not null
);

create table if not exists chat (
  id      bigint generated always as identity primary key,
  at      timestamptz not null default now(),
  user_id uuid not null references users(id) on delete cascade,
  name    text not null,                         -- the account (website) or the hero (game)
  place   text not null check (place in ('web', 'game')),
  text    text not null
);
create index if not exists chat_user on chat(user_id);
create index if not exists chat_at on chat(at);

create table if not exists admin_log (
  id     bigint generated always as identity primary key,
  at     timestamptz not null default now(),
  admin  text not null,
  action text not null,
  target text not null
);
