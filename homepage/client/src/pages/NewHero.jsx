// Make a hero on the website. The same choices as in the game (Runtime/CreateHero.cs, HeroLook.cs); the server checks them again.
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import Field from '../components/Field.jsx';
import Form from '../components/Form.jsx';
import { api } from '../lib/api.js';
import { lookOf, OUTFITS } from '../lib/game.js';

const CLASSES = [
  { name: 'Pilgrim', weapon: 'rusted_sword', info: 'Sword and fire. Balanced.' },
  { name: 'Reaver', weapon: 'woodsman_hatchet', info: 'Axe and thorn step. Slow and wide.' },
  { name: 'Shade', weapon: 'thief_shiv', info: 'Dagger and shadow dash. Very fast, short reach.' },
  { name: 'Mason', weapon: 'iron_cudgel', info: 'Hammer and holy light. Heavy. Breaks the ground.' },
  { name: 'Lancer', weapon: 'hunting_spear', info: 'Spear and grave thorns. Long reach, narrow.' },
];
const BODIES = ['Man', 'Woman'];
const HAIR = ['Short', 'Parted', 'Long', 'Buns', 'Bald'];
const HAIR_COLOURS = ['Black', 'Brown', 'Red', 'Blond', 'Grey'];

export default function NewHero() {
  const [calling, setCalling] = useState('Pilgrim');
  const [outfit, setOutfit] = useState(0);
  const [body, setBody] = useState(0);
  const [hair, setHair] = useState(0);
  const [colour, setColour] = useState(1);
  const [file, setFile] = useState(null); // the save file of the offline game, when somebody brings one
  const navigate = useNavigate();
  const look = `${outfit},${body},${hair},${colour}`;

  async function bringSave(hero, text) {
    try {
      await api(`/heroes/${hero.id}/bring`, { method: 'POST', body: { text } });
    } catch (err) {
      // The file is not a save: the empty hero goes away again, so the name stays free.
      await api(`/heroes/${hero.id}`, { method: 'DELETE', body: { name: hero.name } }).catch(() => {});
      throw err;
    }
  }

  async function makeHero({ name }) {
    const saveText = file ? await file.text() : null;
    const { hero } = await api('/heroes', { method: 'POST', body: { name: name.trim(), calling, look } });
    if (saveText !== null) await bringSave(hero, saveText);
    navigate(`/heroes/${hero.id}`);
  }

  return (
    <>
      <h1>New hero</h1>
      <div className="make">
        <figure>
          <img src={lookOf(look).picture} alt={`${OUTFITS[outfit]}, ${BODIES[body].toLowerCase()}`} />
          <figcaption>{OUTFITS[outfit]}</figcaption>
        </figure>
        <Form button="Make this hero" send={makeHero}>
          {(errors) => (
            <>
              <Field label="Name" name="name" autoComplete="off" maxLength={16} error={errors.name} hint="3 to 16 letters. Nobody else can have it." />
              <fieldset>
                <legend>Class</legend>
                <div className="classes">
                  {CLASSES.map((c) => (
                    <label key={c.name} className="pick">
                      <input type="radio" name="calling" checked={calling === c.name} onChange={() => setCalling(c.name)} />
                      <img src={`/wiki/img/items/${c.weapon}.png`} alt="" />
                      <b>{c.name}</b>
                      <small>{c.info}</small>
                    </label>
                  ))}
                </div>
              </fieldset>
              <fieldset>
                <legend>Look</legend>
                <div className="looks">
                  <Choose label="Outfit" list={OUTFITS} value={outfit} onChange={setOutfit} />
                  <Choose label="Body" list={BODIES} value={body} onChange={setBody} />
                  <Choose label="Hair" list={HAIR} value={hair} onChange={setHair} />
                  <Choose label="Hair colour" list={HAIR_COLOURS} value={colour} onChange={setColour} />
                </div>
                <small className="soft">Hair shows in the game. The picture shows outfit and body.</small>
              </fieldset>
              <BringSave onFile={setFile} />
            </>
          )}
        </Form>
      </div>
    </>
  );
}

/** A list to choose from. The value is the place in the list: 0, 1, 2 ... */
function Choose({ label, list, value, onChange }) {
  return (
    <label>
      {label}
      <select value={value} onChange={(event) => onChange(Number(event.target.value))}>
        {list.map((text, i) => <option key={text} value={i}>{text}</option>)}
      </select>
    </label>
  );
}

function BringSave({ onFile }) {
  return (
    <details className="old">
      <summary>Bring your hero from the game without a server</summary>
      <p>Choose the file <code>save.txt</code>. Paste this into the address line of the Windows Explorer to find it:</p>
      <p><code>%USERPROFILE%\AppData\LocalLow\CodTanium\The Last Candle</code></p>
      <input type="file" accept=".txt,.bak" aria-label="Save file" onChange={(event) => onFile(event.target.files[0] ?? null)} />
      <p className="soft">Level, gear, quests, homes and look come along; class and name are the ones from this page. The file on your PC stays as it is. An admin looks at the hero before it stands in the hall of heroes.</p>
    </details>
  );
}
