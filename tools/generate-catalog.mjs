// Takes the cockpit's catalog, starter layout and German texts from the FGWT website source.
// node tools/generate-catalog.mjs <source of the FGWT website> <output folder>
import fs from 'node:fs'; import os from 'node:os'; import path from 'node:path'; import { pathToFileURL } from 'node:url';
const [, , site, out] = process.argv;
const deck = path.join(site, 'backend/src/shared/deck');
const protocol = fs.readFileSync(path.join(deck, 'protocol.ts'), 'utf8');
const part = (name) => { const from = protocol.indexOf(`export const ${name}`); return protocol.slice(from, protocol.indexOf(']);', from) + 3); };
const catalog = fs.readFileSync(path.join(deck, 'catalog.ts'), 'utf8').replace(/^import .*$/m, '');
const folder = fs.mkdtempSync(path.join(os.tmpdir(), 'deck-'));
const file = path.join(folder, 'catalog.mts');
fs.writeFileSync(file, `type DeckCell = any; type DeckLayout = any;\n${part('DECK_KEYS')}\n${part('BLOCKED_ACTIONS')}\n${catalog}`);
const { deckCatalog, starterLayout } = await import(pathToFileURL(file).href);
fs.rmSync(folder, { recursive: true });
const texts = JSON.parse(fs.readFileSync(path.join(site, 'frontend/src/i18n/locales/de.json'), 'utf8')).deck;
fs.writeFileSync(path.join(out, 'catalog.json'), JSON.stringify({ ...deckCatalog(), starter: starterLayout() }, null, 1));
fs.writeFileSync(path.join(out, 'texts.json'), JSON.stringify(texts, null, 1));
const c = deckCatalog(); console.log('keys', c.keys.length, 'values', c.values.length, 'actions', c.actions.length, 'blocked', c.blockedActions.length, 'pages', starterLayout().pages.length, 'texts', Object.keys(texts).length);
