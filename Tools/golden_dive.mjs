// Genera casos de referencia de la barca, el buzo y el relieve con el código del prototipo, para que las pruebas
// de C# (BoatSim, DiverSim, Seabed) den los mismos números. Uso:
//   node Tools/golden_dive.mjs <ruta-al-prototipo> <archivo-de-salida>
// updateBoat, updateDiver, diveToggle y forcedAscent no se exportan desde main.js (es el bucle del juego, con DOM),
// así que se sacan del texto de main.js tal cual y se ejecutan con sustitutos para lo que es solo de la vista.
import fs from 'fs'; import path from 'path'; import { pathToFileURL } from 'url';
const mod = (...p) => import(pathToFileURL(path.resolve(...p)).href);
const [, , SRC = 'Reference/PrototipoWeb', OUT = 'Assets/_Pecio/Code/Tests/EditMode/Golden/golden_dive.json'] = process.argv;
globalThis.document = { querySelector: () => null, createElement: () => ({ getContext: () => null }) }; globalThis.addEventListener = () => {};
const THREE = await import(pathToFileURL(path.resolve(SRC, 'node_modules/three/build/three.module.js')).href);
const W = await mod(SRC, 'js/world.js');
const { waveJS } = await mod(SRC, 'js/fx.js');
const ST = await mod(SRC, 'js/state.js');

// ---------- funciones de main.js, copiadas del texto ----------
const mainSrc = fs.readFileSync(path.join(SRC, 'js/main.js'), 'utf8');
function extract(name) {
  const start = mainSrc.indexOf(`function ${name}(`); if (start < 0) throw new Error('No encuentro ' + name);
  let i = mainSrc.indexOf('{', start), depth = 0;
  for (; i < mainSrc.length; i++) { if (mainSrc[i] === '{') depth++; else if (mainSrc[i] === '}' && --depth === 0) break; }
  return mainSrc.slice(start, i + 1);
}
const FUNCS = ['camBasis', 'updateBoat', 'updateDiver', 'diveToggle', 'forcedAscent', 'updateCamera'];
const body = `
  let T = 0; const curZone = ''; const updateHUD = () => {};
  const vA = new THREE.Vector3(), vB = new THREE.Vector3();
  let baseY = -7, baseT = -7, baseClock = 0; const CEN = new THREE.Vector3(B.x, 0, B.z);
  ${FUNCS.map(extract).join('\n')}
  return { setT: (v) => { T = v; }, cam: () => ({ CEN, baseY, baseT }), ${FUNCS.join(', ')} };`;
// lo que updateCamera mueve y que es solo dibujo (agua, posproceso, paredes, zócalo, luces): acepta cualquier cosa
const any = new Proxy(function () {}, { get: (t, k) => (k === Symbol.toPrimitive ? () => 0 : any), apply: () => any, set: () => true });

