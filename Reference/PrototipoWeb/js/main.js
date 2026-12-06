// Pecio — bucle principal: vitrina viajera, navegación, buceo, criaturas, ciclo de luz, interfaz
import * as THREE from 'three';
import { U, DEEP_BASE, setClip, waveJS, uw, Post, waterSurface, makeEnv, clipPlanes } from './fx.js';
import { HOLE, HOLE_LEDGES, holeR, WIN, HALF, BASE, EDGE, clamp, lerp, smooth, hAt, SITES, ISLANDS, trenchLine, inTrench, buildTerrain, heightTexture, Walls, buildScatter, buildDecor, DOCK_PT, START, STATUE_HAND, rnd, rr, PORT } from './world.js';
import { buildBoat, buildDiver, itemModel, IconMaker, glintTexture, buildKoi, Serpent, Fishes, Birds, Pool } from './models.js';
import { combo, valueOf, DEFS, Inv, makeItem, openCase, closeCase, initCase, totalWeight, itemName, renderLog, resizeInv, newDay, autoPlace } from './items.js';
import { S, bus, upVal, fmt } from './state.js';
import * as TEL from './telemetry.js';
import { A } from './audio.js';
import { initChart, reveal, drawChart, drawFull, fullToWorld } from './chart.js';

const $ = (s) => document.querySelector(s);
const setLoad = (t) => { const l = $('#loadTxt'); if (l) l.textContent = t; };

// ---------- render ----------
const canvas = $('#c');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: false, powerPreference: 'high-performance' });
renderer.setPixelRatio(Math.min(devicePixelRatio, 1.75));
renderer.shadowMap.enabled = true; renderer.shadowMap.type = THREE.PCFSoftShadowMap; renderer.localClippingEnabled = true;
const scene = new THREE.Scene();
const env = makeEnv(renderer); scene.environment = env;
const cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 20, 260);
const post = new Post(renderer);
let aspect = 1;
function resize() { const w = innerWidth, h = innerHeight; renderer.setSize(w, h, false); const pr = renderer.getPixelRatio(); post.setSize(Math.floor(w * pr), Math.floor(h * pr)); aspect = w / h; }
addEventListener('resize', resize); resize();

// ---------- luz de estudio ----------
const hemi = new THREE.HemisphereLight('#d6ecff', '#6b5a48', 0.5); scene.add(hemi);
const key = new THREE.DirectionalLight('#fff1dc', 4);
key.castShadow = true; key.shadow.mapSize.set(2048, 2048); key.shadow.bias = -0.0006; key.shadow.normalBias = 0.03;
Object.assign(key.shadow.camera, { left: -30, right: 30, top: 30, bottom: -30, near: 1, far: 220 }); key.shadow.camera.updateProjectionMatrix();
scene.add(key, key.target);
const KEYOFF = new THREE.Vector3(-36, 64, 26);
const rim = new THREE.DirectionalLight('#ffe2bf', 1.3); scene.add(rim, rim.target);

// ---------- la mesa del estudio, el zócalo de nogal, la placa ----------
const floorU = { uC: { value: new THREE.Vector2() }, uP: { value: new THREE.Vector2() } };
const floorMat = new THREE.MeshStandardMaterial({ color: '#d4cabb', roughness: 1 });
floorMat.onBeforeCompile = (sh) => {
  sh.uniforms.uC = floorU.uC; sh.uniforms.uP = floorU.uP;
  sh.vertexShader = sh.vertexShader.replace('#include <common>', '#include <common>\nvarying vec2 vFW;').replace('#include <project_vertex>', '#include <project_vertex>\nvFW=(modelMatrix*vec4(transformed,1.0)).xz;');
  sh.fragmentShader = sh.fragmentShader.replace('#include <common>', '#include <common>\nvarying vec2 vFW; uniform vec2 uC,uP;').replace('#include <fog_fragment>', '#include <fog_fragment>\nvec2 pq=abs(vFW-uP-vec2(1.6,-1.1))-vec2(18.2); float sd=length(max(pq,0.0))+min(max(pq.x,pq.y),0.0); gl_FragColor.rgb*=mix(0.42,1.0,smoothstep(-1.5,4.5,sd));\nfloat fd=length(vFW-uC-vec2(4.0,-3.0)); gl_FragColor.rgb*=mix(1.0,0.28,smoothstep(22.0,70.0,fd));');
};
const floor = new THREE.Mesh(new THREE.PlaneGeometry(800, 800), floorMat);
floor.rotation.x = -Math.PI / 2; floor.position.y = BASE - 1.8; floor.receiveShadow = false; scene.add(floor);
const plinth = new THREE.Mesh(new THREE.BoxGeometry(WIN + 1.4, 1.8, WIN + 1.4), new THREE.MeshPhysicalMaterial({ color: '#3b2415', roughness: 0.5, clearcoat: 0.8, clearcoatRoughness: 0.25 }));
plinth.castShadow = plinth.receiveShadow = true; scene.add(plinth);
const trim = new THREE.Mesh(new THREE.BoxGeometry(WIN + 1.46, 0.1, WIN + 1.46), new THREE.MeshStandardMaterial({ color: '#c9a35a', metalness: 0.9, roughness: 0.3 }));
scene.add(trim);
const plaqueCv = document.createElement('canvas'); plaqueCv.width = 1024; plaqueCv.height = 128;
const plaqueTex = new THREE.CanvasTexture(plaqueCv); plaqueTex.colorSpace = THREE.SRGBColorSpace; plaqueTex.anisotropy = 8;
const plaque = new THREE.Mesh(new THREE.PlaneGeometry(12, 1.5), new THREE.MeshStandardMaterial({ map: plaqueTex, metalness: 0.6, roughness: 0.35 }));
scene.add(plaque);
function drawPlaque(name, sub) {
  const x = plaqueCv.getContext('2d'), w = 1024, h = 128;
  const g = x.createLinearGradient(0, 0, 0, h); g.addColorStop(0, '#e6c886'); g.addColorStop(0.5, '#c9a35a'); g.addColorStop(1, '#9d7a3a');
  x.fillStyle = g; x.fillRect(0, 0, w, h); x.strokeStyle = '#6b4f22'; x.lineWidth = 4; x.strokeRect(10, 10, w - 20, h - 20);
  x.fillStyle = '#3a2a10'; x.textAlign = 'center'; x.font = '52px Marcellus, Georgia, serif'; x.fillText(name.toUpperCase(), w / 2, 66);
  x.font = '26px Figtree, sans-serif'; x.fillText(sub, w / 2, 104);
  for (const sx of [34, w - 34]) { x.beginPath(); x.arc(sx, h / 2, 9, 0, 6.3); x.fillStyle = '#8a6a2a'; x.fill(); }
  plaqueTex.needsUpdate = true;
}

// ---------- mundo ----------
setLoad('Modelando el fondo marino…');
const terrain = buildTerrain(); scene.add(terrain);
const walls = new Walls(scene);
const water = waterSurface(heightTexture(), WIN); scene.add(water);
buildScatter(scene);
const decor = buildDecor(scene);
const boat = buildBoat(); scene.add(boat.g);
const diver = buildDiver(); scene.add(diver.g); diver.g.visible = false;
const hoseMat = new THREE.MeshStandardMaterial({ color: '#d9a441', roughness: 0.6 }); uw(hoseMat, { clip: false });
const hose = new THREE.Mesh(new THREE.BufferGeometry(), hoseMat); hose.castShadow = true; scene.add(hose);
const anchorMesh = new THREE.Mesh(new THREE.TorusGeometry(0.25, 0.05, 6, 12, Math.PI), uw(new THREE.MeshStandardMaterial({ color: '#3a3f42', metalness: 0.7, roughness: 0.5 }), { clip: false }));
anchorMesh.visible = false; scene.add(anchorMesh);
const koi = [buildKoi(0, 7), buildKoi(2.4, 31)]; koi.forEach((k) => scene.add(k));
const serpent = new Serpent(scene);
const fishes = new Fishes(scene, [{ x: -2, z: -10, col: '#ff8a3d' }, { x: -30, z: -26, col: '#ffb347' }, { x: -42, z: 30, col: '#ff6a3d' }, { x: 44, z: -24, col: '#ffd06b' }, { x: 52, z: 36, col: '#6fd0ff' }]);
const birds = new Birds(scene, [{ x: PORT.x, z: PORT.z }, { x: -36, z: -34 }, { x: 58, z: 44 }]);
const foamMat = new THREE.MeshBasicMaterial({ color: '#ffffff', transparent: true, opacity: 0.55, depthWrite: false, clippingPlanes: clipPlanes });
const foamGeo = new THREE.CircleGeometry(0.32, 10); foamGeo.rotateX(-Math.PI / 2);
const foam = new Pool(scene, foamGeo, foamMat, 140, 6);
const bubbles = new Pool(scene, new THREE.SphereGeometry(0.05, 6, 4), new THREE.MeshBasicMaterial({ color: '#e8fbff', transparent: true, opacity: 0.7, depthWrite: false }), 60, 3);
const ringGeo = new THREE.RingGeometry(0.94, 1, 72); ringGeo.rotateX(-Math.PI / 2);
const sonarRing = new THREE.Mesh(ringGeo, new THREE.MeshBasicMaterial({ color: '#8ff7ff', transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, clippingPlanes: clipPlanes }));
sonarRing.renderOrder = 7; scene.add(sonarRing);
// localizador del buzo: anillo en el suelo y flecha encima, siempre visibles
const dRing = new THREE.Mesh(new THREE.RingGeometry(0.62, 0.8, 40).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: '#7fe0d4', transparent: true, opacity: 0.85, depthWrite: false, depthTest: false }));
dRing.renderOrder = 9; dRing.visible = false; scene.add(dRing);
const dArrow = (() => { const c = document.createElement('canvas'); c.width = c.height = 64; const g = c.getContext('2d');
  g.fillStyle = '#f2c357'; g.strokeStyle = '#3a2619'; g.lineWidth = 5; g.beginPath(); g.moveTo(10, 14); g.lineTo(54, 14); g.lineTo(32, 50); g.closePath(); g.stroke(); g.fill();
  const sp = new THREE.Sprite(new THREE.SpriteMaterial({ map: new THREE.CanvasTexture(c), depthTest: false, depthWrite: false, transparent: true })); sp.renderOrder = 10; sp.scale.setScalar(1.15); sp.visible = false; scene.add(sp); return sp; })();
