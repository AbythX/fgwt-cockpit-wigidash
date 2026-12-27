// Takes the names of the game's actions from StarDeck's list (cig-oss/sc-stardeck-plugin, actions.toml).
// node tools/generate-actions.mjs <actions.toml> <actions.json>
import fs from 'node:fs';
const [, , source, out] = process.argv;
const actions = fs.readFileSync(source, 'utf8').split('[[action]]').slice(1).map((part) => {
  const field = (name) => new RegExp(`^${name}\\s*=\\s*"?([^"\\r\\n]+)"?`, 'm').exec(part)?.[1];
  return { name: field('name'), category: field('category'), holdable: field('holdable') === 'true' };
});
if (actions.some((a) => !a.name || !a.category)) throw new Error('unreadable entry');
fs.writeFileSync(out, JSON.stringify({ actions }, null, 1));
console.log(actions.length, 'actions,', actions.filter((a) => a.holdable).length, 'holdable');