function world({ cargoKg = 0, ups = {} } = {}) {
  // lo que la vista guarda en main.js; aquí, lo mínimo para que el código corra igual
  const S = ST.S; S.mode = 'play'; Object.assign(S.ups, { case: 0, hose: 0, air: 0, sonar: 0, sail: 0 }, ups); S.stats.dives = 0;
  const B = { x: W.START.x, z: W.START.z, ang: W.START.ang, v: 0, y: 0, roll: 0, pitch: 0, bump: 0, wake: 0, gust: 1, gustCd: 0, boost: 0, tired: false, spray: 0 };
  const D = { st: 'boat', x: 0, y: 0, z: 0, air: 45, walk: 0, last: [], vx: 0, vz: 0, bub: 0, bite: 0 };
  const camS = { cut: 0, deep: 1, dz: 1, az: Math.PI / 4, azT: Math.PI / 4, el: 0.74, elT: 0.74, zoom: 1, zoomT: 1, cen: false, photo: false };
  const cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 20, 260);
  const K = {}; let input = { x: 0, y: 0 };
  // casco: g (posición y rumbo) → body (cabeceo y balanceo) → davit, como en models.js
  const g = new THREE.Group(), hull = new THREE.Group(), davit = new THREE.Object3D(); g.add(hull); hull.add(davit);
  const top = (t) => 0.22 + 0.3 * t ** 3; davit.position.set(1.15, top(0.5) + 0.62, 0.05);
  const boat = { g, body: hull, davit, flagUpdate() {} };
  const dummy = () => ({ visible: false, position: new THREE.Vector3(), scale: { setScalar() {} }, material: { color: { set() {} } } });
  const diver = { g: new THREE.Group(), legs: [new THREE.Object3D(), new THREE.Object3D()] };
  const hose = { geometry: { dispose() {} }, visible: false };
  const events = [];
  const env = {
    THREE, B, D, S, K, camS, boat, diver, hose,
    axis: () => input, hAt: W.hAt, waveJS, upVal: ST.upVal, totalWeight: () => cargoKg,
    clamp: W.clamp, lerp: W.lerp, rnd: W.rnd, rr: W.rr, EDGE: W.EDGE,
    foam: { spawn() {} }, bubbles: { spawn() {} }, dRing: dummy(), dArrow: dummy(), anchorMesh: dummy(),
    A: { play: (s) => events.push('sfx:' + s), wind() {}, under() {} },
    TEL: { log: (e) => events.push('tel:' + e), diveSecs: () => 0 },
    toast: (m) => events.push('toast:' + m),
    WI: [], pickup: (it) => events.push('pickup:' + it.id), dig: null, Inv: { items: [] },
    spawnItem: () => {}, itemName: (it) => it.id,
    cam, aspect: 16 / 9, HALF: W.HALF, WIN: W.WIN, holeR: W.holeR, smooth: W.smooth, KEYOFF: new THREE.Vector3(-36, 64, 26),
    water: any, post: any, renderer: any, setClip: any, walls: any, plinth: any, trim: any, floor: any, floorU: any, plaque: any, key: any, rim: any, dust: any,
  };
  const names = Object.keys(env);
  const fns = new Function(...names, body)(...names.map((n) => env[n]));
  return { S, B, D, camS, cam, diver, fns, events, setInput: (x, y, shift = false) => { input = { x, y }; K.ShiftLeft = shift; } };
}

const r = (v) => +v.toPrecision(15);
const boatState = (B) => ({ x: r(B.x), z: r(B.z), ang: r(B.ang), v: r(B.v), y: r(B.y), roll: r(B.roll), pitch: r(B.pitch), bump: r(B.bump), gust: r(B.gust), gustCd: r(B.gustCd), boost: r(B.boost), tired: !!B.tired, goto: !!B.goto });
const camState = (w) => { const c = w.camS, k = w.fns.cam(); return { az: r(c.az), el: r(c.el), zoom: r(c.zoom), cut: r(c.cut), dz: r(c.dz), deep: r(c.deep), cenX: r(k.CEN.x), cenZ: r(k.CEN.z), baseY: r(k.baseY), baseT: r(k.baseT), px: r(w.cam.position.x), py: r(w.cam.position.y), pz: r(w.cam.position.z), half: r(w.cam.top) }; };
const diverState = (D, diver) => ({ st: D.st, x: r(D.x), y: r(D.y), z: r(D.z), air: r(D.air), walk: r(D.walk), yaw: r(diver.g.rotation.y), warned: !!D.warned, goto: !!D.goto });