const tapRing = new THREE.Mesh(new THREE.RingGeometry(0.55, 0.7, 40).rotateX(-Math.PI / 2), new THREE.MeshBasicMaterial({ color: '#f0d391', transparent: true, opacity: 0, depthWrite: false, depthTest: false }));
tapRing.renderOrder = 9; scene.add(tapRing); let tapT = 9;
// motas de polvo bajo el foco
const dustGeo = new THREE.BufferGeometry(); const dustP = new Float32Array(90 * 3); for (let i = 0; i < 90; i++) { dustP[i * 3] = rr(-22, 22); dustP[i * 3 + 1] = rr(1, 16); dustP[i * 3 + 2] = rr(-22, 22); }
dustGeo.setAttribute('position', new THREE.BufferAttribute(dustP, 3));
const dust = new THREE.Points(dustGeo, new THREE.PointsMaterial({ color: '#fff3d6', size: 0.09, transparent: true, opacity: 0.5, depthWrite: false }));
scene.add(dust);

// ---------- tesoros del mundo ----------
const icons = new IconMaker(env);
const glintTex = glintTexture();
const WI = [];
const moundGeo = new THREE.SphereGeometry(0.7, 12, 8); moundGeo.scale(1, 0.3, 1);
const moundMat = uw(new THREE.MeshStandardMaterial({ color: '#dccb9e', roughness: 1 }));
function validSpot(x, z) {
  for (let r = 0; r < 12; r += 0.7) for (let a = 0; a < 6.28; a += 0.9) { const px = x + Math.cos(a) * r, pz = z + Math.sin(a) * r; if (hAt(px, pz) < -1.1 && Math.abs(px) < EDGE - 4 && Math.abs(pz) < EDGE - 4) return [px, pz]; }
  return [x, z];
}
function spawnItem(id, x, z, o = {}) {
  [x, z] = validSpot(x, z);
  const ex = o.ex || {};
  const g = itemModel(id, ex, true); g.scale.setScalar(o.s || 0.62);
  const y = hAt(x, z); g.position.set(x, y + 0.02, z); g.rotation.y = rnd() * 6.28; scene.add(g);
  const gl = new THREE.Sprite(new THREE.SpriteMaterial({ map: glintTex, color: '#ffd98f', transparent: true, blending: THREE.AdditiveBlending, depthWrite: false, opacity: 0 }));
  gl.position.set(x, y + 0.55, z); gl.renderOrder = 5; scene.add(gl);
  let mound = null;
  if (o.buried) { mound = new THREE.Mesh(moundGeo, moundMat); mound.position.set(x, y, z); mound.receiveShadow = true; mound.castShadow = true; scene.add(mound); g.visible = false; }
  const it = { id, ex, x, y, z, g, gl, mound, buried: !!o.buried, hidden: !!o.hidden, ph: rnd() * 10, sonar: 0, common: !!o.common, inst: o.inst || null };
  if (it.hidden) { g.visible = false; if (mound) mound.visible = false; }
  WI.push(it); return it;
}
function removeWI(it) { scene.remove(it.g, it.gl); if (it.mound) scene.remove(it.mound); WI.splice(WI.indexOf(it), 1); }
const CATS = { oro: 'oro ×1,3', gemas: 'gemas ×1,3', arte: 'arte ×1,3' };
// ---------- botellas a la deriva: navegar tiene premio ----------
const BOT = []; const MARKS = []; const rippleGeo = new THREE.RingGeometry(0.42, 0.5, 32).rotateX(-Math.PI / 2);
const TREAS = ['doblones', 'perla', 'esmeralda', 'zafiro', 'caliz', 'brujula', 'lingote', 'rubi', 'perla_negra'];
const BNOTES = ['«Lo escondimos bajo la arena antes de que nos alcanzara la tormenta.»', '«Si lees esto, el tesoro es tuyo. A mí ya no me sirve.»', '«Marqué el sitio con una cruz, como en los cuentos.»', '«No le digas nada al astillero Medusa.»', '«Mi abuelo juraba que el mar devuelve lo que se le presta.»'];
function seaSpot(cx, cz, rmin, rmax, deeper) {
  for (let k = 0; k < 80; k++) { const a = rnd() * 6.28, r = rr(rmin, rmax), x = cx + Math.cos(a) * r, z = cz + Math.sin(a) * r; if (Math.abs(x) < EDGE - 8 && Math.abs(z) < EDGE - 8 && hAt(x, z) < deeper && holeR(x, z) > 14) return [x, z]; }
  return null;
}
function spawnBottle() {
  const p = seaSpot(B.x, B.z, 30, 75, -2.5); if (!p) return;
  const g = new THREE.Group(), m = itemModel('botella', { note: 0 }, true); m.rotation.z = Math.PI / 2; m.position.y = 0.08; g.add(m); g.scale.setScalar(0.9);
  // ondas en la superficie (los tesoros del fondo brillan; las botellas hacen ondas)
  const gl = new THREE.Group(); for (let k = 0; k < 2; k++) { const r = new THREE.Mesh(rippleGeo, new THREE.MeshBasicMaterial({ color: '#ffffff', transparent: true, opacity: 0, depthWrite: false, clippingPlanes: clipPlanes })); r.renderOrder = 7; gl.add(r); }
  g.add(gl); g.scale.setScalar(1.25);
  scene.add(g); const da = rnd() * 6.28; BOT.push({ x: p[0], z: p[1], g, gl, ph: rnd() * 6, dx: Math.cos(da) * 0.35, dz: Math.sin(da) * 0.35 });
}
function updateBottles(dt) {
  if (S.mode === 'title') return;
  while (BOT.length < 3) spawnBottle();
  for (let i = BOT.length - 1; i >= 0; i--) {
    const b = BOT[i]; b.x += b.dx * dt; b.z += b.dz * dt;
    if (hAt(b.x, b.z) > -1.5) { b.dx *= -1; b.dz *= -1; }
    const far = Math.hypot(b.x - B.x, b.z - B.z);
    if (far > 120 || Math.abs(b.x) > EDGE - 4 || Math.abs(b.z) > EDGE - 4) { scene.remove(b.g); BOT.splice(i, 1); continue; }
    b.g.position.set(b.x, waveJS(b.x, b.z, T) - 0.05, b.z); b.g.rotation.set(Math.sin(T * 1.7 + b.ph) * 0.25, T * 0.3 + b.ph, Math.sin(T * 1.3 + b.ph) * 0.2);
    b.gl.children.forEach((r, k) => { const ph = ((T * 0.6 + b.ph + k * 0.5) % 1); r.scale.setScalar(0.6 + ph * 2.4); r.material.opacity = 0.75 * (1 - ph); r.rotation.set(-b.g.rotation.x, -b.g.rotation.y, -b.g.rotation.z); });
    if (!S.flags.has('bottleSeen') && S.mode === 'play' && Math.abs(b.x - CEN.x) < HALF - 2 && Math.abs(b.z - CEN.z) < HALF - 2) { S.flags.add('bottleSeen'); toast('Eso que flota y hace ondas es una botella: pasa por encima con la barca, sin bucear.', 'gold'); }
    if (far < 2.6 && D.st === 'boat' && S.mode === 'play') { scene.remove(b.g); BOT.splice(i, 1); catchBottle(b); }
  }
  for (let i = MARKS.length - 1; i >= 0; i--) if (!WI.includes(MARKS[i].wi)) MARKS.splice(i, 1);
}
function catchBottle(b) {
  A.play('splash'); A.play('pick'); for (let k = 0; k < 10; k++) foam.spawn({ x: b.x + rr(-0.6, 0.6), z: b.z + rr(-0.6, 0.6), s0: 0.6, dx: rr(-1, 1), dz: rr(-1, 1), max: 1 });
  S.stats.bottles = (S.stats.bottles || 0) + 1;
  if (Math.random() < 0.72) {
    const p = seaSpot(b.x, b.z, 14, 45, -3);
    if (p) { const id = TREAS[(rnd() * TREAS.length) | 0], wi = spawnItem(id, p[0], p[1], { buried: rnd() < 0.6 }); wi.fromBottle = true; MARKS.push({ x: wi.x, z: wi.z, wi }); reveal(wi.x, wi.z, 10);
      TEL.log('bottle', { r: 'map', id }); toast(`Una botella con un mapa: ${BNOTES[(rnd() * BNOTES.length) | 0]} Hay una ✕ nueva en tu carta.`, 'gold'); return; }
  }
  const g = 40 + ((rnd() * 9) | 0) * 10; S.gold += g; A.play('coin'); TEL.log('bottle', { r: 'gold', g }); toast(`Dentro de la botella, unas monedas: +${g} doblones.`, 'gold'); updateHUD(true);
}
const TL = trenchLine;
[
  ['doblones', -6, -8], ['perla', -9, -3], ['botella', -4, -13, { ex: { note: 0 } }], ['anfora_cuello', 3, -10], ['bota', -11, 6], ['concrecion', -2, -17, { buried: true }], ['doblones', 6, -6, { buried: true }],
  ['rubi', STATUE_HAND.x, STATUE_HAND.z], ['corona', -30.5, -27.5], ['doblones', -41, -29], ['anfora_asa', -43, -38, { buried: true }], ['brujula', -32, -41], ['concrecion', -28, -39], ['botella', -26, -23, { ex: { note: 1 } }],
  ['lingote', 37, -27], ['lingote', 43, -34, { buried: true }], ['caliz', 41.5, -25.5], ['zafiro', 36, -32], ['carta_a', 44.5, -28], ['doblones', 39, -36], ['doblones', 46, -31], ['concrecion', 35, -24.5],
  ['idolo', -48, 38], ['perla', -45, 34], ['perla', -51, 41], ['perla', -44, 42, { buried: true }], ['esmeralda', -53, 35], ['carta_b', -46, 30, { buried: true }], ['anfora_cuerpo', -41, 37], ['botella', -38, 45, { ex: { note: 2 } }],
  ['carta_c', 51, 38], ['perla_negra', 65, 52], ['doblones', 52, 50], ['botella', 49, 44, { ex: { note: 3 } }],
  ['perla_negra', 0, TL(0)], ['perla_negra', 30, TL(30) + 2], ['doblones', -15, TL(-15)], ['doblones', 45, TL(45) - 2],
].forEach(([id, x, z, o]) => {
  const it = spawnItem(id, x, z, o);
  if (id === 'rubi') { it.y = STATUE_HAND_Y(); it.g.position.y = it.y; it.gl.position.y = it.y + 0.55; }
});
function STATUE_HAND_Y() { return -7 + 0.3; }
// El Pozo Azul: tesoros en las repisas, más valiosos cuanto más hondo
function holeSpot(a, ledge) {
  const [R, Y] = HOLE_LEDGES[ledge], R0 = ledge ? HOLE_LEDGES[ledge - 1][0] : 0, want = (R + R0) / 2;
  let best = null, bd = 9;
  for (let d = 0; d < 11; d += 0.05) { const x = HOLE.x + Math.cos(a) * d, z = HOLE.z + Math.sin(a) * d, e = Math.abs(holeR(x, z) - want); if (e < bd && Math.abs(hAt(x, z) - Y) < 0.6) { bd = e; best = [x, z]; } }
  return best || [HOLE.x, HOLE.z];
}
[['doblones', 0.3, 3], ['perla', 2.4, 3], ['concrecion', 4.4, 3], ['caliz', 1.2, 2], ['brujula', 3.6, 2], ['perla_negra', 0.2, 1], ['lingote', 2.6, 1, { buried: true }], ['esmeralda', 4.6, 1], ['mascara', 1, 0]]
  .forEach(([id, a, l, o]) => { const [x, z] = holeSpot(a, l); spawnItem(id, x, z, o); });
