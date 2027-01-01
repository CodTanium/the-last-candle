// Book ch. 22 (Using Databases in Modules)
// All SQL of the project is in this file.
// Every value goes in as $1, $2 ... and never inside the text of the query: that is what stops SQL injection.
import { randomUUID } from 'node:crypto';
import { readFile } from 'node:fs/promises';
import connectPgSimple from 'connect-pg-simple';
import pg from 'pg';
import config from '../config.js';

pg.types.setTypeParser(20, Number); // count(*) arrives as text without this

/** "This name is taken": the visitor sees the text under the right field. */
class Taken extends Error {
  constructor(field) {
    super(`This ${field} is taken`);
    this.status = 409;
    this.expose = true;
    this.fields = { [field]: `This ${field} is taken` };
  }
}

// The database says password_hash, JavaScript says passwordHash. These two functions translate one row.
function toUser(row) {
  if (!row) return undefined;
  return {
    id: row.id,
    name: row.name,
    email: row.email,
    passwordHash: row.password_hash,
    role: row.role,
    banned: row.banned,
    muted: row.muted,
    loginVersion: row.login_version,
    createdAt: row.created_at,
    seenAt: row.seen_at,
    heroes: row.heroes,
  };
}

function toHero(row) {
  if (!row) return undefined;
  return {
    id: row.id,
    userId: row.user_id,
    name: row.name,
    calling: row.calling,
    look: row.look,
    level: row.level,
    xp: row.xp,
    skillPoints: row.skill_points,
    ashes: row.ashes,
    banked: row.banked,
    map: row.map,
    depth: row.depth,
    health: row.health,
    farmLevel: row.farm_level,
    played: row.played,
    flag: row.flag,
    createdAt: row.created_at,
    savedAt: row.saved_at,
    owner: row.owner,
  };
}

// All columns of a hero, but not the big save text.
const HERO = `c.id, c.user_id, c.name, c.calling, c.look, c.level, c.xp, c.skill_points, c.ashes, c.banked,
  c.map, c.depth, c.health, c.farm_level, c.played, c.flag, c.created_at, c.saved_at`;

const CHAT_LINE = `select t.id, t.at, t.user_id as "userId", t.name, t.place, t.text, u.name as account
  from chat t join users u on u.id = t.user_id`;

