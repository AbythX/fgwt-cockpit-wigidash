// Takes the names, types and states of the telemetry's fields from StarDeck's schema (cig-oss/sc-stardeck-plugin,
// crates/sc-telemetry-proto/proto/sc/game/telemetry/v1). Named as the Companion app names them: telemetry.<path>;
// a list has its count at its own path and its entries below, from 0 on.
// node tools/generate-frame.mjs <folder with api.proto and types.proto> <frame.json>
import fs from 'node:fs'; import path from 'node:path';
const [, , source, out] = process.argv;
const text = ['types.proto', 'api.proto'].map((file) => fs.readFileSync(path.join(source, file), 'utf8')).join('\n').replace(/\/\*[\s\S]*?\*\/|\/\/.*$/gm, '');
const messages = new Map(), enums = new Map(), open = [];
for (const [, kind, name, field, state, close] of text.matchAll(/\b(message|enum|oneof|service)\s+(\w+)\s*\{|((?:optional\s+|repeated\s+)?[\w.]+\s+\w+\s*=\s*\d+)[^;{}]*;|(\w+)\s*=\s*\d+\s*;|(\})/g)) {
  const top = open[open.length - 1];
  if (kind) {
    const block = { kind, name, items: kind === 'oneof' ? top.items : [] };
    if (kind === 'message') messages.set(name, block.items);
    if (kind === 'enum') enums.set(name, block.items);
    open.push(block);
  } else if (close) open.pop();
  else if (field && (top?.kind === 'message' || top?.kind === 'oneof')) {
    const [, label, type, id] = /^(?:(optional|repeated)\s+)?([\w.]+)\s+(\w+)/.exec(field);
    top.items.push({ isList: label === 'repeated', type: type.split('.').pop(), name: id });
  } else if (state && top?.kind === 'enum') top.items.push(state);
}
const values = [];
const add = (name, field) => {
  if (field.isList) { values.push({ name, type: 'number' }); name += '.0'; }
  if (messages.has(field.type)) messages.get(field.type).forEach((inner) => add(`${name}.${inner.name}`, inner));
  else if (enums.has(field.type)) values.push({ name, type: 'state', states: enums.get(field.type) });
  else if (field.type === 'bool') values.push({ name, type: 'boolean' });
  else if (field.type === 'string') values.push({ name, type: 'text' });
  else if (/^(float|double|u?int(32|64))$/.test(field.type)) values.push({ name, type: 'number' });
  else throw new Error(`unknown type ${field.type} of ${name}`);
};
// The Companion's frame has neither: a header only counts frames, events are over when they arrive.
messages.get('TelemetryStreamResponse').filter((part) => !['header', 'events'].includes(part.name)).forEach((part) => add(`telemetry.${part.name}`, part));
fs.writeFileSync(out, JSON.stringify({ values }, null, 1));
console.log(values.length, 'values', values.filter((value) => value.type === 'state').length, 'with states');