const cofreWI = spawnItem('cofre', 18, TL(18), { hidden: true, buried: true, s: 0.5 });
const COMMON = [['doblones', 34], ['perla', 14], ['concrecion', 14], ['bota', 12], ['botella', 7], ['lingote', 5], ['brujula', 4], ['rubi', 3], ['zafiro', 3], ['esmeralda', 3], ['anfora_cuello', 1]];
function spawnCommon(awayX, awayZ) {
  for (let k = 0; k < 40; k++) {
    const x = rr(-98, 98), z = rr(-98, 98), h = hAt(x, z);
    if (h > -1.4 || h < -9.5 || inTrench(x, z)) continue;
    if (awayX !== undefined && Math.hypot(x - awayX, z - awayZ) < 24) continue;
    let r = rnd() * 100, id = 'doblones'; for (const [i, w] of COMMON) { if ((r -= w) < 0) { id = i; break; } }
    spawnItem(id, x, z, { common: true, buried: rnd() < 0.4, ex: id === 'botella' ? { note: -1 } : {} }); return;
  }
}
for (let i = 0; i < 28; i++) spawnCommon();

// ---------- estado del barco y del buzo ----------
const B = { x: START.x, z: START.z, ang: START.ang, v: 0, y: 0, roll: 0, pitch: 0, bump: 0, wake: 0, gust: 1, gustCd: 0, boost: 0, tired: false, spray: 0 };
const D = { st: 'boat', x: 0, y: 0, z: 0, air: 45, walk: 0, last: [], vx: 0, vz: 0, bub: 0, bite: 0 };
const camS = { cut: 0, deep: 1, dz: 1, az: Math.PI / 4, azT: Math.PI / 4, el: 0.74, elT: 0.74, zoom: 1, zoomT: 1, cen: false, photo: false };
const CEN = new THREE.Vector3(B.x, 0, B.z);
let baseY = -7, baseT = -7, baseClock = 0;
let snapT = 0;
let T = 0, last = performance.now(), hudT = 0, zoneT = 0, curZone = '', danger = 0, respawnT = 0, sonarCd = 0, sonarT = 9, dig = null, toastId = 0;

// ---------- utilidades de cámara ----------
function camBasis() { const f = new THREE.Vector2(-Math.sin(camS.az), -Math.cos(camS.az)); return { f, r: new THREE.Vector2(-f.y, f.x) }; }
function screenAngle(dx, dz) { const { f, r } = camBasis(); return Math.atan2(dx * r.x + dz * r.y, dx * f.x + dz * f.y); }

// ---------- interfaz ----------
function toast(msg, kind = '') {
  const el = document.createElement('div'); el.className = 'toast ' + kind; el.textContent = msg; $('#toasts').prepend(el);
  const id = ++toastId; setTimeout(() => el.classList.add('out'), 3400); setTimeout(() => el.remove(), 4000);
  while ($('#toasts').children.length > 4) $('#toasts').lastChild.remove();
}
bus.toast = toast; bus.sfx = (n) => A.play(n); bus.tel = TEL.log;
bus.icon = (id, ex, w, h) => icons.get(id, ex, w, h);
bus.hud = () => updateHUD(true);
bus.applyUpgrades = () => { resizeInv(); };
bus.onClose = () => { updateHUD(true); };
bus.dropToWorld = (inst) => {
  const p = D.st === 'dive' ? [D.x + rr(-0.6, 0.6), D.z + rr(-0.6, 0.6)] : [B.x + rr(-1.5, 1.5), B.z + rr(-1.5, 1.5)];
  const it = spawnItem(inst.id, p[0], p[1], { ex: inst.ex, inst });
};
bus.onCarta = () => {
  S.mapRevealed = true; cofreWI.hidden = false; if (cofreWI.mound) cofreWI.mound.visible = true; decor.xBuoy.visible = true;
  toast('La carta señala una X sobre La Garganta. Una boya roja marca el lugar.', 'gold'); A.play('bell');
};
bus.win = () => { TEL.log('win'); $('#win').classList.remove('hidden'); $('#winStats').innerHTML = `<span><b>${S.day}</b> días</span><span><b>${S.stats.dives}</b> inmersiones</span><span><b>${S.stats.sold}</b> tesoros vendidos</span><span><b>${fmt(S.stats.earned)}</b> doblones ganados</span>`; S.mode = 'win'; A.play('bell'); };

function prompt(t) { const p = $('#prompt'); if (p.dataset.t !== t) { p.dataset.t = t; p.innerHTML = t; p.classList.toggle('show', !!t); } }
function updateHUD(force) {
  $('#gold').textContent = fmt(S.gold);
  $('#debtTxt').textContent = S.debt > 0 ? `Deuda ${fmt(S.debt)}` : 'Deuda saldada';
  $('#debtBar').style.width = ((6000 - S.debt) / 6000) * 100 + '%';
  const hh = Math.floor(S.clock * 24), mm = Math.floor((S.clock * 24 * 60) % 60);
  $('#clock').textContent = `Día ${S.day} · ${String(hh).padStart(2, '0')}:${String(mm).padStart(2, '0')}`;
  const px = D.st === 'boat' ? B.x : D.x, pz = D.st === 'boat' ? B.z : D.z;
  $('#depth').textContent = `Fondo ${Math.max(0, -hAt(px, pz)).toFixed(1).replace('.', ',')} m`;
  const kg = totalWeight(); $('#load').textContent = `${kg.toFixed(1).replace('.', ',')} kg`;
  $('#loadBar').style.width = clamp(kg / 14, 0, 1) * 100 + '%';
  $('#loadBar').classList.toggle('heavy', kg > 10);
  const diving = D.st !== 'boat'; $('#air').classList.toggle('show', diving);
  const am = upVal('air'), af = clamp(D.air / am, 0, 1);
  $('#airArc').style.strokeDashoffset = String(201 * (1 - af)); $('#airArc').classList.toggle('low', af < 0.25);
  $('#airTxt').textContent = Math.ceil(D.air) + ' s';
  const hl = upVal('hose'), hd = Math.hypot(D.x - B.x, D.z - B.z); $('#hoseBar').style.width = clamp(hd / hl, 0, 1) * 100 + '%';
  $('#sonarBtn').classList.toggle('hidden', !S.ups.sonar);
  // reloj, sol/luna y demanda del día
  const ang = (S.clock - 0.5) * Math.PI * 2, night = S.clock < 0.22 || S.clock > 0.86, sd = $('#sunDot');
  sd.style.transform = `translate(${Math.sin(ang) * 78}px,${-Math.cos(ang) * 78}px)`; sd.classList.toggle('moon', night);
  $('#demandTxt').textContent = `Demanda: ${CATS[S.demand]}`;
  const gu = $('#gust'); gu.classList.toggle('show', B.gust < 0.995); $('#gustArc').style.strokeDashoffset = String(295 * (1 - B.gust)); $('#gustArc').classList.toggle('low', B.tired);
}

