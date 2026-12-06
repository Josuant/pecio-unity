// Exporta los datos del prototipo web (three.js) a JSON para importarlos en Unity.
// Uso: node tools/export_prototype.mjs <ruta-al-prototipo> <carpeta-de-salida>
import fs from 'fs'; import path from 'path'; import { pathToFileURL } from 'url';
const mod = (...p) => import(pathToFileURL(path.resolve(...p)).href); // funciona en Windows y con rutas relativas
const [, , SRC = 'Reference/PrototipoWeb', OUT = 'Assets/_Pecio/Data/Json'] = process.argv;
globalThis.document = { querySelector: () => null }; globalThis.addEventListener = () => {};
const items = await mod(SRC, 'js/items.js');
const state = await mod(SRC, 'js/state.js');
const world = await mod(SRC, 'js/world.js');
const mainSrc = fs.readFileSync(path.join(SRC, 'js/main.js'), 'utf8');
const itemsSrc = fs.readFileSync(path.join(SRC, 'js/items.js'), 'utf8');
fs.mkdirSync(OUT, { recursive: true });
const write = (name, data) => { fs.writeFileSync(path.join(OUT, name), JSON.stringify(data, null, 2) + '\n'); console.log('  ' + name); };
const meta = { source: 'prototipo web Pecio (three.js)', exported: new Date().toISOString().slice(0, 10), units: { distance: 'm (1 unidad = 1 m)', time: 's', money: 'doblones', weight: 'kg' } };

// ---------- tesoros ----------
const CAT = { oro: 'GoldSilver', gemas: 'GemsPearls', arte: 'ArtAntiques', basura: 'Junk' };
write('items.json', { meta, items: Object.entries(items.DEFS).map(([id, d]) => ({
  id, name: d.n, description: d.d, gridW: d.w, gridH: d.h, baseValue: d.v, weightKg: d.kg, category: CAT[d.cat],
  sockets: d.sockets || [], maxSockets: d.max || 0, set: d.set || null, isPartial: !!d.partial,
  stackMax: id === 'doblones' ? 5 : 1, valuePerUnit: id === 'doblones' ? 60 : null,
})) });

// ---------- recetas: engastes, conjuntos, pilas (reglas de valueOf/combo) ----------
write('recipes.json', { meta, sockets: [
  { host: 'corona', accepts: ['rubi', 'zafiro', 'esmeralda'], max: 3, gemValueMultiplier: 1.5, uniqueGems: true, fullBonus: { when: 'all 3 sockets filled', multiplier: 1.6, requireIdentical: false }, fullName: 'Corona del Rey Ahogado, restaurada' },
  { host: 'idolo', accepts: ['perla', 'perla_negra'], max: 2, gemValueMultiplier: 1.8, uniqueGems: false, fullBonus: { when: '2 identical pearls', multiplier: 1.5, requireIdentical: true }, fullName: 'Ídolo de jade despierto' },
], sets: Object.entries(items.SETS).map(([k, s]) => ({ id: k, parts: s.parts, partialItem: s.inc, resultItem: s.full, partialValueMultiplier: 1.15 })),
  stacks: [{ item: 'doblones', max: 5 }],
  cleaning: { item: 'concrecion', cost: 40 }, socketedGemWeightKg: 0.1 });

// ---------- Lonja: encargos, demanda, mejoras ----------
const ORD = [...itemsSrc.matchAll(/\{ k: '(\w+)', n: '([^']+)', who: '([^']+)', m: ([\d.]+), t: \(i\) => ([^}]+)\}/g)]
  .map((m) => {
    const src = m[5].trim(), ids = [...src.matchAll(/'(\w+)'/g)].map((x) => x[1]);
    const gems = src.match(/g\.length >= (\d+)/), count = src.match(/count >= (\d+)/);
    // regla estructurada para C#; ruleJs queda como referencia del prototipo
    return { id: m[1], name: m[2], client: m[3], priceMultiplier: +m[4], match: { itemIds: ids, minGems: gems ? +gems[1] : 0, minCount: count ? +count[1] : 0 }, ruleJs: src };
  });
write('market.json', { meta, dailyDemand: { categories: ['GoldSilver', 'GemsPearls', 'ArtAntiques'], multiplier: 1.3, changes: 'each new day' },
  ordersPerDay: 3, orders: ORD, startGold: state.S.gold, debt: state.S.debt });
write('upgrades.json', { meta, upgrades: Object.entries(state.UPG).map(([id, u]) => ({ id, name: u.n, description: u.d, levels: u.vals, costs: u.cost })) });