// Un guion: tramos de [segundos, x, y, shift] o acciones ('dive', {goto}). dt fijo de 1/60, y algún tramo a 0,05.
function run(name, script, opts = {}) {
  const w = world(opts); const frames = []; let T = 0, f = 0;
  const step = (dt) => {
    T += dt; w.fns.setT(T); w.events.length = 0;
    w.fns.updateBoat(dt); w.fns.updateDiver(dt); w.fns.updateCamera(dt);
    f++;
    if (f % 10 === 0 || w.events.length) frames.push({ f, t: r(T), boat: boatState(w.B), diver: diverState(w.D, w.diver), camera: camState(w), events: [...w.events] });
  };
  const steps = [];
  for (const s of script) {
    if (s.dive) { w.events.length = 0; w.fns.diveToggle(); steps.push({ atFrame: f, action: 'dive', events: [...w.events], diver: diverState(w.D, w.diver) }); continue; }
    if (s.boatGoto) { w.B.goto = { ...s.boatGoto }; steps.push({ atFrame: f, action: 'boatGoto', ...s.boatGoto }); continue; }
    if (s.diverGoto) { const D = w.D; w.D.goto = { x: s.diverGoto.x, z: s.diverGoto.z, it: null, t: Math.hypot(s.diverGoto.x - D.x, s.diverGoto.z - D.z) / 1.6 + 1.5 }; steps.push({ atFrame: f, action: 'diverGoto', ...s.diverGoto }); continue; }
    if (s.camRotate) { w.camS.azT += s.camRotate * Math.PI / 2; steps.push({ atFrame: f, action: 'camRotate', dir: s.camRotate }); continue; }
    if (s.camView) { w.camS.cen = !w.camS.cen; w.camS.elT = w.camS.cen ? 1.45 : 0.74; steps.push({ atFrame: f, action: 'camView' }); continue; }
    if (s.camWheel) { w.camS.zoomT = W.clamp(w.camS.zoomT * (s.camWheel > 0 ? 0.9 : 1.1), 0.7, 1.9); steps.push({ atFrame: f, action: 'camWheel', deltaY: s.camWheel }); continue; }
    if (s.camAz !== undefined) { w.camS.az = w.camS.azT = s.camAz; steps.push({ atFrame: f, action: 'camAz', az: s.camAz }); continue; }
    if (s.teleport) { Object.assign(w.B, s.teleport); steps.push({ atFrame: f, action: 'teleport', ...s.teleport }); continue; }
    const [secs, x, y, shift = false, dt = 1 / 60] = s.hold;
    w.setInput(x, y, shift);
    steps.push({ atFrame: f, action: 'hold', secs, x, y, shift, dt });
    for (let n = Math.round(secs / dt); n > 0; n--) step(dt);
  }
  return { name, cargoKg: opts.cargoKg || 0, ups: opts.ups || {}, steps, frames };
}

const runs = [];
// barca
runs.push(run('arranque y crucero', [{ hold: [4, 0, 1] }, { hold: [3, 0.6, 1] }, { hold: [2, 0, -1] }, { hold: [2, 0, 0] }]));
runs.push(run('ráfaga hasta agotarla', [{ hold: [6, 0, 1, true] }, { hold: [3, 0, 1, false] }, { hold: [4, -0.3, 1, true, 0.05] }]));
runs.push(run('cargada y con velas', [{ hold: [5, 0.2, 1] }], { cargoKg: 9, ups: { sail: 2 } }));
runs.push(run('muy cargada', [{ hold: [5, 0, 1] }], { cargoKg: 30 }));
runs.push(run('marcha atrás', [{ hold: [3, 0, -1] }, { hold: [2, 1, -1] }]));
runs.push(run('encallar contra el puerto', [{ teleport: { ang: W.START.ang + Math.PI } }, { hold: [8, 0, 1, true] }, { hold: [2, 0, -1] }, { hold: [3, 0.5, 1] }]));
runs.push(run('destino tocado', [{ boatGoto: { x: -20, z: -14 } }, { hold: [10, 0, 0] }, { boatGoto: { x: -2, z: -30, fast: true } }, { hold: [6, 0, 0] }]));
runs.push(run('borde del mapa', [{ teleport: { x: 99, z: -20, ang: Math.PI / 2 } }, { hold: [4, 0, 1, true] }]));
// buzo
const deep = { teleport: { x: -36, z: -24, ang: 0, v: 0 } };
runs.push(run('bajar con la barca rápida', [{ hold: [3, 0, 1] }, { dive: true }]));
runs.push(run('bajar en poco fondo', [{ teleport: { x: 4.5, z: 2, ang: 0, v: 0 } }, { dive: true }]));
runs.push(run('bajar, caminar y subir', [deep, { hold: [0.5, 0, 0] }, { dive: true }, { hold: [3, 0, 0] }, { hold: [3, 0, 1] }, { hold: [2, 1, 0.5] }, { camAz: 2.1 }, { hold: [2, 0, 1] }, { dive: true }, { hold: [4, 0, 0] }]));
runs.push(run('manguera corta', [deep, { hold: [0.5, 0, 0] }, { dive: true }, { hold: [2.5, 0, 0] }, { hold: [8, 0, 1] }, { hold: [4, 1, 0] }]));
runs.push(run('manguera larga y bomba', [deep, { hold: [0.5, 0, 0] }, { dive: true }, { hold: [2.5, 0, 0] }, { hold: [8, 0, 1] }], { ups: { hose: 2, air: 1 }, cargoKg: 6 }));
runs.push(run('sin aire', [deep, { hold: [0.5, 0, 0] }, { dive: true }, { hold: [3, 0, 0] }, { hold: [40, 0.3, 1, false, 0.05] }, { hold: [8, 0, 0] }]));
runs.push(run('Pozo Azul, hondo', [{ teleport: { x: 78, z: 2, ang: 0, v: 0 } }, { hold: [0.5, 0, 0] }, { dive: true }, { hold: [14, 0, 0] }, { hold: [30, 0, 0, false, 0.05] }]));
// cámara
runs.push(run('cámara: girar, carta y zoom', [{ hold: [2, 0, 1] }, { camRotate: 1 }, { hold: [2, 0.4, 1, true] }, { camView: true }, { hold: [2, 0, 1] }, { camWheel: -1 }, { camWheel: -1 }, { hold: [1.5, 0, 0] }, { camView: true }, { camRotate: -1 }, { camRotate: -1 }, { camWheel: 1 }, { hold: [2, 0, 0, false, 0.05] }]));
runs.push(run('cámara: recorrido largo y hondo', [{ boatGoto: { x: 60, z: 2, fast: true } }, { hold: [25, 0, 0, false, 0.05] }, { teleport: { x: 70, z: 8, ang: 1.2, v: 0 } }, { hold: [3, 0, 0] }]));
runs.push(run('destino del buzo', [deep, { hold: [0.5, 0, 0] }, { dive: true }, { hold: [2.5, 0, 0] }, { diverGoto: { x: -33, z: -22 } }, { hold: [4, 0, 0] }, { diverGoto: { x: -45, z: -24 } }, { hold: [8, 0, 0] }]));