// ---------- entrada ----------
const K = {}; const joy = { x: 0, y: 0 };
addEventListener('pointerdown', () => TEL.input(), true);
addEventListener('keydown', (e) => {
  TEL.input();
  if (['Space', 'Tab', 'ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight'].includes(e.code) && S.mode !== 'title') e.preventDefault();
  if (S.mode === 'case') return;
  K[e.code] = true; if (e.repeat) return;
  if (S.mode === 'log') { if (!$('#rep').classList.contains('hidden')) { if (e.code === 'Escape') $('#rep').classList.add('hidden'); return; } if (['Escape', 'KeyJ', 'KeyH'].includes(e.code)) closeLog(); return; }
  if (S.mode === 'photo') { if (['Escape', 'KeyP'].includes(e.code)) togglePhoto(); return; }
  if (S.mode === 'map') { if (['Escape', 'KeyM'].includes(e.code)) closeMap(); return; }
  if (S.mode !== 'play') return;
  switch (e.code) {
    case 'Space': diveToggle(); break;
    case 'KeyE': interact(); break;
    case 'Tab': case 'KeyI': openInventory(); break;
    case 'KeyQ': sonar(); break;
    case 'KeyC': toggleView(); break;
    case 'KeyP': togglePhoto(); break;
    case 'KeyJ': case 'KeyH': openLog(); break;
    case 'KeyM': openMap(); break;
    case 'KeyZ': camS.azT -= Math.PI / 2; break;
    case 'KeyX': camS.azT += Math.PI / 2; break;
  }
});
addEventListener('keyup', (e) => { K[e.code] = false; });
addEventListener('blur', () => { for (const k in K) K[k] = false; });
addEventListener('wheel', (e) => { if (S.mode === 'play' || S.mode === 'photo' || S.mode === 'title') camS.zoomT = clamp(camS.zoomT * (e.deltaY > 0 ? 0.9 : 1.1), 0.7, 1.9); }, { passive: true });
let drag = null;
canvas.addEventListener('pointerdown', (e) => { if (S.mode === 'photo') drag = { x: e.clientX, az: camS.azT, y: e.clientY, el: camS.elT }; });
addEventListener('pointermove', (e) => { if (drag) { camS.azT = drag.az - (e.clientX - drag.x) * 0.006; camS.elT = clamp(drag.el + (e.clientY - drag.y) * 0.004, 0.25, 1.45); } });
addEventListener('pointerup', () => { drag = null; });
// ratón: arrastrar con botón derecho o central para girar la cámara; clic (o toque) para navegar o caminar
let orbit = null, mdown = null, lastClick = 0;
const ray = new THREE.Raycaster(), plane0 = new THREE.Plane(new THREE.Vector3(0, 1, 0), 0);
canvas.addEventListener('contextmenu', (e) => e.preventDefault());
canvas.addEventListener('pointerdown', (e) => {
  if (S.mode !== 'play') return;
  if (e.button === 2 || e.button === 1) { orbit = { x: e.clientX, y: e.clientY, az: camS.azT, el: camS.elT }; e.preventDefault(); }
  else if (e.button === 0) mdown = { x: e.clientX, y: e.clientY };
});
addEventListener('pointermove', (e) => {
  if (!orbit) return;
  camS.azT = orbit.az - (e.clientX - orbit.x) * 0.006; camS.elT = clamp(orbit.el + (e.clientY - orbit.y) * 0.004, 0.42, 1.45); camS.cen = camS.elT > 1.2;
});
addEventListener('pointerup', (e) => {
  if (orbit) { orbit = null; return; }
  if (mdown && S.mode === 'play' && Math.hypot(e.clientX - mdown.x, e.clientY - mdown.y) < 8) {
    const dbl = performance.now() - lastClick < 330; lastClick = performance.now();
    clickMove(e.clientX, e.clientY); if (dbl && B.goto) B.goto.fast = true;
  }
  mdown = null;
});
function clickMove(px, py) {
  const rc = canvas.getBoundingClientRect();
  ray.setFromCamera(new THREE.Vector2(((px - rc.left) / rc.width) * 2 - 1, -((py - rc.top) / rc.height) * 2 + 1), cam);
  const inBlock = (p) => Math.abs(p.x - CEN.x) < HALF - 0.3 && Math.abs(p.z - CEN.z) < HALF - 0.3;
  if (D.st === 'dive') {
    const h = ray.intersectObject(terrain, false).find((h) => inBlock(h.point)); if (!h) return;
    let it = null, bd = 1.8;
    for (const w of WI) { if (w.hidden) continue; const d = Math.hypot(w.x - h.point.x, w.z - h.point.z); if (d < bd) { bd = d; it = w; } }
    let gx = it ? it.x : h.point.x, gz = it ? it.z : h.point.z;
    const dv = boat.davit.getWorldPosition(vB), hl = upVal('hose'), dd = Math.hypot(gx - dv.x, gz - dv.z);
    if (dd > hl) { gx = dv.x + ((gx - dv.x) / dd) * hl; gz = dv.z + ((gz - dv.z) / dd) * hl; it = null; toast('La manguera no llega tan lejos.'); }
    D.goto = { x: gx, z: gz, it, t: Math.hypot(gx - D.x, gz - D.z) / 1.6 + 1.5 };
    tapRing.position.set(gx, hAt(gx, gz) + 0.08, gz); tapT = 0;
  } else if (D.st === 'boat') {
    const v = new THREE.Vector3(); if (!ray.ray.intersectPlane(plane0, v) || !inBlock(v)) return;
    if (hAt(v.x, v.z) > -0.55) { toast('Ahí no hay agua para la barca.'); return; }
    B.goto = { x: v.x, z: v.z }; tapRing.position.set(v.x, 0.12, v.z); tapT = 0;
  }
}
function updatePortTag() {
  const el = $('#portTag'); if (!el) return;
  const dx = DOCK_PT.x - CEN.x, dz = DOCK_PT.z - CEN.z, m = Math.max(Math.abs(dx), Math.abs(dz)), inside = m < HALF - 1;
  const show = S.mode === 'play' && !camS.photo && D.st === 'boat' && !S.atPort && (inside || Inv.items.length > 0);
  el.classList.toggle('show', show); if (!show) return;
  const p = inside ? vC.set(DOCK_PT.x, 2.4, DOCK_PT.z) : vC.set(CEN.x + dx * (HALF - 0.6) / m, 1.6, CEN.z + dz * (HALF - 0.6) / m);
  p.project(cam);
  el.style.transform = `translate(${((p.x + 1) / 2) * innerWidth}px,${((1 - p.y) / 2) * innerHeight}px) translate(-50%,-100%)`;
  el.textContent = inside ? 'Lonja · atraca aquí' : `Lonja · ${Math.round(Math.hypot(DOCK_PT.x - B.x, DOCK_PT.z - B.z))} m`;
}
function axis() {
  let x = (K.KeyD || K.ArrowRight ? 1 : 0) - (K.KeyA || K.ArrowLeft ? 1 : 0), y = (K.KeyW || K.ArrowUp ? 1 : 0) - (K.KeyS || K.ArrowDown ? 1 : 0);
  return { x: clamp(x + joy.x, -1, 1), y: clamp(y + joy.y, -1, 1) };
}
// táctil
(function touch() {
  const pad = $('#joy'), knob = $('#knob'); let id = null, c = null;
  pad.addEventListener('pointerdown', (e) => { id = e.pointerId; pad.setPointerCapture(id); const r = pad.getBoundingClientRect(); c = { x: r.left + r.width / 2, y: r.top + r.height / 2, R: r.width / 2 }; mv(e); });
  const mv = (e) => { if (e.pointerId !== id) return; let dx = (e.clientX - c.x) / c.R, dy = (e.clientY - c.y) / c.R; const l = Math.hypot(dx, dy); if (l > 1) { dx /= l; dy /= l; } joy.x = dx; joy.y = -dy; knob.style.transform = `translate(${dx * 34}px,${dy * 34}px)`; };
  pad.addEventListener('pointermove', mv);
  const up = (e) => { if (e.pointerId !== id) return; id = null; joy.x = joy.y = 0; knob.style.transform = ''; };
  pad.addEventListener('pointerup', up); pad.addEventListener('pointercancel', up);
  const hold = (el, on, off) => { el.addEventListener('pointerdown', (e) => { e.preventDefault(); on(); }); if (off) { el.addEventListener('pointerup', off); el.addEventListener('pointerleave', off); } };
  hold($('#tDive'), () => S.mode === 'play' && diveToggle());
  hold($('#tAct'), () => { K.KeyE = true; S.mode === 'play' && interact(); }, () => { K.KeyE = false; });
  hold($('#tCase'), () => S.mode === 'play' && openInventory());
  hold($('#sonarBtn'), () => S.mode === 'play' && sonar());
  hold($('#tView'), () => S.mode === 'play' && toggleView());
  hold($('#tLog'), () => S.mode === 'play' && openLog());
})();
$('#bCase').addEventListener('click', () => S.mode === 'play' && openInventory());
$('#bLog').addEventListener('click', () => S.mode === 'play' && openLog());
$('#bView').addEventListener('click', () => S.mode === 'play' && toggleView());
$('#bPhoto').addEventListener('click', () => S.mode === 'play' && togglePhoto());
$('#bMute').addEventListener('click', () => { $('#bMute').classList.toggle('off', A.toggle()); });
$('#logClose').addEventListener('click', () => closeLog());
$('#winGo').addEventListener('click', () => { $('#win').classList.add('hidden'); S.mode = 'play'; });
$('#photoExit').addEventListener('click', () => togglePhoto());

