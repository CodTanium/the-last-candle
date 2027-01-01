// Book ch. 22 (Using Databases in Modules)
// Opens the PostgreSQL database. At the first start the database container may need some seconds, so we try again.
import { open } from './postgres.js';

const TRIES = 20;
const WAIT = 1500; // milliseconds

export async function openDb() {
  for (let i = 1; ; i++) {
    try {
      return await open();
    } catch (err) {
      if (i >= TRIES) throw err;
      console.log(`Waiting for the database (${i}): ${err.code ?? err.name}`);
      await new Promise((resolve) => setTimeout(resolve, WAIT));
    }
  }
}