// relieve y olas: puntos repartidos por todo el mapa y por los sitios especiales
const pts = [];
for (let i = -120; i <= 120; i += 7.3) for (let j = -120; j <= 120; j += 11.9) pts.push([i, j]);
for (const s of Object.values(W.SITES)) for (let k = 0; k < 12; k++) { const a = k * 0.52, d = k * 1.3; pts.push([s.x + Math.cos(a) * d, s.z + Math.sin(a) * d]); }
for (const I of W.ISLANDS) for (let k = 0; k < 8; k++) pts.push([I.x + I.r * 1.6 * Math.cos(k), I.z + I.r * 1.6 * Math.sin(k)]);
pts.push([W.START.x, W.START.z], [W.DOCK_PT.x, W.DOCK_PT.z], [130, -140], [-200, 5]);
const terrain = pts.map(([x, z]) => ({ x: r(x), z: r(z), height: r(W.height(x, z)), hAt: r(W.hAt(x, z)) }));
const waves = []; for (let k = 0; k < 40; k++) { const x = k * 3.7 - 70, z = 50 - k * 2.9, t = k * 1.37; waves.push({ x: r(x), z: r(z), t: r(t), h: r(waveJS(x, z, t)) }); }
const noise = []; for (let k = 0; k < 40; k++) { const x = k * 2.71 - 50, y = 33 - k * 1.93; noise.push({ x: r(x), y: r(y), hash: W.hash2(Math.floor(x), Math.floor(y)), vnoise: r(W.vnoise(x, y)), fbm: r(W.fbm(x, y)) }); }