function openInventory() { openCase({ mode: S.atPort && D.st === 'boat' && Math.abs(B.v) < 1.2 ? 'shop' : 'view' }); A.play('click'); }
function openReport() { const r = TEL.reportText(); $('#repText').textContent = r.text; $('#repJson').value = r.json; $('#rep').classList.remove('hidden'); }
$('#bRep').addEventListener('click', openReport);
$('#repClose').addEventListener('click', () => $('#rep').classList.add('hidden'));
const copyRep = async (b) => { const v = $('#repJson').value; try { await navigator.clipboard.writeText(v); b.textContent = 'Copiado'; } catch { $('#repJson').select(); b.textContent = 'Selecciona y copia a mano'; } setTimeout(() => { b.textContent = 'Copiar informe'; }, 2500); };
$('#repCopy').addEventListener('click', (e) => copyRep(e.currentTarget));
function openLog() { renderLog(); $('#log').classList.remove('hidden'); S.mode = 'log'; A.play('click'); }
function closeLog() { $('#log').classList.add('hidden'); S.mode = 'play'; }
const mapO = () => ({ x: B.x, z: B.z, ang: B.ang, az: camS.az, cen: CEN, half: HALF, port: DOCK_PT, sites: S.sites, marks: MARKS, bottles: BOT, pin: S.pin });
function openMap() { if (S.mode !== 'play') return; for (const k in K) K[k] = false; drawFull($('#bmc'), mapO()); $('#bigmap').classList.remove('hidden'); S.mode = 'map'; A.play('click'); TEL.log('map'); }
function closeMap() { $('#bigmap').classList.add('hidden'); S.mode = 'play'; }
$('#map').addEventListener('click', openMap);
$('#bmClose').addEventListener('click', closeMap);
$('#bigmap').addEventListener('click', (e) => { if (e.target.id === 'bigmap') closeMap(); });
$('#bmc').addEventListener('click', (e) => { const r = e.target.getBoundingClientRect(); const w = fullToWorld(e.target, e.clientX - r.left, e.clientY - r.top);
  S.pin = S.pin && Math.hypot(S.pin.x - w.x, S.pin.z - w.z) < 4 ? null : w; A.play('click'); drawFull($('#bmc'), mapO()); });
$('#bmc').addEventListener('contextmenu', (e) => { e.preventDefault(); S.pin = null; drawFull($('#bmc'), mapO()); });
function toggleView() { camS.cen = !camS.cen; camS.elT = camS.cen ? 1.45 : 0.74; toast(camS.cen ? 'Vista cenital: la carta náutica' : 'Vista diorama'); A.play('click'); }
function togglePhoto() {
  camS.photo = !camS.photo; S.mode = camS.photo ? 'photo' : 'play';
  document.body.classList.toggle('photo', camS.photo);
  if (!camS.photo) { camS.azT = Math.round((camS.azT - Math.PI / 4) / (Math.PI / 2)) * (Math.PI / 2) + Math.PI / 4; camS.elT = camS.cen ? 1.45 : 0.74; }
}

// ---------- acciones ----------
function diveToggle() {
  if (D.st === 'boat') {
    const depth = -hAt(B.x, B.z);
    if (Math.abs(B.v) > 1.0) { toast('Frena para echar el ancla.'); A.play('deny'); return; }
    if (depth < 1.4) { toast('Aquí hay muy poco fondo para bucear.'); A.play('deny'); return; }
    const dv = boat.davit.getWorldPosition(new THREE.Vector3());
    D.warned = false; D.st = 'down'; D.x = dv.x; D.y = dv.y; D.z = dv.z; D.air = upVal('air'); D.last = []; S.stats.dives++; D.why = 'up'; TEL.log('dive_start', { depth: Math.round(depth * 10) / 10, z: curZone });
    diver.g.visible = true; A.play('splash'); A.under(true);
    anchorMesh.visible = true; const bx = B.x + Math.sin(B.ang) * 1.6, bz = B.z + Math.cos(B.ang) * 1.6; anchorMesh.position.set(bx, hAt(bx, bz) + 0.2, bz);
  } else if (D.st === 'dive') { D.st = 'up'; A.play('bubble'); }
}
function nearestItem(r = 1.5) {
  let best = null, bd = r;
  for (const it of WI) { if (it.hidden) continue; const d = Math.hypot(it.x - D.x, it.z - D.z); if (d < bd) { bd = d; best = it; } }
  return best;
}
function interact() {
  if (D.st === 'dive') {
    const it = nearestItem(); if (!it) return;
    if (it.buried) { dig = { it, t: 0 }; return; }
    pickup(it);
  } else if (D.st === 'boat' && S.atPort) {
    if (Math.abs(B.v) > 1.2) { toast('Frena para atracar.'); return; }
    B.v = 0; openCase({ mode: 'shop' }); A.play('bell');
  }
}
function pickup(it) {
  removeWI(it); TEL.log('pickup', { id: it.id, z: curZone, ...(it.fromBottle ? { bm: 1 } : {}) });
  const inst = it.inst || makeItem(it.id, it.ex);
  const isNew = !S.found.has(it.id);
  S.found.add(it.id); D.last.push(inst);
  if (it.common) respawnT = Math.min(respawnT, 10);
  A.play('pick');
  if (autoPlace(inst)) {
    const mate = Inv.items.find((o) => o !== inst && (combo(inst, o) || combo(o, inst)));
    const head = isNew ? `Nuevo en tu catálogo: ${itemName(inst)}` : `Guardado: ${itemName(inst)}`;
    toast(`${head} · ${fmt(valueOf(inst))}${mate ? `. Combina con ${itemName(mate)} en el maletín (Tab)` : ''}`, isNew || mate ? 'gold' : '');
    pulseCase(!!mate); updateHUD(true);
  } else {
    for (const k in K) K[k] = false;
    openCase({ mode: 'pickup', held: inst });
  }
}
function pulseCase(strong) { for (const b of [$('#bCase'), $('#tCase')]) { if (!b) continue; b.classList.remove('pulse', 'pulse2'); void b.offsetWidth; b.classList.add(strong ? 'pulse2' : 'pulse'); } }
function sonar() {
  if (!S.ups.sonar) { toast('Necesitas el sonar de latón (Lonja).'); return; }
  if (sonarCd > 0) return;
  sonarCd = 6; sonarT = 0; A.play('ping');
  const px = D.st === 'boat' ? B.x : D.x, pz = D.st === 'boat' ? B.z : D.z;
  sonarRing.position.set(px, 0.05, pz);
  let n = 0; for (const it of WI) if (!it.hidden && Math.hypot(it.x - px, it.z - pz) < 26) { it.sonar = 8; n++; }
  toast(n ? `El sonar devuelve ${n} eco${n > 1 ? 's' : ''}.` : 'Silencio en el sonar.');
}
function forcedAscent(reason) {
  if (D.st !== 'dive' && D.st !== 'down') return;
  D.st = 'up'; D.why = 'air';
  const lost = D.last.pop();
  if (lost) { const i = Inv.items.indexOf(lost); if (i >= 0) { Inv.items.splice(i, 1); spawnItem(lost.id, D.x, D.z, { ex: lost.ex, inst: lost }); toast(`${reason} Pierdes ${itemName(lost)} en el fondo.`, 'bad'); return; } }
  toast(reason, 'bad');
}

// ---------- ciclo de luz (el estudio cambia de lámparas) ----------
const DAY = [
  [0.0, '#7f97e8', 2.6, '#33497e', 0.55, 0.25, 1, 0.55],
  [0.22, '#ffb68a', 6.5, '#9fb6d9', 0.8, 0.7, 0.35, 0.85],
  [0.32, '#fff0da', 9.0, '#d6ecff', 0.95, 1.0, 0, 1],
  [0.5, '#ffffff', 10.0, '#dff1ff', 1.0, 1.15, 0, 1.05],
  [0.68, '#ffe2bc', 8.6, '#d6e4f0', 0.92, 1.0, 0, 1],
  [0.8, '#ff9a6b', 6.0, '#a48ab8', 0.75, 0.6, 0.5, 0.85],
  [0.9, '#7f97e8', 2.8, '#33497e', 0.55, 0.3, 1, 0.58],
  [1.0, '#7f97e8', 2.6, '#33497e', 0.55, 0.25, 1, 0.55],
];
const tmpC = new THREE.Color(), tmpC2 = new THREE.Color();
function applyDay() {
  const c = S.clock; let i = 0; while (i < DAY.length - 2 && DAY[i + 1][0] <= c) i++;
  const a = DAY[i], b = DAY[i + 1], t = smooth(0, 1, (c - a[0]) / (b[0] - a[0]));
  key.color.copy(tmpC.set(a[1]).lerp(tmpC2.set(b[1]), t)); key.intensity = lerp(a[2], b[2], t) * 0.5;
  hemi.color.copy(tmpC.set(a[3]).lerp(tmpC2.set(b[3]), t)); hemi.intensity = lerp(a[4], b[4], t) * 0.45;
  U.uCaus.value = lerp(a[5], b[5], t); U.uNight.value = lerp(a[6], b[6], t);
  const br = lerp(a[7], b[7], t);
  U.uDeep.value.copy(DEEP_BASE).multiplyScalar(br);
  water.material.uniforms.uBright.value = br; walls.wmat.uniforms.uBright.value = br;
  water.material.uniforms.uSunCol.value.copy(key.color);
  post.fin.uniforms.uExposure.value = lerp(0.75, 0.95, br);
  const n = U.uNight.value;
  boat.light.intensity = n * 14; boat.lantern.material.emissiveIntensity = 0.4 + n * 3;
  decor.beam.material.opacity = n * 0.22; decor.lampMat.emissiveIntensity = 1.5 + n * 4;
  for (const it of WI) it.gl.material.color.setRGB(1, 0.96 - n * 0.2, 0.85 + n * 0.15);
  serpent.eyeMat.emissiveIntensity = 2 + n * 3;
}