export async function open() {
  const pool = new pg.Pool({ connectionString: config.postgresUrl, max: 10, statement_timeout: 10_000 });
  pool.on('error', (err) => console.error('postgres:', err.message)); // a lost idle connection must not stop the server

  try {
    await makeTables(pool);
  } catch (err) {
    await pool.end();
    throw err;
  }

  // Three small helpers: run a query, get one row, get all rows.
  const query = (text, values) => pool.query(text, values);
  const one = async (text, values) => (await query(text, values)).rows[0];
  const many = async (text, values) => (await query(text, values)).rows;

  /** Insert one row. When the name or the email exists already, throw Taken. */
  async function insertUnique(text, values) {
    try {
      return await one(text, values);
    } catch (err) {
      const isDuplicate = err.code === '23505'; // unique_violation
      if (!isDuplicate) throw err;
      throw new Taken(err.constraint.includes('email') ? 'email' : 'name');
    }
  }

  const users = {
    async create({ name, email, passwordHash }) {
      const row = await insertUnique(
        'insert into users (id, name, name_key, email, password_hash) values ($1, $2, $3, $4, $5) returning *',
        [randomUUID(), name, name.toLowerCase(), email, passwordHash],
      );
      return toUser(row);
    },
    async byId(id) {
      return toUser(await one('select * from users where id = $1', [id]));
    },
    async byLogin(nameOrEmail) {
      return toUser(await one('select * from users where name_key = $1 or email = $1', [nameOrEmail.toLowerCase()]));
    },
    async list(search, limit, offset) {
      const rows = await many(
        `select u.*, count(c.id) as heroes
         from users u left join characters c on c.user_id = u.id
         where strpos(u.name_key, $1) > 0 or strpos(u.email, $1) > 0
         group by u.id
         order by u.created_at desc, u.id
         limit $2 offset $3`,
        [search.toLowerCase(), limit, offset],
      );
      return rows.map(toUser);
    },
    async admins() {
      return (await one("select count(*) as n from users where role = 'admin'")).n;
    },
    seen: (id) => query('update users set seen_at = now() where id = $1', [id]),
    // login_version + 1 ends every other login of this account
    setPassword: (id, hash) => query('update users set password_hash = $2, login_version = login_version + 1 where id = $1', [id, hash]),
    setRole: (id, role) => query('update users set role = $2, login_version = login_version + 1 where id = $1', [id, role]),
    setBanned: (id, banned) => query('update users set banned = $2, login_version = login_version + 1 where id = $1', [id, banned]),
    setMuted: (id, muted) => query('update users set muted = $2 where id = $1', [id, muted]),
    remove: (id) => query('delete from users where id = $1', [id]), // "on delete cascade" takes the heroes with it
  };

  const heroes = {
    async create({ userId, name, calling, look }) {
      const row = await insertUnique(
        'insert into characters (id, user_id, name, name_key, calling, look) values ($1, $2, $3, $4, $5, $6) returning *',
        [randomUUID(), userId, name, name.toLowerCase(), calling, look],
      );
      return toHero(row);
    },
    async ofUser(userId) {
      const rows = await many(
        `select ${HERO} from characters c where c.user_id = $1 order by c.saved_at desc nulls last, c.created_at desc`,
        [userId],
      );
      return rows.map(toHero);
    },
    async byId(id) {
      const row = await one(
        `select ${HERO}, u.name as owner from characters c join users u on u.id = c.user_id where c.id = $1`,
        [id],
      );
      return toHero(row);
    },
    async saveText(id) {
      const row = await one('select save from characters where id = $1', [id]);
      return row?.save ?? '';
    },

    /** Everything about one hero. This is what the hero page shows. */
    async full(id) {
      const hero = await heroes.byId(id);
      if (!hero) return null;

      const items = await many(
        `select box, slot, item_id as "itemId", count, enchant, enchant_level as "enchantLevel", rank, tier, temper, mods
         from character_items where character_id = $1`,
        [id],
      );
      const quests = await many('select quest_id as "questId", state, progress from character_quests where character_id = $1', [id]);
      const skills = await many(
        'select kind, skill_id as "skillId", rank from character_skills where character_id = $1 order by rank desc, skill_id',
        [id],
      );
      const homes = await many('select home_id as "homeId", floor, wall, things from character_homes where character_id = $1', [id]);

      return { ...hero, items, quests, skills, homes };
    },

    /** One save = one transaction: all tables change together or not at all. */
    async save(id, save, text, flag, seconds) {
      const client = await pool.connect();
      try {
        await client.query('begin');
        await client.query(
          `update characters set
             level = $2, xp = $3, skill_points = $4, ashes = $5, banked = $6,
             map = $7, depth = $8, health = $9, farm_level = $10, look = $11,
             flag = case when $12 = '' then flag else $12 end,
             played = played + $13,
             save_before = save, save = $14, saved_at = now()
           where id = $1`,
          [id, save.level, save.xp, save.skillPoints, save.ashes, save.banked, save.map, save.depth, save.health, save.farmLevel, save.look, flag, seconds, text],
        );

        // Take the old lists away ...
        await client.query('delete from character_items where character_id = $1', [id]);
        await client.query('delete from character_quests where character_id = $1', [id]);
        await client.query('delete from character_skills where character_id = $1', [id]);
        await client.query('delete from character_homes where character_id = $1', [id]);

        // ... and put the new ones in. jsonb_to_recordset turns a JSON list into rows, so each list is ONE query.
        await client.query(
          `insert into character_items
           select $1, r.* from jsonb_to_recordset($2::jsonb)
           as r(box text, slot text, "itemId" text, count int, enchant text, "enchantLevel" int, rank int, tier int, temper int, mods jsonb)`,
          [id, JSON.stringify(save.items)],
        );
        await client.query(
          `insert into character_quests
           select $1, r.* from jsonb_to_recordset($2::jsonb) as r("questId" text, state int, progress int[])`,
          [id, JSON.stringify(save.quests)],
        );
        await client.query(
          `insert into character_skills
           select $1, r.* from jsonb_to_recordset($2::jsonb) as r(kind text, "skillId" text, rank int)`,
          [id, JSON.stringify(save.skills)],
        );
        await client.query(
          `insert into character_homes
           select $1, r.* from jsonb_to_recordset($2::jsonb) as r("homeId" text, floor text, wall text, things int)`,
          [id, JSON.stringify(save.homes)],
        );
        await client.query('commit');
      } catch (err) {
        await client.query('rollback');
        throw err;
      } finally {
        client.release();
      }
    },

    /** The hall of heroes: no closed accounts and no marked heroes. */
    async ladder(limit) {
      const rows = await many(
        `select ${HERO} from characters c join users u on u.id = c.user_id
         where not u.banned and c.flag = '' and c.saved_at is not null
         order by c.level desc, c.xp desc, c.id
         limit $1`,
        [limit],
      );
      return rows.map(toHero);
    },
    /** For the admin: marked heroes first. */
    async list(search, limit, offset) {
      const rows = await many(
        `select ${HERO}, u.name as owner from characters c join users u on u.id = c.user_id
         where strpos(c.name_key, $1) > 0 or strpos(u.name_key, $1) > 0
         order by (c.flag <> '') desc, c.saved_at desc nulls last, c.id
         limit $2 offset $3`,
        [search.toLowerCase(), limit, offset],
      );
      return rows.map(toHero);
    },
    clearFlag: (id) => query("update characters set flag = '' where id = $1", [id]),
    remove: (id) => query('delete from characters where id = $1', [id]),
  };

  const tokens = {
    create: (hash, userId, expiresAt) => query('insert into game_tokens (token_hash, user_id, expires_at) values ($1, $2, $3)', [hash, userId, expiresAt]),
    async find(hash) {
      const row = await one(
        'select u.* from game_tokens t join users u on u.id = t.user_id where t.token_hash = $1 and t.expires_at > now()',
        [hash],
      );
      return toUser(row);
    },
    removeOf: (userId) => query('delete from game_tokens where user_id = $1', [userId]),
    clean: () => query('delete from game_tokens where expires_at < now()'),
  };

  const chat = {
    add: (userId, name, place, text) => one('insert into chat (user_id, name, place, text) values ($1, $2, $3, $4) returning id', [userId, name, place, text]),
    async latest(limit) {
      const rows = await many(`${CHAT_LINE} order by t.id desc limit $1`, [limit]);
      return rows.reverse(); // the oldest first
    },
    byId: (id) => one(`${CHAT_LINE} where t.id = $1`, [id]),
    remove: (id) => query('delete from chat where id = $1', [id]),
    clean: (days) => query("delete from chat where at < now() - $1 * interval '1 day'", [days]),
  };

  const log = {
    add: (admin, action, target) => query('insert into admin_log (admin, action, target) values ($1, $2, $3)', [admin, action, target]),
    list: (limit) => many('select at, admin, action, target from admin_log order by id desc limit $1', [limit]),
  };

  /** The numbers at the top of the admin page. */
  const numbers = () => one(`select
    (select count(*) from users) as users,
    (select count(*) from characters) as heroes,
    (select count(*) from users where seen_at > now() - interval '1 day') as today,
    (select count(*) from characters where flag <> '') as flagged,
    (select coalesce(sum(played), 0) from characters) as played`);

  /** The logins of the website are kept in the table web_sessions. */
  function sessionStore(session) {
    const Store = connectPgSimple(session);
    return new Store({ pool, tableName: 'web_sessions', createTableIfMissing: true });
  }

  return {
    users,
    heroes,
    tokens,
    chat,
    log,
    numbers,
    sessionStore,
    ping: () => query('select 1'),
    wipe: () => query('truncate users, admin_log cascade'), // only the tests use this
    close: () => pool.end(),
  };
}

/** Two programs (API and game server) can start at the same time: the lock lets one of them make the tables first. */
async function makeTables(pool) {
  const schema = await readFile(new URL('./schema.sql', import.meta.url), 'utf8');
  const client = await pool.connect();
  try {
    await client.query('begin');
    await client.query('select pg_advisory_xact_lock(77001)');
    await client.query(schema);
    await client.query('commit');
  } catch (err) {
    await client.query('rollback').catch(() => {});
    throw err;
  } finally {
    client.release();
  }
}
