// Book ch. 22 (Using Databases in Modules) - MongoDB side
// The same functions as postgres.js. The difference to study: PostgreSQL spreads a hero over six tables,
// MongoDB keeps the whole hero in ONE document with lists inside, so one save is one write.
import { randomUUID } from 'node:crypto';
import { MongoClient } from 'mongodb';
import config from '../config.js';
import { Taken } from './index.js';

const out = (d) => { if (!d) return null; const { _id, nameKey, ...rest } = d; return { id: _id, ...rest }; };
const LIGHT = { save: 0, saveBefore: 0, items: 0, quests: 0, skills: 0, homes: 0 }; // what a list does not need
const safe = (text) => text.toLowerCase().replace(/[.*+?^${}()|[\]\\]/g, '\\$&'); // text for a search, never a pattern

export async function open() {
  const client = new MongoClient(config.mongoUrl, { maxPoolSize: 10, serverSelectionTimeoutMS: 4000 });
  try { await client.connect(); } catch (err) { await client.close(); throw err; }
  const db = client.db();
  const U = db.collection('users'), H = db.collection('characters'), T = db.collection('game_tokens'), C = db.collection('chat'), N = db.collection('counters'), L = db.collection('admin_log');
  await Promise.all([
    U.createIndex({ nameKey: 1 }, { unique: true }), U.createIndex({ email: 1 }, { unique: true }),
    H.createIndex({ nameKey: 1 }, { unique: true }), H.createIndex({ userId: 1 }), H.createIndex({ level: -1, xp: -1 }),
    C.createIndex({ at: 1 }), C.createIndex({ userId: 1 }),
    T.createIndex({ expiresAt: 1 }, { expireAfterSeconds: 0 }), // MongoDB throws old tokens away by itself
  ]);
  const unique = async (work) => {
    try { return await work(); } catch (err) {
      if (err.code !== 11000) throw err; // 11000 = duplicate key
      throw new Taken(err.keyPattern?.email ? 'email' : 'name');
    }
  };
  const newLogins = { $inc: { loginVersion: 1 } };
  const withOwner = async (list) => {
    const names = new Map((await U.find({ _id: { $in: list.map((h) => h.userId) } }, { projection: { name: 1 } }).toArray()).map((u) => [u._id, u.name]));
    return list.map((h) => ({ ...h, owner: names.get(h.userId) }));
  };

  const users = {
    create: ({ name, email, passwordHash }) => unique(async () => {
      const u = { _id: randomUUID(), name, nameKey: name.toLowerCase(), email, passwordHash, role: 'player', banned: false, muted: false, loginVersion: 1, createdAt: new Date(), seenAt: null };
      await U.insertOne(u);
      return out(u);
    }),
    byId: async (id) => out(await U.findOne({ _id: id })),
    byLogin: async (text) => out(await U.findOne({ $or: [{ nameKey: text.toLowerCase() }, { email: text.toLowerCase() }] })),
    async list(search, limit, offset) {
      const find = { $or: [{ nameKey: { $regex: safe(search) } }, { email: { $regex: safe(search) } }] };
      const list = (await U.find(find).sort({ createdAt: -1, _id: 1 }).skip(offset).limit(limit).toArray()).map(out);
      const counts = await H.aggregate([{ $match: { userId: { $in: list.map((u) => u.id) } } }, { $group: { _id: '$userId', n: { $sum: 1 } } }]).toArray();
      return list.map((u) => ({ ...u, heroes: counts.find((c) => c._id === u.id)?.n ?? 0 }));
    },
    seen: (id) => U.updateOne({ _id: id }, { $set: { seenAt: new Date() } }),
    setPassword: (id, passwordHash) => U.updateOne({ _id: id }, { $set: { passwordHash }, ...newLogins }),
    setRole: (id, role) => U.updateOne({ _id: id }, { $set: { role }, ...newLogins }),
    setMuted: (id, muted) => U.updateOne({ _id: id }, { $set: { muted } }),
    setBanned: (id, banned) => U.updateOne({ _id: id }, { $set: { banned }, ...newLogins }),
    async remove(id) { await H.deleteMany({ userId: id }); await T.deleteMany({ userId: id }); await C.deleteMany({ userId: id }); await U.deleteOne({ _id: id }); }, // no cascade here: we do it ourselves
    admins: () => U.countDocuments({ role: 'admin' }),
  };

  const heroes = {
    create: ({ userId, name, calling, look }) => unique(async () => {
      const h = { _id: randomUUID(), userId, name, nameKey: name.toLowerCase(), calling, look, level: 1, xp: 0, skillPoints: 0, ashes: 0, banked: 0, map: 'Village', depth: 1, health: 1, farmLevel: 1, played: 0, flag: '', createdAt: new Date(), savedAt: null, items: [], quests: [], skills: [], homes: [], save: '', saveBefore: '' };
      await H.insertOne(h);
      return out(h);
    }),
    ofUser: async (userId) => (await H.find({ userId }, { projection: LIGHT }).sort({ savedAt: -1, createdAt: -1 }).toArray()).map(out),
    async byId(id) { const h = out(await H.findOne({ _id: id }, { projection: LIGHT })); return h && (await withOwner([h]))[0]; },
    saveText: async (id) => (await H.findOne({ _id: id }, { projection: { save: 1 } }))?.save ?? '',
    async full(id) { const h = out(await H.findOne({ _id: id }, { projection: { save: 0, saveBefore: 0 } })); return h && (await withOwner([h]))[0]; },
    save: (id, s, text, flag, seconds) => H.updateOne({ _id: id }, [ // a pipeline can read the old value: saveBefore = the save until now
      { $set: { saveBefore: '$save', played: { $add: ['$played', seconds] }, savedAt: '$$NOW', ...(flag && { flag: { $literal: flag } }), ...Object.fromEntries(Object.entries({ ...s, save: text }).map(([k, v]) => [k, { $literal: v }])) } },
    ]),
    remove: (id) => H.deleteOne({ _id: id }),
    clearFlag: (id) => H.updateOne({ _id: id }, { $set: { flag: '' } }),
    async ladder(limit) {
      const banned = (await U.find({ banned: true }, { projection: { _id: 1 } }).toArray()).map((u) => u._id);
      return (await H.find({ flag: '', savedAt: { $ne: null }, userId: { $nin: banned } }, { projection: LIGHT }).sort({ level: -1, xp: -1, _id: 1 }).limit(limit).toArray()).map(out);
    },
    async list(search, limit, offset) {
      const owners = (await U.find({ nameKey: { $regex: safe(search) } }, { projection: { _id: 1 } }).toArray()).map((u) => u._id);
      return withOwner((await H.find({ $or: [{ nameKey: { $regex: safe(search) } }, { userId: { $in: owners } }] }, { projection: LIGHT }).sort({ flag: -1, savedAt: -1, _id: 1 }).skip(offset).limit(limit).toArray()).map(out));
    },
  };

  const tokens = {
    create: (hash, userId, expiresAt) => T.insertOne({ _id: hash, userId, expiresAt }),
    async find(hash) { const t = await T.findOne({ _id: hash, expiresAt: { $gt: new Date() } }); return t && users.byId(t.userId); },
    removeOf: (userId) => T.deleteMany({ userId }),
    clean: async () => {},
  };
  const lines = async (find, limit) => {
    const list = await C.find(find).sort({ _id: -1 }).limit(limit).toArray();
    const names = new Map((await U.find({ _id: { $in: list.map((l) => l.userId) } }, { projection: { name: 1 } }).toArray()).map((u) => [u._id, u.name]));
    return list.reverse().map(({ _id, ...l }) => ({ id: _id, ...l, account: names.get(l.userId) }));
  };
  const chat = {
    async add(userId, name, place, text) { // MongoDB has no counting ids: one small document counts for us
      const { n } = await N.findOneAndUpdate({ _id: 'chat' }, { $inc: { n: 1 } }, { upsert: true, returnDocument: 'after' });
      await C.insertOne({ _id: n, at: new Date(), userId, name, place, text });
      return { id: n };
    },
    latest: (limit) => lines({}, limit),
    byId: async (id) => (await lines({ _id: id }, 1))[0],
    remove: (id) => C.deleteOne({ _id: id }),
    clean: (days) => C.deleteMany({ at: { $lt: new Date(Date.now() - days * 864e5) } }),
  };
  const log = {
    add: (admin, action, target) => L.insertOne({ at: new Date(), admin, action, target }),
    list: (limit) => L.find({}, { projection: { _id: 0 } }).sort({ at: -1 }).limit(limit).toArray(),
  };

  return {
    type: 'mongo', users, heroes, tokens, chat, log,
    ping: () => db.command({ ping: 1 }),
    async numbers() {
      const [u, h, today, flagged, played] = await Promise.all([U.countDocuments(), H.countDocuments(), U.countDocuments({ seenAt: { $gt: new Date(Date.now() - 864e5) } }), H.countDocuments({ flag: { $ne: '' } }), H.aggregate([{ $group: { _id: null, n: { $sum: '$played' } } }]).toArray()]);
      return { users: u, heroes: h, today, flagged, played: played[0]?.n ?? 0 };
    },
    async sessionStore() {
      const m = await import('connect-mongo');
      return (m.MongoStore ?? m.default).create({ client, collectionName: 'web_sessions' });
    },
    wipe: () => Promise.all([U, H, T, C, L].map((c) => c.deleteMany({}))), // only the tests use this
    close: () => client.close(),
  };
}
