// Book ch. 22 (Using Databases in Modules) - PostgreSQL side
// Every value goes in as $1, $2 ... and never inside the text of the query: that is what stops SQL injection.
import { randomUUID } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import pg from 'pg';
import config from '../config.js';
import { Taken } from './index.js';

pg.types.setTypeParser(20, Number); // count(*) arrives as text without this

// Database names (snake_case) -> names in JavaScript (camelCase)
const user = (r) => r && { id: r.id, name: r.name, email: r.email, passwordHash: r.password_hash, role: r.role, banned: r.banned, muted: r.muted, loginVersion: r.login_version, createdAt: r.created_at, seenAt: r.seen_at, heroes: r.heroes };
const hero = (r) => r && { id: r.id, userId: r.user_id, name: r.name, calling: r.calling, look: r.look, level: r.level, xp: r.xp, skillPoints: r.skill_points, ashes: r.ashes, banked: r.banked, map: r.map, depth: r.depth, health: r.health, farmLevel: r.farm_level, played: r.played, flag: r.flag, createdAt: r.created_at, savedAt: r.saved_at, owner: r.owner };
const HERO = 'c.id, c.user_id, c.name, c.calling, c.look, c.level, c.xp, c.skill_points, c.ashes, c.banked, c.map, c.depth, c.health, c.farm_level, c.played, c.flag, c.created_at, c.saved_at';