// ---------- actualización ----------
const vA = new THREE.Vector3(), vB = new THREE.Vector3(), vC = new THREE.Vector3();
function updateBoat(dt) {
  let { x: ax, y: ay } = D.st === 'boat' && S.mode === 'play' ? axis() : { x: 0, y: 0 };
  if (B.goto && (ax || ay || D.st !== 'boat')) B.goto = null;
  if (B.goto && S.mode === 'play') {
    const dx = B.goto.x - B.x, dz = B.goto.z - B.z, dist = Math.hypot(dx, dz);
    if (dist < 1.6) B.goto = null;
    else {
      let da = Math.atan2(dx, dz) - B.ang; da = Math.atan2(Math.sin(da), Math.cos(da));
      ax = clamp(-da * 2.5, -1, 1); ay = Math.abs(da) < 1.1 ? clamp(dist / 6, 0.35, 1) : 0.12;
      if (B.v > dist * 0.9) ay = -0.7;
    }
  }
  // ráfaga: Shift (o doble clic) mientras avanzas; se agota y se recarga
  const want = (K.ShiftLeft || K.ShiftRight || (B.goto && B.goto.fast)) && D.st === 'boat' && S.mode === 'play' && ay > 0.2;
  if (B.gust <= 0.01) B.tired = true; else if (B.gust > 0.35) B.tired = false;
  const sprint = want && !B.tired;
  if (sprint && !B.sprinting) TEL.log('gust'); B.sprinting = sprint;
  B.gust = clamp(B.gust + (sprint ? -dt / 3.4 : B.gustCd <= 0 ? dt / 5.5 : 0), 0, 1); B.gustCd = sprint ? 0.9 : B.gustCd - dt;
  B.boost = lerp(B.boost, sprint ? 1 : 0, 1 - Math.exp(-(sprint ? 5 : 2.5) * dt)); A.wind(B.boost);
  const kg = totalWeight(), load = clamp(kg / 14, 0, 1.4), vmax = 5.4 * upVal('sail') * (1 - 0.28 * Math.min(load, 1)) * (1 + 0.85 * B.boost);
  B.v += (ay > 0 ? ay * 3.2 * (1 + 1.4 * B.boost) : ay * 4.5) * dt; B.v *= 1 - 0.65 * dt; B.v = clamp(B.v, -1.8, vmax);
  if (D.st !== 'boat') B.v *= 1 - 3 * dt;
  B.ang += -ax * dt * (0.7 + 0.6 * Math.min(1, Math.abs(B.v) / 3)) * (B.v < -0.1 ? -1 : 1);
  const nx = B.x + Math.sin(B.ang) * B.v * dt, nz = B.z + Math.cos(B.ang) * B.v * dt;
  const bowX = nx + Math.sin(B.ang) * 1.6 * Math.sign(B.v || 1), bowZ = nz + Math.cos(B.ang) * 1.6 * Math.sign(B.v || 1);
  if (hAt(bowX, bowZ) > -0.5 || hAt(nx, nz) > -0.55) { B.goto = null; if (Math.abs(B.v) > 0.8) { A.play('bump'); B.bump = 1; toast('¡Encallas! Da marcha atrás (S).'); } B.v *= -0.25; }
  else if (Math.abs(nx) > EDGE - 3 || Math.abs(nz) > EDGE - 3) { B.v *= -0.3; if (Math.abs(B.v) > 0.3) toast('Más allá, el diorama termina.'); }
  else { B.x = nx; B.z = nz; }
  B.bump = Math.max(0, B.bump - dt * 2);
  const w = waveJS(B.x, B.z, T), wx = waveJS(B.x + 0.6, B.z, T) - waveJS(B.x - 0.6, B.z, T), wz = waveJS(B.x, B.z + 0.6, T) - waveJS(B.x, B.z - 0.6, T);
  B.y = w - 0.04 - 0.13 * Math.min(load, 1.4);
  B.roll = lerp(B.roll, wx * 1.2 * Math.cos(B.ang) - wz * Math.sin(B.ang) * 1.2 + ax * Math.min(1, Math.abs(B.v) / 4) * 0.12 + Math.sin(T * 24) * B.bump * 0.05, 1 - Math.exp(-5 * dt));
  B.pitch = lerp(B.pitch, -(wz * Math.cos(B.ang) + wx * Math.sin(B.ang)) * 1.2 - B.v * 0.012 - B.boost * 0.07, 1 - Math.exp(-5 * dt));
  boat.g.position.set(B.x, B.y, B.z); boat.g.rotation.set(0, B.ang, 0); boat.body.rotation.set(B.pitch, 0, B.roll);
  boat.flagUpdate(T, Math.abs(B.v));
  B.wake -= dt;
  B.spray -= dt;
  if (B.boost > 0.3 && B.v > 3 && B.spray <= 0) { B.spray = 0.03; for (const s of [-1, 1]) foam.spawn({ x: B.x + Math.sin(B.ang) * 1.3 + Math.cos(B.ang) * 0.35 * s, z: B.z + Math.cos(B.ang) * 1.3 - Math.sin(B.ang) * 0.35 * s, s0: 0.5 + rnd() * 0.4, dx: Math.cos(B.ang) * s * 2.2, dz: -Math.sin(B.ang) * s * 2.2, max: 0.9 }); }
  if (Math.abs(B.v) > 0.7 && B.wake <= 0) { B.wake = 0.045 / (1 + B.boost); for (const s of [-1, 1]) foam.spawn({ x: B.x - Math.sin(B.ang) * 1.5 + Math.cos(B.ang) * 0.45 * s, z: B.z - Math.cos(B.ang) * 1.5 - Math.sin(B.ang) * 0.45 * s, s0: 0.6 + Math.abs(B.v) * 0.06, dx: Math.cos(B.ang) * s * 0.35, dz: -Math.sin(B.ang) * s * 0.35, max: 1.7 }); }
}
function updateDiver(dt) {
  const dv = boat.davit.getWorldPosition(vA);
  const hl = upVal('hose');
  if (D.st === 'down') {
    D.y -= 3.2 * dt; const fl = hAt(D.x, D.z) + 0.02;
    if (D.y <= fl) { D.y = fl; D.st = 'dive'; }
  } else if (D.st === 'dive') {
    D.air -= dt * (1 + Math.max(0, -D.y) / 14);
    const { x: ix, y: iy } = S.mode === 'play' ? axis() : { x: 0, y: 0 };
    const { f, r } = camBasis(); const kg = totalWeight();
    const sp = 2.3 * (1 - 0.25 * clamp(kg / 14, 0, 1));
    let mx = (f.x * iy + r.x * ix) * sp, mz = (f.y * iy + r.y * ix) * sp;
    if (D.goto && (ix || iy)) D.goto = null;
    if (D.goto) {
      const gx = D.goto.x - D.x, gz = D.goto.z - D.z, gd = Math.hypot(gx, gz); D.goto.t -= dt;
      if (gd < (D.goto.it ? 0.9 : 0.25) || D.goto.t <= 0) {
        const it = D.goto.it; D.goto = null;
        if (it && WI.includes(it) && Math.hypot(it.x - D.x, it.z - D.z) < 1.5) { if (it.buried) dig = { it, t: 0, auto: true }; else pickup(it); }
      } else { mx = (gx / gd) * sp; mz = (gz / gd) * sp; }
    }
    if (D.bite > 0) { mx += D.vx; mz += D.vz; D.vx *= 1 - 3 * dt; D.vz *= 1 - 3 * dt; }
    let nx = D.x + mx * dt, nz = D.z + mz * dt;
    const dd = Math.hypot(nx - dv.x, nz - dv.z);
    if (dd > hl) { nx = dv.x + ((nx - dv.x) / dd) * hl; nz = dv.z + ((nz - dv.z) / dd) * hl; }
    if (hAt(nx, nz) < -0.75) { D.x = nx; D.z = nz; }
    const moving = Math.hypot(mx, mz) > 0.1;
    D.walk += moving ? dt * 9 : 0;
    D.y = lerp(D.y, hAt(D.x, D.z) + 0.02 + Math.abs(Math.sin(D.walk)) * 0.06, 1 - Math.exp(-10 * dt));
    if (moving) diver.g.rotation.y = lerp(diver.g.rotation.y, Math.atan2(mx, mz), 0.2);
    if (D.air <= 0) forcedAscent('Te quedas sin aire y la tripulación te iza a bordo.');
    if (D.air < upVal('air') * 0.25 && Math.floor(T * 1.2) !== Math.floor((T - dt) * 1.2)) A.play('warn');
    if (D.air < upVal('air') * 0.3 && !D.warned) { D.warned = true; toast('¡Queda poco aire! Pulsa Espacio para subir o perderás lo último que cogiste.', 'bad'); }
  } else if (D.st === 'up') {
    D.x = lerp(D.x, dv.x, 1 - Math.exp(-2 * dt)); D.z = lerp(D.z, dv.z, 1 - Math.exp(-2 * dt)); D.y += 3.6 * dt;
    if (D.y >= dv.y - 0.2) { TEL.log('dive_end', { dur: TEL.diveSecs(), n: D.last.length, why: D.why || 'up' }); D.st = 'boat'; diver.g.visible = false; anchorMesh.visible = false; A.under(false); A.play('splash'); D.air = upVal('air'); updateHUD(true); }
  }
  dRing.visible = dArrow.visible = D.st === 'dive' || D.st === 'down';
  if (dRing.visible) { const fl = hAt(D.x, D.z); dRing.position.set(D.x, fl + 0.06, D.z); const pz = 1 + 0.12 * Math.sin(T * 4); dRing.scale.setScalar(pz); dRing.material.color.set(D.air < upVal('air') * 0.25 ? '#ff7a5c' : '#7fe0d4');
    dArrow.position.set(D.x, D.y + 1.85 + Math.sin(T * 3) * 0.15, D.z); }
  if (D.st !== 'boat') {
    diver.g.position.set(D.x, D.y, D.z);
    diver.legs[0].rotation.x = Math.sin(D.walk) * 0.5; diver.legs[1].rotation.x = -Math.sin(D.walk) * 0.5;
    const back = diver.g.localToWorld(vB.set(0, 0.5, -0.18));
    const mid = new THREE.Vector3((dv.x + back.x) / 2, Math.min(dv.y, back.y) - 0.6 - Math.hypot(dv.x - back.x, dv.z - back.z) * 0.08, (dv.z + back.z) / 2);
    const curve = new THREE.CatmullRomCurve3([dv.clone(), new THREE.Vector3(dv.x, dv.y - 0.6, dv.z), mid, back.clone()]);
    hose.geometry.dispose(); hose.geometry = new THREE.TubeGeometry(curve, 36, 0.035, 5, false); hose.visible = true;
    D.bub -= dt;
    if (D.bub <= 0 && D.y < -0.3) { D.bub = rr(0.08, 0.3); bubbles.spawn({ x: D.x + rr(-0.1, 0.1), y: D.y + 0.95, z: D.z + rr(-0.1, 0.1), s0: rr(0.6, 1.4), max: 99 }); if (rnd() < 0.15) A.play('bubble'); }
  } else hose.visible = false;
}
function updatePools(dt) {
  for (let i = 0; i < foam.p.length; i++) {
    const p = foam.p[i];
    if (p.life > 0) { p.age += dt; p.x += p.dx * dt; p.z += p.dz * dt; const k = p.age / p.max; if (k >= 1) p.life = 0; const s = p.life ? p.s0 * (0.6 + k * 1.4) * (1 - k) : 0; foam.m4.makeScale(s, 1, s).setPosition(p.x, waveJS(p.x, p.z, T) + 0.03, p.z); foam.im.setMatrixAt(i, foam.m4); }
  }
  foam.im.instanceMatrix.needsUpdate = true;
  for (let i = 0; i < bubbles.p.length; i++) {
    const p = bubbles.p[i];
    if (p.life > 0) { p.age += dt; p.y += dt * (1.6 + p.s0 * 0.5); p.x += Math.sin(p.age * 6 + i) * dt * 0.2; if (p.y > 0) p.life = 0; const s = p.life ? p.s0 : 0; bubbles.m4.makeScale(s, s, s).setPosition(p.x, p.y, p.z); bubbles.im.setMatrixAt(i, bubbles.m4); }
  }
  bubbles.im.instanceMatrix.needsUpdate = true;
}
function updateItems(dt) {
  const n = U.uNight.value;
  for (const it of WI) {
    const inWin = Math.abs(it.x - CEN.x) < HALF - 0.3 && Math.abs(it.z - CEN.z) < HALF - 0.3;
    it.sonar = Math.max(0, it.sonar - dt);
    if (it.hidden || !inWin) { it.gl.visible = false; continue; }
    it.gl.visible = true;
    const depth = -it.y, vis = (it.buried ? 0.15 : 1) * (0.55 + 0.45 * U.uCaus.value) * (1 - smooth(4, 12, depth) * 0.6) + n * 0.4;
    const tw = Math.pow(Math.max(0, Math.sin(T * 1.7 + it.ph)), 6);
    const so = it.sonar > 0 ? 0.6 + 0.4 * Math.sin(T * 8) : 0;
    it.gl.material.opacity = clamp(tw * vis + so, 0, 1);
    it.gl.scale.setScalar(0.7 + tw * 0.8 + so * 0.6);
    if (!it.buried) it.g.position.y = it.y + 0.02 + Math.sin(T * 0.8 + it.ph) * 0.015;
  }
}
function updateCreatures(dt) {
  koi.forEach((k, i) => {
    const r = i ? 6.5 : 9.5, sp = i ? -0.16 : 0.12, a = T * sp + i * 2;
    const x = SITES.koi.x + Math.cos(a) * r, z = SITES.koi.z + Math.sin(a) * r * 0.85;
    k.position.set(x, -3.4 - i * 0.7 + Math.sin(T * 0.4 + i) * 0.3, z);
    k.rotation.y = Math.atan2(-Math.cos(a) * sp * 0.85, -Math.sin(a) * sp) - Math.PI / 2 + Math.PI;
    const tx = -Math.sin(a) * sp, tz = Math.cos(a) * sp * 0.85; k.rotation.y = Math.atan2(-tz, tx);
  });
  const dpos = D.st === 'dive' ? new THREE.Vector3(D.x, D.y + 0.5, D.z) : null;
  const s = serpent.update(dt, dpos);
  const close = dpos ? s.head.distanceTo(dpos) : 99;
  danger = lerp(danger, s.chase ? clamp(1 - close / 10, 0.2, 1) : 0, 1 - Math.exp(-3 * dt));
  if (s.chase && !serpent.warned) { serpent.warned = true; A.play('growl'); toast('Algo largo se mueve en la oscuridad de La Garganta…', 'bad'); }
  if (!s.chase) serpent.warned = false;
  if (dpos && close < 1.6 && serpent.cool <= 0) {
    serpent.cool = 7; S.stats.bites++; A.play('bite'); TEL.log('bite');
    D.air -= upVal('air') * 0.35; D.bite = 1; const dx = dpos.x - s.head.x, dz = dpos.z - s.head.z, l = Math.hypot(dx, dz) || 1; D.vx = (dx / l) * 6; D.vz = (dz / l) * 6;
    const lost = D.last.pop();
    if (lost && Inv.items.includes(lost)) { Inv.items.splice(Inv.items.indexOf(lost), 1); spawnItem(lost.id, D.x + dx / l * 3, D.z + dz / l * 3, { ex: lost.ex, inst: lost }); toast(`¡La serpiente te embiste! Se te cae ${itemName(lost)}.`, 'bad'); }
    else toast('¡La serpiente te embiste! Pierdes aire.', 'bad');
  }
  D.bite = Math.max(0, D.bite - dt);
  fishes.update(T, D.st === 'dive' ? { x: D.x, z: D.z } : null);
  birds.update(T);
  decor.beam.rotation.y = T * 0.6;
  for (const b of decor.buoys) { b.position.y = waveJS(b.position.x, b.position.z, T) - 0.12; b.rotation.z = Math.sin(T * 1.3 + b.position.x) * 0.1; }
}
function zoneAt(x, z) {
  if (inTrench(x, z) && hAt(x, z) < -8) return 'trench';
  for (const k of ['hole', 'statue', 'wreck', 'koi', 'ruins', 'port']) { const s = SITES[k]; if (Math.hypot(x - s.x, z - s.z) < s.r) return k; }
  return hAt(x, z) > -3.2 ? 'reef' : 'open';
}
const ZN = { reef: 'Arrecife de Nácar', open: 'Mar abierto' };
function updateZone() {
  const z = zoneAt(B.x, B.z);
  if (z !== curZone) {
    curZone = z; TEL.log('zone', { z: SITES[z] ? SITES[z].name : ZN[z] }); const name = SITES[z] ? SITES[z].name : ZN[z];
    if (SITES[z] && !S.sites.has(z)) { S.sites.add(z); if (S.mode === 'play' && T > 3) { toast(`Descubierto: ${name}`, 'gold'); A.play('bell'); if (z === 'hole') setTimeout(() => toast('Treinta metros de pozo. Cuanto más bajas, antes se acaba el aire: las repisas más hondas guardan lo mejor.'), 1800); } }
    drawPlaque(name, `${(-hAt(B.x, B.z)).toFixed(1).replace('.', ',')} m de fondo · ${B.z < 0 ? 'S' : 'N'} ${Math.abs(B.z).toFixed(0)} · ${B.x < 0 ? 'O' : 'E'} ${Math.abs(B.x).toFixed(0)}`);
    $('#zone').textContent = name;
  }
}
function updatePrompt() {
  if (S.mode !== 'play') { prompt(''); return; }
  if (D.st === 'dive') {
    const it = nearestItem();
    if (dig) prompt(`Excavando… <span class="pbar"><i style="width:${(dig.t / 1.1) * 100}%"></i></span>`);
    else if (it) prompt(it.buried ? '<kbd>E</kbd> mantener · Excavar el montículo' : `<kbd>E</kbd> Recoger · ${DEFS[it.id].n}`);
    else prompt('<kbd>Espacio</kbd> Subir al barco · busca destellos en el fondo');
  } else if (D.st === 'boat') {
    if (S.atPort) prompt('<kbd>E</kbd> Atracar en la Lonja');
    else if (-hAt(B.x, B.z) < 1.4) prompt('Muy poco fondo para bucear');
    else if (Math.abs(B.v) > 1.0) prompt('Frena (<kbd>S</kbd>) para fondear');
    else prompt('<kbd>Espacio</kbd> Echar el ancla y bucear');
  } else prompt('');
}
function updateCamera(dt) {
  const k = 1 - Math.exp(-4 * dt);
  if (S.mode === 'title') camS.azT += dt * 0.06;
  camS.az = lerp(camS.az, camS.azT, k); camS.el = lerp(camS.el, camS.elT, k); camS.zoom = lerp(camS.zoom, camS.zoomT, k);
  let tx = B.x + Math.sin(B.ang) * B.v * 0.35, tz = B.z + Math.cos(B.ang) * B.v * 0.35;
  if (D.st !== 'boat') { tx = (B.x + D.x) / 2; tz = (B.z + D.z) / 2; }
  // en el pozo, la vitrina se corta justo por el buzo: se ve la pared con sus repisas
  camS.cut = lerp(camS.cut, D.st !== 'boat' && !camS.cen && holeR(D.x, D.z) < 10 ? 1 : 0, 1 - Math.exp(-1.5 * dt));
  if (camS.cut > 0.001) { const off = HALF - 0.5; tx = lerp(tx, D.x - Math.sign(Math.sin(camS.az)) * off, camS.cut); tz = lerp(tz, D.z - Math.sign(Math.cos(camS.az)) * off, camS.cut); }
  CEN.x = lerp(CEN.x, tx, 1 - Math.exp(-3 * dt)); CEN.z = lerp(CEN.z, tz, 1 - Math.exp(-3 * dt));
  const LIM = EDGE - 3 - HALF + 1.8; CEN.x = clamp(CEN.x, -LIM, LIM); CEN.z = clamp(CEN.z, -LIM, LIM);
  camS.dz = lerp(camS.dz, D.st !== 'boat' && !camS.photo ? 1.4 : 1, 1 - Math.exp(-2.2 * dt));
  baseClock -= dt;
  if (baseClock <= 0) { baseClock = 0.2; let mn = 0; for (let i = 0; i <= 16; i++) for (let j = 0; j <= 16; j++) mn = Math.min(mn, hAt(CEN.x - HALF - 3 + (i / 16) * (WIN + 6), CEN.z - HALF - 3 + (j / 16) * (WIN + 6))); baseT = Math.min(mn - 1.8, -4.8); }
  camS.deep = lerp(camS.deep, 1 + Math.max(0, -baseY - 14) / 26, 1 - Math.exp(-2 * dt));
  baseY = lerp(baseY, baseT, 1 - Math.exp(-(baseT < baseY ? 12 : 1.5) * Math.max(dt, 0.05)));
  const fy = lerp(baseY * (0.45 + 0.1 * camS.cut), -1.5, smooth(0.9, 1.45, camS.el));
  const d = new THREE.Vector3(Math.sin(camS.az) * Math.cos(camS.el), Math.sin(camS.el), Math.cos(camS.az) * Math.cos(camS.el));
  cam.position.set(CEN.x, fy, CEN.z).addScaledVector(d, 120); cam.lookAt(CEN.x, fy, CEN.z);
  const base = camS.cen ? 19 : 22.5, hh = Math.max(base, 27 / aspect) / (camS.zoom * camS.dz) * camS.deep * (1 + 0.09 * B.boost);
  cam.left = -hh * aspect; cam.right = hh * aspect; cam.top = hh; cam.bottom = -hh; cam.updateProjectionMatrix();
  water.material.uniforms.uView.value.copy(d);
  post.blur.uniforms.uMax.value = lerp(8, 2, smooth(1.0, 1.45, camS.el)) * renderer.getPixelRatio() * (S.mode === 'photo' ? 1.3 : 1);
  post.blur.uniforms.uBand.value = lerp(0.12, 0.3, smooth(1.0, 1.45, camS.el));
  // estudio: todo lo físico del diorama acompaña al bloque
  setClip(CEN.x, CEN.z, HALF);
  walls.update(CEN.x, CEN.z, T, waveJS, baseY);
  water.position.set(CEN.x, 0, CEN.z);
  plinth.position.set(CEN.x, baseY - 0.9, CEN.z); trim.position.set(CEN.x, baseY - 0.03, CEN.z); floor.position.y = baseY - 1.8;
  floor.position.x = CEN.x; floor.position.z = CEN.z; floorU.uC.value.set(CEN.x, CEN.z); floorU.uP.value.set(CEN.x, CEN.z);
  const fx = Math.sin(camS.az), fz = Math.cos(camS.az);
  if (Math.abs(fx) > Math.abs(fz)) { plaque.position.set(CEN.x + Math.sign(fx) * (HALF + 0.71), baseY - 0.9, CEN.z); plaque.rotation.set(0, Math.sign(fx) * Math.PI / 2, 0); }
  else { plaque.position.set(CEN.x, baseY - 0.9, CEN.z + Math.sign(fz) * (HALF + 0.71)); plaque.rotation.set(0, fz > 0 ? 0 : Math.PI, 0); }
  key.position.set(CEN.x + KEYOFF.x, KEYOFF.y, CEN.z + KEYOFF.z); key.target.position.set(CEN.x, baseY * 0.5, CEN.z); key.target.updateMatrixWorld();
  rim.position.set(CEN.x + 25, 30, CEN.z - 35); rim.target.position.set(CEN.x, -5, CEN.z);
  water.material.uniforms.uSun.value.copy(KEYOFF).normalize();
  dust.position.set(CEN.x, 0, CEN.z);
}

