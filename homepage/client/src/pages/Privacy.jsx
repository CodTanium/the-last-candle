// What this website keeps about people, in plain words. When something changes on the server (schema.sql), change it here too.
import { Link } from 'react-router-dom';

export default function Privacy() {
  return (
    <>
      <h1>Privacy</h1>
      <p>The Last Candle is a free hobby game. We keep only what the game needs, and we never sell it or use it for advertising.</p>
      <section className="panel"><h2>What we keep</h2>
        <ul>
          <li><b>Your account:</b> name, email address, the day you made it and the last time you were here. Your password is stored only as a scrambled value that cannot be turned back.</li>
          <li><b>Your heroes:</b> everything in their save, such as level, gear and quests. Name and level of a hero can stand in the Hall of heroes.</li>
          <li><b>Chat:</b> what you write in the game, for 30 days. Everybody who plays online can read it.</li>
          <li><b>Your network address:</b> only for a short time in the memory of the server, to stop floods and guessed passwords.</li>
        </ul>
      </section>
      <section className="panel"><h2>One cookie</h2><p>It keeps you logged in for 7 days. There are no cookies for advertising or for following you.</p></section>
      <section className="panel"><h2>Where it is</h2><p>The server and the database stand with the company that hosts this website. It handles the data only to run the website, and it can keep technical records of visits for a short time.</p></section>
      <section className="panel"><h2>Your choice</h2><p>You see your data under <Link to="/heroes">My heroes</Link> and <Link to="/account">Account</Link>. There you can also delete your account: the email address, the heroes and the chat lines go at once. In backups they disappear when the backup is replaced.</p></section>
    </>
  );
}
