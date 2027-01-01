// Book ch. 22 (Using Databases in Modules)
// THE SWITCH between the two databases. Both files export the same functions, so no other file knows which one runs.
//   DB_TYPE=postgres -> db/postgres.js      DB_TYPE=mongo -> db/mongo.js
import config from '../config.js';

export async function openDb() {
  const { open } = config.dbType === 'mongo' ? await import('./mongo.js') : await import('./postgres.js');
  for (let i = 1; ; i++) {
    try {
      return await open();
    } catch (err) {
      if (i >= 20) throw err; // the database container may need some seconds at the first start
      console.log(`Waiting for ${config.dbType} (${i}): ${err.code ?? err.name}`);
      await new Promise((ok) => setTimeout(ok, 1500));
    }
  }
}

/** Both databases say "this name is taken" in their own way. This is the one way the rest of the code sees. */
export class Taken extends Error {
  constructor(field) {
    super(`This ${field} is taken`);
    this.status = 409;
    this.expose = true;
    this.fields = { [field]: `This ${field} is taken` };
  }
}
