// Genera casos de referencia con la lógica del prototipo (items.js) para que las pruebas de C# den
// exactamente los mismos números. Uso: node Tools/golden_cases.mjs <ruta-al-prototipo> <archivo-de-salida>
import fs from 'fs'; import path from 'path'; import { pathToFileURL } from 'url';
const mod = (...p) => import(pathToFileURL(path.resolve(...p)).href); // funciona en Windows y con rutas relativas
const [, , SRC = 'Reference/PrototipoWeb', OUT = 'Assets/_Pecio/Code/Tests/EditMode/Golden/golden_case.json'] = process.argv;
globalThis.document = { querySelector: () => null }; globalThis.addEventListener = () => {};
const I = await mod(SRC, 'js/items.js');
const { S } = await mod(SRC, 'js/state.js');

const CAT = { oro: 'GoldSilver', gemas: 'GemsPearls', arte: 'ArtAntiques', basura: 'Junk' };
const spec = (id, ex = {}) => ({ id, count: ex.count || 0, gems: ex.g || [], parts: ex.parts || [] });
const mk = (s) => I.makeItem(s.id, { ...(s.count ? { count: s.count } : {}), ...(s.gems.length ? { g: s.gems } : {}), ...(s.parts.length ? { parts: s.parts } : {}) });

// piezas con todos los estados interesantes
const specs = Object.keys(I.DEFS).filter((k) => !I.DEFS[k].partial).map((k) => spec(k));
specs.push(spec('doblones', { count: 3 }), spec('doblones', { count: 5 }),
  spec('corona', { g: ['rubi'] }), spec('corona', { g: ['rubi', 'zafiro'] }), spec('corona', { g: ['rubi', 'zafiro', 'esmeralda'] }),
  spec('idolo', { g: ['perla'] }), spec('idolo', { g: ['perla', 'perla'] }), spec('idolo', { g: ['perla', 'perla_negra'] }), spec('idolo', { g: ['perla_negra', 'perla_negra'] }),
  spec('anfora_inc', { parts: ['anfora_cuello', 'anfora_asa'] }), spec('anfora_inc', { parts: ['anfora_cuerpo', 'anfora_asa'] }), spec('carta_inc', { parts: ['carta_a', 'carta_c'] }));

const values = specs.map((s) => { const it = mk(s); return { item: s, value: I.valueOf(it), weightKg: +I.weightOf(it).toFixed(4), name: I.itemName(it) }; });

const prices = [];
for (const demand of ['oro', 'gemas', 'arte']) for (const orders of [[], ['corona', 'gema', 'pila'], ['negra', 'idolo', 'anfora'], ['plata', 'brujula', 'caliz']]) {
  S.demand = demand; S.orders = orders;
  for (const s of specs) { const p = I.priceOf(mk(s)); prices.push({ item: s, demand: CAT[demand], orders, price: p.price, order: p.order ? p.order.k : null, demandApplied: p.demand }); }
}

const KIND = { stack: 'Stack', intoA: 'SocketIntoHeld', intoB: 'SocketIntoTarget', set: 'Set', null: 'None' };
const pairs = ['doblones', 'rubi', 'perla', 'perla_negra', 'corona', 'idolo', 'anfora_cuello', 'anfora_asa', 'anfora_cuerpo', 'carta_a', 'carta_b', 'brujula'].map((k) => spec(k));
pairs.push(spec('doblones', { count: 5 }), spec('anfora_inc', { parts: ['anfora_cuello', 'anfora_asa'] }), spec('carta_inc', { parts: ['carta_a', 'carta_b'] }));
const combos = [];
for (const a of pairs) for (const b of pairs) combos.push({ held: a, target: b, kind: KIND[I.combo(mk(a), mk(b))] });

// autocolocación: las mismas piezas en el mismo orden, en maletines de distinto tamaño
const placement = [];
for (const [cols, rows] of [[6, 5], [8, 6]]) {
  I.Inv.cols = cols; I.Inv.rows = rows; I.Inv.items = [];
  const seq = ['cofre', 'corona', 'lingote', 'idolo', 'concrecion', 'carta', 'anfora_cuerpo', 'caliz', 'bota', 'mascara', 'doblones', 'rubi', 'perla'];
  const out = [];
  for (const id of seq) { const it = I.makeItem(id); const ok = I.autoPlace(it); out.push({ id, placed: ok, x: ok ? it.x : -1, y: ok ? it.y : -1, rotated: ok ? !!it.r : false }); }
  placement.push({ cols, rows, sequence: out });
}

fs.mkdirSync(path.dirname(OUT), { recursive: true });
fs.writeFileSync(OUT, JSON.stringify({ source: 'prototipo web Pecio · items.js', values, prices, combos, placement }, null, 1) + '\n');
console.log(OUT, values.length, 'valores', prices.length, 'precios', combos.length, 'combinaciones', placement.length, 'maletines');