function frame(now) {
  requestAnimationFrame(frame);
  const dt = Math.min((now - last) / 1000, 0.05); last = now; T += dt; U.uTime.value = T; post.fin.uniforms.uTime.value = T;
  const playing = S.mode === 'play' || S.mode === 'photo';
  if (S.mode !== 'title' && S.mode !== 'case' && S.mode !== 'log' && S.mode !== 'map' && S.mode !== 'win') {
    S.clock += dt / 420;
    if (S.clock >= 1) { S.clock -= 1; S.day++; newDay(); TEL.log('day'); toast(`Amanece el día ${S.day}. La Lonja tiene encargos nuevos.`); }
  }
  applyDay();
  if (S.mode !== 'case' && S.mode !== 'map') { updateBoat(dt); updateDiver(dt); }
  S.atPort = Math.hypot(B.x - DOCK_PT.x, B.z - DOCK_PT.z) < 5 && D.st === 'boat';
  if (dig) { if ((!K.KeyE && !dig.auto) || D.st !== 'dive' || S.mode !== 'play' || nearestItem() !== dig.it) dig = null; else { dig.t += dt; if (Math.random() < dt * 8) A.play('dig'); dig.it.mound.scale.setScalar(1 - dig.t / 1.3); if (dig.t >= 1.1) { const it = dig.it; it.buried = false; scene.remove(it.mound); it.mound = null; it.g.visible = true; dig = null; A.play('pick'); } } }
  updatePools(dt); updateCreatures(dt); updateItems(dt); updateBottles(dt); updateCamera(dt);
  A.mood({ under: D.st !== 'boat', depth: D.st !== 'boat' ? -D.y : 0, night: S.clock < 0.22 || S.clock > 0.86 });
  chartT -= dt; if (chartT <= 0 && playing) { chartT = 0.066; revT -= 1; if (revT <= 0) { revT = 4; reveal(B.x, B.z, 24); }
    if (S.pin && Math.hypot(S.pin.x - B.x, S.pin.z - B.z) < 5) { S.pin = null; A.play('bell'); }
    drawChart(mapO()); }
  sonarCd = Math.max(0, sonarCd - dt); sonarT += dt;
  tapT += dt; tapRing.material.opacity = Math.max(0, 0.9 - tapT * 1.1); tapRing.scale.setScalar(1 + tapT * 0.6);
  updatePortTag();
  if (S.mode !== 'title') { snapT -= dt; if (snapT <= 0) { snapT = 60; TEL.snapshot(Inv.items.reduce((v, i) => v + valueOf(i), 0)); } }
  sonarRing.scale.setScalar(1 + sonarT * 9); sonarRing.material.opacity = sonarT < 2.6 ? (1 - sonarT / 2.6) * 0.8 : 0; sonarRing.position.y = waveJS(sonarRing.position.x, sonarRing.position.z, T) + 0.05;
  respawnT -= dt; if (respawnT <= 0) { respawnT = 35; if (WI.filter((w) => w.common).length < 28) spawnCommon(B.x, B.z); }
  post.fin.uniforms.uDanger.value = danger + (D.st === 'dive' && D.air < upVal('air') * 0.2 ? 0.25 + 0.2 * Math.sin(T * 6) : 0);
  zoneT -= dt; if (zoneT <= 0) { zoneT = 0.4; updateZone(); }
  hudT -= dt; if (hudT <= 0 && playing) { hudT = 0.1; updateHUD(); updatePrompt(); }
  post.render(scene, cam);
}