// tesoros del fondo: la lista colocada a mano y la del Pozo Azul se leen del texto de main.js; validSpot, holeSpot y
// spawnCommon se ejecutan tal cual con un rnd nuevo (semilla 12345). spawnItem es casi todo dibujo: aquí solo hace lo
// que cambia el resultado, en su orden: validSpot, el giro (rnd) y la fase (rnd).
const lit = (re) => { const m = mainSrc.match(re); if (!m) throw new Error('No encuentro la lista ' + re); return m[1]; };
const handSrc = lit(/const TL = trenchLine;\s*(\[[\s\S]*?\])\.forEach/), holeSrc = lit(/\n(\[\['doblones', 0\.3[\s\S]*?\])\s*\.forEach/);
const hand = new Function('STATUE_HAND', 'TL', `return ${handSrc};`)(W.STATUE_HAND, W.trenchLine);
const hole = new Function(`return ${holeSrc};`)();
let seed = 12345; const rnd = () => { seed = (seed * 16807) % 2147483647; return (seed - 1) / 2147483646; }, rr = (a, b) => a + (b - a) * rnd();
const spawned = [];
const SP = new Function('hAt', 'EDGE', 'HOLE', 'HOLE_LEDGES', 'holeR', 'inTrench', 'rnd', 'rr', 'out', `
  ${extract('validSpot')}
  ${extract('holeSpot')}
  const COMMON = ${lit(/const COMMON = (\[[\s\S]*?\]);/)};
  function spawnItem(id, x, z, o = {}) { [x, z] = validSpot(x, z); const rot = rnd() * 6.28, ph = rnd() * 10; const it = { id, x, z, y: hAt(x, z), rot, ph, buried: !!o.buried, hidden: !!o.hidden, common: !!o.common }; out.push(it); return it; }
  ${extract('spawnCommon')}
  return { validSpot, holeSpot, spawnItem, spawnCommon };`)(W.hAt, W.EDGE, W.HOLE, W.HOLE_LEDGES, W.holeR, W.inTrench, rnd, rr, spawned);
for (const [id, x, z, o] of hand) { const it = SP.spawnItem(id, x, z, o); if (id === 'rubi') it.y = -7 + 0.3; }
for (const [id, a, l, o] of hole) { const [x, z] = SP.holeSpot(a, l); SP.spawnItem(id, x, z, o); }
SP.spawnItem('cofre', 18, W.trenchLine(18), { hidden: true, buried: true, s: 0.5 });
for (let i = 0; i < 28; i++) SP.spawnCommon();
const respawned = []; for (const [bx, bz] of [[-20, -14], [40, -30], [0, 0]]) { const n = spawned.length; SP.spawnCommon(bx, bz); respawned.push({ awayX: bx, awayZ: bz, made: spawned.length > n }); }
const probes = []; for (const [x, z] of [[10, 12], [0, 0], [4.5, 2], [101, 0], [-36, -34], [78, 2], [-60, 90], [30, -59]]) { const [vx, vz] = SP.validSpot(x, z); probes.push({ x, z, vx: r(vx), vz: r(vz) }); }
const treasures = {
  statueHand: { x: r(W.STATUE_HAND.x), z: r(W.STATUE_HAND.z) },
  hand: hand.map(([id, x, z, o = {}]) => ({ id, x: r(x), z: r(z), buried: !!o.buried, note: o.ex && o.ex.note !== undefined ? o.ex.note : -1 })),
  hole: hole.map(([id, a, l, o = {}]) => ({ id, angle: a, ledge: l, buried: !!o.buried })),
  spawned: spawned.map((s) => ({ id: s.id, x: r(s.x), y: r(s.y), z: r(s.z), rot: r(s.rot), ph: r(s.ph), buried: s.buried, hidden: s.hidden, common: s.common })),
  respawned, probes,
};

fs.mkdirSync(path.dirname(OUT), { recursive: true });
fs.writeFileSync(OUT, JSON.stringify({
  source: 'prototipo web Pecio · main.js (updateBoat, updateDiver, diveToggle), world.js, fx.js',
  start: { x: r(W.START.x), z: r(W.START.z), ang: r(W.START.ang) }, dock: { x: r(W.DOCK_PT.x), z: r(W.DOCK_PT.z) },
  upgrades: { sail: ST.UPG.sail.vals, hose: ST.UPG.hose.vals, air: ST.UPG.air.vals },
  noise, terrain, waves, runs, treasures,
}) + '\n');
console.log(OUT, terrain.length, 'puntos', runs.length, 'recorridos', runs.reduce((n, x) => n + x.frames.length, 0), 'fotogramas');