// ---------- botín aleatorio ----------
const common = JSON.parse(mainSrc.match(/const COMMON = (\[.*\]);/)[1].replace(/'/g, '"'));
write('loot.json', { meta,
  seabedCommon: { weights: common.map(([id, w]) => ({ id, weight: w })), buriedChance: 0.4, depthRange: [-9.5, -1.4], respawnSeconds: 35, maxAlive: 28 },
  concretionCleaning: [ { id: 'doblones', count: 3, p: 0.30 }, { id: 'perla', p: 0.18 }, { id: 'rubi|zafiro|esmeralda', p: 0.15 }, { id: 'brujula', p: 0.10 }, { id: 'caliz', p: 0.10 }, { id: 'perla_negra', p: 0.07 }, { id: 'bota', p: 0.10 } ],
  driftBottles: { alive: 3, spawnDistance: [30, 75], driftSpeed: 0.35, pickupRadius: 2.6, mapChance: 0.72,
    mapTreasures: JSON.parse(mainSrc.match(/const TREAS = (\[.*?\]);/)[1].replace(/'/g, '"')), mapDistance: [14, 45], buriedChance: 0.6, goldRange: [40, 120] } });

// ---------- equilibrio (constantes repartidas por main.js) ----------
write('balance.json', { meta,
  boat: { maxSpeed: 5.4, accel: 3.2, brake: 4.5, drag: 0.65, reverseMax: -1.8, loadFullKg: 14, loadSpeedPenalty: 0.28, groundedDepth: -0.55 },
  gust: { speedMultiplier: 1.85, accelMultiplier: 2.4, drainSeconds: 3.4, rechargeSeconds: 5.5, rechargeDelay: 0.9, reenableAt: 0.35 },
  diver: { walkSpeed: 2.3, loadSpeedPenalty: 0.25, descentSpeed: 3.2, ascentSpeed: 3.6, digSeconds: 1.1, pickupRadius: 0.9 },
  air: { baseSeconds: 45, drainPerSecond: '1 + depth/14', lowWarning: 0.30, alarm: 0.25, outOfAir: 'forced ascent, lose last item picked up' },
  hazards: { serpentBiteAirLoss: 0.35, serpentCooldown: 7 },
  sonar: { cooldown: 6 },
  dayNight: { dayLengthSeconds: 420, startClock: state.S.clock, nightBefore: 0.22, nightAfter: 0.86 },
  inventory: { startGrid: state.UPG.case.vals[0] },
  camera: { blockSize: world.WIN, edge: world.EDGE, diveZoom: 1.4, deepZoomFrom: 14, sprintZoomOut: 0.09 } });

// ---------- mundo: lugares, islas, pozo, colocación a mano ----------
write('world.json', { meta, mapSize: world.WH * 2, edge: world.EDGE, sites: Object.entries(world.SITES).map(([id, s]) => ({ id, ...s })),
  islands: world.ISLANDS, blueHoleLedges: world.HOLE_LEDGES.map(([r, y]) => ({ radius: r, depth: y })), port: world.PORT, dock: world.DOCK_PT });
const block = mainSrc.slice(mainSrc.indexOf('const TL = trenchLine;'), mainSrc.indexOf('].forEach(([id, x, z, o])'));
const ev = (e) => +Function('TL', 'STATUE_HAND', `return (${e});`)(world.trenchLine, world.STATUE_HAND).toFixed(2);
const placed = [...block.matchAll(/\['(\w+)', ([^,\]]+), ([^,\]]+?)(?:, (\{[^\]]*\}))?\]/g)].map((m) => ({ id: m[1], x: ev(m[2]), z: ev(m[3]), buried: /buried: true/.test(m[4] || ''), note: (m[4] || '').match(/note: (\d)/)?.[1] ?? null }));
const hole = [...mainSrc.matchAll(/\['(\w+)', ([\d.]+), (\d)(, \{ buried: true \})?\]/g)].map((m) => ({ id: m[1], angle: +m[2], ledge: +m[3], depth: world.HOLE_LEDGES[+m[3]][1], buried: !!m[4] }));
write('placements.json', { meta, note: 'x/z en metros, origen en el centro del mapa; blueHole: ángulo en radianes desde el centro del pozo y repisa (0 = fondo)', handPlaced: placed, blueHole: hole });

// ---------- textos ----------
const bn = JSON.parse(mainSrc.match(/const BNOTES = (\[.*?\]);/)[1].replace(/'/g, '"'));
write('texts.json', { meta, loreNotes: items.NOTES, bottleNotes: bn });
