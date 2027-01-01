// Make a hero on the website. The same choices as in the game (Runtime/CreateHero.cs, HeroLook.cs); the server checks them again.
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import Field from '../components/Field.jsx';
import Form from '../components/Form.jsx';
import { api } from '../lib/api.js';
import { lookOf, OUTFITS } from '../lib/game.js';

const CLASSES = [
  ['Pilgrim', 'rusted_sword', 'Sword and fire. Balanced.'],
  ['Reaver', 'woodsman_hatchet', 'Axe and thorn step. Slow and wide.'],
  ['Shade', 'thief_shiv', 'Dagger and shadow dash. Very fast, short reach.'],
  ['Mason', 'iron_cudgel', 'Hammer and holy light. Heavy. Breaks the ground.'],
  ['Lancer', 'hunting_spear', 'Spear and grave thorns. Long reach, narrow.'],
];
const HAIR = ['Short', 'Parted', 'Long', 'Buns', 'Bald'], TONES = ['Black', 'Brown', 'Red', 'Blond', 'Grey'];

export default function NewHero() {
  const [calling, setCalling] = useState('Pilgrim'), [wear, setWear] = useState(0), [woman, setWoman] = useState(0), [hair, setHair] = useState(0), [tone, setTone] = useState(1), [file, setFile] = useState(null), go = useNavigate();
  const look = `${wear},${woman},${hair},${tone}`, picture = lookOf(look).picture;

  async function send({ name }) {
    const text = file ? await file.text() : null;
    const { hero } = await api('/heroes', { method: 'POST', body: { name: name.trim(), calling, look } });
    if (text !== null) {
      // The hero exists already. When the file is not a save, the empty hero goes away again, so the name stays free.
      try { await api(`/heroes/${hero.id}/bring`, { method: 'POST', body: { text } }); } catch (err) { await api(`/heroes/${hero.id}`, { method: 'DELETE', body: { name: hero.name } }).catch(() => {}); throw err; }
    }
    go(`/heroes/${hero.id}`);
  }

  return (
    <>
      <h1>New hero</h1>
      <div className="make">
        <figure><img src={picture} alt={`${OUTFITS[wear]}, ${woman ? 'woman' : 'man'}`} /><figcaption>{OUTFITS[wear]}</figcaption></figure>
        <Form button="Make this hero" send={send}>
          {(bad) => <>
            <Field label="Name" name="name" autoComplete="off" maxLength={16} error={bad.name} hint="3 to 16 letters. Nobody else can have it." />
            <fieldset><legend>Class</legend><div className="classes">
              {CLASSES.map(([name, pic, info]) => <label key={name} className="pick"><input type="radio" name="calling" checked={calling === name} onChange={() => setCalling(name)} /><img src={`/wiki/img/items/${pic}.png`} alt="" /><b>{name}</b><small>{info}</small></label>)}
            </div></fieldset>
            <fieldset><legend>Look</legend><div className="looks">
              <Choose label="Outfit" list={OUTFITS} value={wear} set={setWear} />
              <Choose label="Body" list={['Man', 'Woman']} value={woman} set={setWoman} />
              <Choose label="Hair" list={HAIR} value={hair} set={setHair} />
              <Choose label="Hair colour" list={TONES} value={tone} set={setTone} />
            </div><small className="soft">Hair shows in the game. The picture shows outfit and body.</small></fieldset>
            <details className="old"><summary>Bring your hero from the game without a server</summary>
              <p>Choose the file <code>save.txt</code>. Paste this into the address line of the Windows Explorer to find it:</p>
              <p><code>%USERPROFILE%\AppData\LocalLow\CodTanium\The Last Candle</code></p>
              <input type="file" accept=".txt,.bak" aria-label="Save file" onChange={(e) => setFile(e.target.files[0] ?? null)} />
              <p className="soft">Level, gear, quests, homes and look come along; class and name are the ones from this page. The file on your PC stays as it is. An admin looks at the hero before it stands in the hall of heroes.</p>
            </details>
          </>}
        </Form>
      </div>
    </>
  );
}

const Choose = ({ label, list, value, set }) => <label>{label}<select value={value} onChange={(e) => set(Number(e.target.value))}>{list.map((t, i) => <option key={t} value={i}>{t}</option>)}</select></label>;