// ---------- arranque ----------
initCase(); resizeInv(); initChart($('#map')); reveal(B.x, B.z, 34); reveal(PORT.x, PORT.z, 22);
let chartT = 0, revT = 0;
document.fonts.ready.then(() => { curZone = ''; updateZone(); });
updateZone(); updateCamera(0.016); updateHUD(true);
$('#loading').classList.add('done');
$('#title').classList.remove('hidden');
$('#start').addEventListener('click', () => {
  A.init(); A.play('bell'); TEL.log('start'); $('#title').classList.add('hidden'); $('#hud').classList.remove('hidden'); S.mode = 'play'; camS.azT = Math.round((camS.az - Math.PI / 4) / (Math.PI / 2)) * (Math.PI / 2) + Math.PI / 4; camS.zoomT = 1;
  setTimeout(() => toast('Haz clic en el agua para navegar. Sobre un destello, frena, echa el ancla (Espacio) y bucea.'), 900);
  setTimeout(() => toast('El astillero Medusa espera 6.000 doblones. Vende en la Lonja: sigue la etiqueta dorada.'), 4800);
  setTimeout(() => toast('Mantén Shift (o haz doble clic) para una ráfaga de viento. M abre la carta completa.'), 11000);
});
requestAnimationFrame(frame);

// depuración y capturas
window.__pecio = { seaSpot, rnd, BOT, MARKS, TEL, S, B, D, camS, Inv, WI, scene, water, walls, key, hemi, post, U, tp: (x, z) => { B.x = x; B.z = z; CEN.set(x, 0, z); }, give: (id, ex) => { const it = makeItem(id, ex); autoPlace(it); }, toast, openCase, closeCase, setClock: (c) => { S.clock = c; } };