export async function open() {
  const pool = new pg.Pool({ connectionString: config.postgresUrl, max: 10, statement_timeout: 10_000 });
  pool.on('error', (err) => console.error('postgres:', err.message)); // a lost idle connection must not stop the server
  try { await schema(pool); } catch (err) { await pool.end(); throw err; }

  const q = (text, values) => pool.query(text, values);
  const one = async (text, values) => (await q(text, values)).rows[0];
  const many = async (text, values) => (await q(text, values)).rows;
  const unique = async (work) => {
    try { return await work(); } catch (err) {
      if (err.code !== '23505') throw err; // 23505 = unique_violation
      throw new Taken(err.constraint.includes('email') ? 'email' : 'name');
    }
  };

  const users = {
    create: ({ name, email, passwordHash }) => unique(async () => user(await one('insert into users (id, name, name_key, email, password_hash) values ($1, $2, $3, $4, $5) returning *', [randomUUID(), name, name.toLowerCase(), email, passwordHash]))),
    byId: async (id) => user(await one('select * from users where id = $1', [id])),
    byLogin: async (text) => user(await one('select * from users where name_key = $1 or email = $1', [text.toLowerCase()])),
    list: async (search, limit, offset) => (await many(`select u.*, count(c.id) as heroes from users u left join characters c on c.user_id = u.id
      where strpos(u.name_key, $1) > 0 or strpos(u.email, $1) > 0 group by u.id order by u.created_at desc, u.id limit $2 offset $3`, [search.toLowerCase(), limit, offset])).map(user),
    seen: (id) => q('update users set seen_at = now() where id = $1', [id]),
    setPassword: (id, hash) => q('update users set password_hash = $2, login_version = login_version + 1 where id = $1', [id, hash]),
    setRole: (id, role) => q('update users set role = $2, login_version = login_version + 1 where id = $1', [id, role]),
    setBanned: (id, banned) => q('update users set banned = $2, login_version = login_version + 1 where id = $1', [id, banned]),
    setMuted: (id, muted) => q('update users set muted = $2 where id = $1', [id, muted]),
    remove: (id) => q('delete from users where id = $1', [id]), // "on delete cascade" takes the characters with it
    admins: async () => (await one("select count(*) as n from users where role = 'admin'")).n,
  };

  const heroes = {
    create: ({ userId, name, calling, look }) => unique(async () => hero(await one('insert into characters (id, user_id, name, name_key, calling, look) values ($1, $2, $3, $4, $5, $6) returning *', [randomUUID(), userId, name, name.toLowerCase(), calling, look]))),
    ofUser: async (userId) => (await many(`select ${HERO} from characters c where c.user_id = $1 order by c.saved_at desc nulls last, c.created_at desc`, [userId])).map(hero),
    byId: async (id) => hero(await one(`select ${HERO}, u.name as owner from characters c join users u on u.id = c.user_id where c.id = $1`, [id])),
    saveText: async (id) => (await one('select save from characters where id = $1', [id]))?.save ?? '',

    /** Everything about one hero, from six tables. This is what the character page shows. */
    async full(id) {
      const h = await heroes.byId(id);
      if (!h) return null;
      const [items, quests, skills, homes] = await Promise.all([
        many('select box, slot, item_id, count, enchant, enchant_level, rank, tier, temper, mods from character_items where character_id = $1', [id]),
        many('select quest_id, state, progress from character_quests where character_id = $1', [id]),
        many('select kind, skill_id, rank from character_skills where character_id = $1 order by rank desc, skill_id', [id]),
        many('select home_id, floor, wall, things from character_homes where character_id = $1', [id]),
      ]);
      return {
        ...h,
        items: items.map((r) => ({ box: r.box, slot: r.slot, itemId: r.item_id, count: r.count, enchant: r.enchant, enchantLevel: r.enchant_level, rank: r.rank, tier: r.tier, temper: r.temper, mods: r.mods })),
        quests: quests.map((r) => ({ questId: r.quest_id, state: r.state, progress: r.progress })),
        skills: skills.map((r) => ({ kind: r.kind, skillId: r.skill_id, rank: r.rank })),
        homes: homes.map((r) => ({ homeId: r.home_id, floor: r.floor, wall: r.wall, things: r.things })),
      };
    },

    /** One save = one transaction: all tables change together or not at all. */
    async save(id, s, text, flag, seconds) {
      const db = await pool.connect();
      try {
        await db.query('begin');
        await db.query(`update characters set level=$2, xp=$3, skill_points=$4, ashes=$5, banked=$6, map=$7, depth=$8, health=$9, farm_level=$10, look=$11,
          flag = case when $12 = '' then flag else $12 end, played = played + $13, save_before = save, save = $14, saved_at = now() where id=$1`,
          [id, s.level, s.xp, s.skillPoints, s.ashes, s.banked, s.map, s.depth, s.health, s.farmLevel, s.look, flag, seconds, text]);
        for (const t of ['items', 'quests', 'skills', 'homes']) await db.query(`delete from character_${t} where character_id = $1`, [id]);
        // jsonb_to_recordset: the whole list goes over in ONE query and not one query for each item
        await db.query(`insert into character_items select $1, r.* from jsonb_to_recordset($2::jsonb) as r(box text, slot text, "itemId" text, count int, enchant text, "enchantLevel" int, rank int, tier int, temper int, mods jsonb)`, [id, JSON.stringify(s.items)]);
        await db.query(`insert into character_quests select $1, r."questId", r.state, r.progress from jsonb_to_recordset($2::jsonb) as r("questId" text, state int, progress int[])`, [id, JSON.stringify(s.quests)]);
        await db.query(`insert into character_skills select $1, r.* from jsonb_to_recordset($2::jsonb) as r(kind text, "skillId" text, rank int)`, [id, JSON.stringify(s.skills)]);
        await db.query(`insert into character_homes select $1, r.* from jsonb_to_recordset($2::jsonb) as r("homeId" text, floor text, wall text, things int)`, [id, JSON.stringify(s.homes)]);
        await db.query('commit');
      } catch (err) {
        await db.query('rollback');
        throw err;
      } finally {
        db.release();
      }
    },
    remove: (id) => q('delete from characters where id = $1', [id]),
    clearFlag: (id) => q("update characters set flag = '' where id = $1", [id]),
    ladder: async (limit) => (await many(`select ${HERO} from characters c join users u on u.id = c.user_id where not u.banned and c.flag = '' and c.saved_at is not null order by c.level desc, c.xp desc, c.id limit $1`, [limit])).map(hero),
    list: async (search, limit, offset) => (await many(`select ${HERO}, u.name as owner from characters c join users u on u.id = c.user_id where strpos(c.name_key, $1) > 0 or strpos(u.name_key, $1) > 0 order by (c.flag <> '') desc, c.saved_at desc nulls last, c.id limit $2 offset $3`, [search.toLowerCase(), limit, offset])).map(hero),
  };

  const tokens = {
    create: (hash, userId, expiresAt) => q('insert into game_tokens (token_hash, user_id, expires_at) values ($1, $2, $3)', [hash, userId, expiresAt]),
    find: async (hash) => user(await one('select u.* from game_tokens t join users u on u.id = t.user_id where t.token_hash = $1 and t.expires_at > now()', [hash])),
    removeOf: (userId) => q('delete from game_tokens where user_id = $1', [userId]),
    clean: () => q('delete from game_tokens where expires_at < now()'),
  };

  const LINE = 'select t.id, t.at, t.user_id as "userId", t.name, t.place, t.text, u.name as account from chat t join users u on u.id = t.user_id';
  const chat = {
    add: (userId, name, place, text) => one('insert into chat (user_id, name, place, text) values ($1, $2, $3, $4) returning id', [userId, name, place, text]),
    latest: async (limit) => (await many(`${LINE} order by t.id desc limit $1`, [limit])).reverse(), // the oldest first
    byId: (id) => one(`${LINE} where t.id = $1`, [id]),
    remove: (id) => q('delete from chat where id = $1', [id]),
    clean: (days) => q("delete from chat where at < now() - $1 * interval '1 day'", [days]),
  };

  const log = {
    add: (admin, action, target) => q('insert into admin_log (admin, action, target) values ($1, $2, $3)', [admin, action, target]),
    list: (limit) => many('select at, admin, action, target from admin_log order by id desc limit $1', [limit]),
  };

  return {
    type: 'postgres', users, heroes, tokens, chat, log,
    ping: () => q('select 1'),
    numbers: () => one(`select (select count(*) from users) as users, (select count(*) from characters) as heroes, (select count(*) from users where seen_at > now() - interval '1 day') as today, (select count(*) from characters where flag <> '') as flagged, (select coalesce(sum(played), 0) from characters) as played`),
    async sessionStore(session) {
      const { default: connect } = await import('connect-pg-simple');
      return new (connect(session))({ pool, tableName: 'web_sessions', createTableIfMissing: true });
    },
    wipe: () => q('truncate users, admin_log cascade'), // only the tests use this
    close: () => pool.end(),
  };
}

/** Two programs (API and game server) can start at the same time: the lock lets one of them make the tables first. */
async function schema(pool) {
  const db = await pool.connect();
  try {
    await db.query('begin');
    await db.query('select pg_advisory_xact_lock(77001)');
    await db.query(await readFile(new URL('./schema.sql', import.meta.url), 'utf8'));
    await db.query('commit');
  } catch (err) {
    await db.query('rollback').catch(() => {});
    throw err;
  } finally {
    db.release();
  }
}
