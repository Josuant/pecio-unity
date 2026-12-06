// Pecio — miniaturas: barco, buzo, tesoros, guardianes koi, la serpiente de La Garganta, peces, gaviotas
import * as THREE from 'three';
import { uw, clipPlanes, makeEnv } from './fx.js';
import { merge, T, jitter, rnd, rr, hAt, trenchLine, clamp, lerp } from './world.js';

function canvasTex(w, h, draw) {
  const c = document.createElement('canvas'); c.width = w; c.height = h; draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c); t.colorSpace = THREE.SRGBColorSpace; t.anisotropy = 4; return t;
}

// ---------- barco ----------
function hullGeo(L, W, D) {
  const NL = 20, NC = 14, pos = [], uv = [], idx = [];
  const prof = (t) => (t < 0.08 ? 0.8 + (t / 0.08) * 0.15 : t < 0.6 ? 0.95 + 0.05 * Math.sin(((t - 0.08) / 0.52) * Math.PI / 2) : Math.pow(Math.cos(((t - 0.6) / 0.4) * Math.PI / 2), 0.75));
  const top = (t) => 0.22 + 0.3 * t ** 3;
  for (let i = 0; i <= NL; i++) {
    const t = i / NL, z = (t - 0.5) * L, w = (W / 2) * Math.max(prof(t), 0.002), d = D * (1 - 0.3 * t * t);
    for (let j = 0; j <= NC; j++) { const a = (j / NC) * Math.PI; pos.push(-Math.cos(a) * w, top(t) - Math.pow(Math.sin(a), 0.6) * d, z); uv.push(t, j / NC); }
  }
  for (let i = 0; i < NL; i++) for (let j = 0; j < NC; j++) { const a = i * (NC + 1) + j, b = a + NC + 1; idx.push(a, a + 1, b, b, a + 1, b + 1); }
  const c0 = pos.length / 3; pos.push(0, top(0) - D * 0.5, -L / 2); uv.push(0, 0.5);
  for (let j = 0; j < NC; j++) idx.push(c0, j + 1, j);
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(uv, 2));
  g.setIndex(idx); g.computeVertexNormals();
  const dpos = [], duv = [], didx = [];
  for (let i = 0; i <= NL; i++) { const t = i / NL, z = (t - 0.5) * L, w = (W / 2) * Math.max(prof(t), 0.002) * 0.92, y = top(t) - 0.12; dpos.push(-w, y, z, w, y, z); duv.push(0, t, 1, t); }
  for (let i = 0; i < NL; i++) { const a = i * 2; didx.push(a, a + 2, a + 1, a + 1, a + 2, a + 3); }
  const dg = new THREE.BufferGeometry();
  dg.setAttribute('position', new THREE.Float32BufferAttribute(dpos, 3)); dg.setAttribute('uv', new THREE.Float32BufferAttribute(duv, 2));
  dg.setIndex(didx); dg.computeVertexNormals();
  return { hull: g, deck: dg, top };
}
const hullTex = () => canvasTex(512, 256, (x, w, h) => {
  const band = (a, b, c) => { x.fillStyle = c; x.fillRect(0, a * h, w, (b - a) * h); x.fillRect(0, (1 - b) * h, w, (b - a) * h); };
  band(0, 0.06, '#7a5233'); band(0.06, 0.2, '#2c7a78'); band(0.2, 0.3, '#efe7d8'); band(0.3, 0.5, '#b8432f');
  x.strokeStyle = 'rgba(0,0,0,.18)'; x.lineWidth = 1.2;
  for (let i = 1; i < 26; i++) { x.beginPath(); x.moveTo(0, (i / 26) * h); x.lineTo(w, (i / 26) * h); x.stroke(); }
  x.fillStyle = 'rgba(255,255,255,.06)'; for (let i = 0; i < 400; i++) x.fillRect(Math.random() * w, Math.random() * h, 6, 1);
});
const deckTex = () => canvasTex(128, 512, (x, w, h) => {
  x.fillStyle = '#c9a376'; x.fillRect(0, 0, w, h);
  for (let i = 0; i < 8; i++) { x.fillStyle = `hsl(32,${35 + (i % 3) * 6}%,${58 + (i % 2) * 5}%)`; x.fillRect((i / 8) * w + 1, 0, w / 8 - 2, h); }
  x.fillStyle = 'rgba(60,35,20,.55)'; for (let i = 0; i <= 8; i++) x.fillRect((i / 8) * w - 1, 0, 2, h);
  for (let i = 0; i < 20; i++) x.fillRect(((i % 8) / 8) * w, Math.random() * h, w / 8, 2);
});

export function buildBoat() {
  const g = new THREE.Group(), body = new THREE.Group(); g.add(body);
  const L = 3.4, W = 1.4, D = 0.78, { hull, deck, top } = hullGeo(L, W, D);
  const hullM = new THREE.Mesh(hull, uw(new THREE.MeshStandardMaterial({ map: hullTex(), roughness: 0.6, side: THREE.DoubleSide }), { clip: false }));
  const deckM = new THREE.Mesh(deck, uw(new THREE.MeshStandardMaterial({ map: deckTex(), roughness: 0.75 }), { clip: false }));
  body.add(hullM, deckM);
  const P = [];
  P.push([new THREE.BoxGeometry(0.9, 0.58, 0.82), T(0, top(0.25) + 0.17, -0.58), '#efe6d6']);
  P.push([new THREE.BoxGeometry(1.06, 0.09, 0.98), T(0, top(0.25) + 0.5, -0.58, 0.04, 0, 0), '#2c7a78']);
  P.push([new THREE.BoxGeometry(0.3, 0.42, 0.04), T(0, top(0.25) + 0.12, -0.16), '#6b4528']);
  for (const sx of [-1, 1]) P.push([new THREE.BoxGeometry(0.04, 0.2, 0.3), T(sx * 0.455, top(0.25) + 0.25, -0.6), '#284c5e']);
  P.push([new THREE.CylinderGeometry(0.045, 0.055, 2.7, 8), T(0, top(0.65) + 1.22, 0.55), '#8a6640']);
  P.push([new THREE.CylinderGeometry(0.03, 0.03, 1.4, 6), T(0, top(0.6) + 0.45, -0.12, Math.PI / 2, 0, 0), '#8a6640']);
  P.push([new THREE.CylinderGeometry(0.03, 0.03, 0.9, 6), T(0.62, top(0.5) + 0.32, 0.05), '#5b5b5b']);
  P.push([new THREE.CylinderGeometry(0.025, 0.025, 0.6, 6), T(0.88, top(0.5) + 0.74, 0.05, 0, 0, Math.PI / 2), '#5b5b5b']);
  P.push([new THREE.TorusGeometry(0.07, 0.025, 6, 12), T(1.15, top(0.5) + 0.68, 0.05, 0, Math.PI / 2, 0), '#c9a35a']);
  for (const [x, z] of [[-0.3, 1.0], [0.25, 1.05]]) P.push([new THREE.CylinderGeometry(0.14, 0.14, 0.34, 10), T(x, top(0.8) + 0.04, z), '#7a4a2a']);
  P.push([new THREE.BoxGeometry(0.38, 0.32, 0.38), T(-0.3, top(0.5) + 0.04, 0.1, 0, 0.3, 0), '#b08453']);
  P.push([new THREE.TorusGeometry(0.16, 0.05, 6, 14), T(0.05, top(0.9) - 0.02, 1.32, Math.PI / 2, 0, 0), '#d9c79a']);
  P.push([new THREE.TorusGeometry(0.16, 0.05, 6, 16), T(-0.47, top(0.25) + 0.2, -0.58, 0, Math.PI / 2, 0), '#e04b35']);
  // capitana
  P.push([new THREE.CylinderGeometry(0.1, 0.12, 0.34, 10), T(0.2, top(0.1) + 0.1, -1.3), '#24324a']);
  P.push([new THREE.CylinderGeometry(0.105, 0.105, 0.05, 10), T(0.2, top(0.1) + 0.16, -1.3), '#f4efe6']);
  P.push([new THREE.CylinderGeometry(0.115, 0.115, 0.05, 10), T(0.2, top(0.1) + 0.04, -1.3), '#f4efe6']);
  P.push([new THREE.SphereGeometry(0.09, 10, 8), T(0.2, top(0.1) + 0.36, -1.3), '#e2b48c']);
  P.push([new THREE.CylinderGeometry(0.06, 0.17, 0.13, 12), T(0.2, top(0.1) + 0.46, -1.31, -0.15, 0, 0), '#e9b52c']);
  P.push([new THREE.BoxGeometry(0.04, 0.04, 0.42), T(0, top(0) + 0.12, -1.75, -0.2, 0, 0), '#6b4528']);
  const det = new THREE.Mesh(merge(P), uw(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.7 }), { clip: false }));
  body.add(det);
  // vela
  const sg = new THREE.PlaneGeometry(1.3, 1.75, 8, 8); const sp = sg.attributes.position;
  for (let i = 0; i < sp.count; i++) { const x = sp.getX(i), y = sp.getY(i); sp.setZ(i, (1 - (x / 0.65) ** 2) * 0.22 * (1 - (y + 0.875) * 0.15)); }
  sg.computeVertexNormals(); sg.rotateY(Math.PI / 2);
  const sail = new THREE.Mesh(sg, new THREE.MeshStandardMaterial({ map: canvasTex(64, 64, (x) => { x.fillStyle = '#f3ead6'; x.fillRect(0, 0, 64, 64); x.fillStyle = '#c4623f'; x.fillRect(0, 44, 64, 5); x.fillRect(0, 52, 64, 3); }), roughness: 0.9, side: THREE.DoubleSide }));
  sail.position.set(0, top(0.6) + 1.32, -0.12); body.add(sail);
  // gallardete
  const fg = new THREE.PlaneGeometry(0.5, 0.2, 8, 1); fg.translate(0.25, 0, 0); fg.rotateY(Math.PI / 2);
  const flag = new THREE.Mesh(fg, new THREE.MeshStandardMaterial({ color: '#2c7a78', side: THREE.DoubleSide, roughness: 0.8 }));
  flag.position.set(0, top(0.65) + 2.52, 0.55); body.add(flag);
  const fbase = Float32Array.from(fg.attributes.position.array);
  // farol
  const lantern = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.16, 0.12), new THREE.MeshStandardMaterial({ color: '#ffe3a1', emissive: '#ffb347', emissiveIntensity: 0.4 }));
  lantern.position.set(0.38, top(0.25) + 0.64, -0.95); body.add(lantern);
  const light = new THREE.PointLight('#ffbf6a', 0, 9, 1.6); light.position.copy(lantern.position); light.position.y += 0.1; body.add(light);
  const davit = new THREE.Object3D(); davit.position.set(1.15, top(0.5) + 0.62, 0.05); body.add(davit);
  body.traverse((m) => { if (m.isMesh) { m.castShadow = true; m.receiveShadow = true; } });
  return {
    g, body, davit, light, lantern,
    flagUpdate(t, v) {
      const p = fg.attributes.position; for (let i = 0; i < p.count; i++) { const zz = fbase[i * 3 + 2]; p.setX(i, Math.sin(-zz * 9 + t * 9) * 0.05 * -zz * (1 + v * 0.1)); }
      p.needsUpdate = true;
    },
  };
}

// ---------- buzo de escafandra ----------
export function buildDiver() {
  const g = new THREE.Group();
  const brass = uw(new THREE.MeshStandardMaterial({ color: '#d0a047', metalness: 0.85, roughness: 0.28 }), { clip: false });
  const helmet = new THREE.Mesh(new THREE.SphereGeometry(0.22, 18, 14), brass); helmet.position.y = 0.78; g.add(helmet);
  const P = [];
  P.push([new THREE.CylinderGeometry(0.22, 0.24, 0.08, 14), T(0, 0.6, 0), '#c49a45']);
  P.push([new THREE.TorusGeometry(0.1, 0.025, 6, 16), T(0, 0.8, 0.2), '#a07a30']);
  P.push([new THREE.CircleGeometry(0.09, 14), T(0, 0.8, 0.215), '#1b3442']);
  for (const s of [-1, 1]) P.push([new THREE.CircleGeometry(0.05, 10), T(s * 0.21, 0.8, 0.02, 0, s * Math.PI / 2, 0), '#1b3442']);
  P.push([new THREE.CapsuleGeometry(0.15, 0.3, 4, 10), T(0, 0.38, 0), '#e6d3a1']);
  P.push([new THREE.BoxGeometry(0.3, 0.06, 0.24), T(0, 0.24, 0), '#7a3b22']);
  P.push([new THREE.BoxGeometry(0.22, 0.26, 0.1), T(0, 0.44, -0.15), '#9a7a3a']);
  for (const s of [-1, 1]) P.push([new THREE.CapsuleGeometry(0.05, 0.25, 3, 6), T(s * 0.2, 0.4, 0.03, 0.4, 0, s * 0.3), '#e6d3a1']);
  for (const s of [-1, 1]) P.push([new THREE.SphereGeometry(0.055, 8, 6), T(s * 0.25, 0.27, 0.1), '#7a5233']);
  const bodyM = new THREE.Mesh(merge(P), uw(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.75 }), { clip: false }));
  g.add(bodyM);
  const legs = [];
  for (const s of [-1, 1]) {
    const lg = new THREE.Mesh(merge([[new THREE.CapsuleGeometry(0.06, 0.16, 3, 6), T(0, -0.1, 0), '#e6d3a1'], [new THREE.BoxGeometry(0.11, 0.07, 0.18), T(0, -0.22, 0.03), '#2b2b2b']]), bodyM.material);
    lg.position.set(s * 0.08, 0.24, 0); g.add(lg); legs.push(lg);
  }
  const lamp = new THREE.Mesh(new THREE.SphereGeometry(0.06, 10, 8), new THREE.MeshBasicMaterial({ color: new THREE.Color(3.5, 2.6, 1.4) }));
  lamp.position.set(0, 1.02, 0.08); g.add(lamp);
  const pl = new THREE.PointLight('#ffd9a0', 6, 5, 1.6); pl.position.set(0, 1.0, 0.35); g.add(pl);
  g.scale.setScalar(1.45);
  g.traverse((m) => { if (m.isMesh) m.castShadow = true; });
  // silueta "rayos X": se ve aunque quede tapado por la estatua o el pecio
  const xray = new THREE.MeshBasicMaterial({ color: '#ffd27a', transparent: true, opacity: 0.4, depthWrite: false, depthFunc: THREE.GreaterDepth, fog: false });
  for (const m of [helmet, bodyM, ...legs]) { const c = new THREE.Mesh(m.geometry, xray); c.renderOrder = 5; m.add(c); }
  return { g, legs };
}

// ---------- tesoros ----------
const GEM = { rubi: '#d1123f', zafiro: '#2050d8', esmeralda: '#12a35a', perla: '#f4f1ea', perla_negra: '#2b2335' };
let MAP_TEX = null;
function mapTex() {
  if (MAP_TEX) return MAP_TEX;
  MAP_TEX = canvasTex(512, 256, (x, w, h) => {
    x.fillStyle = '#dcc795'; x.fillRect(0, 0, w, h);
    const gr = x.createRadialGradient(w / 2, h / 2, 40, w / 2, h / 2, 300); gr.addColorStop(0, 'rgba(0,0,0,0)'); gr.addColorStop(1, 'rgba(90,50,10,.45)'); x.fillStyle = gr; x.fillRect(0, 0, w, h);
    x.strokeStyle = '#5b3a1e'; x.lineWidth = 3; x.fillStyle = '#c9b07a';
    for (const [cx, cy, r] of [[90, 70, 34], [400, 60, 22], [260, 190, 16]]) { x.beginPath(); for (let a = 0; a <= 6.3; a += 0.3) { const rr2 = r * (0.8 + Math.sin(a * 3 + cx) * 0.2); x.lineTo(cx + Math.cos(a) * rr2, cy + Math.sin(a) * rr2); } x.closePath(); x.fill(); x.stroke(); }
    x.setLineDash([8, 7]); x.lineWidth = 3; x.beginPath(); x.moveTo(120, 95); x.bezierCurveTo(200, 200, 300, 40, 380, 170); x.stroke(); x.setLineDash([]);
    x.strokeStyle = '#a3201b'; x.lineWidth = 9; x.beginPath(); x.moveTo(365, 155); x.lineTo(395, 185); x.moveTo(395, 155); x.lineTo(365, 185); x.stroke();
    x.fillStyle = '#5b3a1e'; x.font = 'italic 22px Georgia'; x.fillText('La Garganta', 330, 228);
    x.strokeStyle = '#5b3a1e'; x.lineWidth = 2; x.beginPath(); x.arc(470, 210, 22, 0, 6.3); x.stroke(); x.beginPath(); x.moveTo(470, 182); x.lineTo(470, 238); x.moveTo(442, 210); x.lineTo(498, 210); x.stroke();
  });
  return MAP_TEX;
}
function lathe(points, seg = 20) { return new THREE.LatheGeometry(points.map(([r, y]) => new THREE.Vector2(r, y)), seg); }
const AMPH = [[0.001, 0], [0.1, 0], [0.14, 0.08], [0.3, 0.35], [0.36, 0.6], [0.32, 0.9], [0.2, 1.08], [0.1, 1.18], [0.1, 1.38], [0.14, 1.42], [0.12, 1.48], [0.001, 1.48]];

export function itemModel(id, ex = {}, world = false) {
  const W = world ? (m) => uw(m) : (m) => m;
  const S = (o) => W(new THREE.MeshStandardMaterial(o));
  const g = new THREE.Group();
  const add = (geo, mat, x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0) => { const m = new THREE.Mesh(geo, mat); m.position.set(x, y, z); m.rotation.set(rx, ry, rz); g.add(m); return m; };
  const gold = () => S({ color: '#f2c357', metalness: 0.9, roughness: 0.36 });
  const gem = (k, r = 0.3) => { const geo = new THREE.OctahedronGeometry(r, 0); geo.scale(1, 1.3, 1); return [geo, S({ color: GEM[k], metalness: 0.25, roughness: 0.05, flatShading: true, emissive: GEM[k], emissiveIntensity: 0.28 })]; };
  const pearlMat = (k) => S({ color: GEM[k], metalness: k === 'perla_negra' ? 0.6 : 0.1, roughness: 0.15, emissive: k === 'perla' ? '#333' : '#000' });
  const upright = new THREE.Group();
  switch (id) {
    case 'doblones': {
      const n = ex.count || 1, m = gold();
      for (let i = 0; i < n; i++) add(new THREE.CylinderGeometry(0.27, 0.27, 0.06, 22), m, (i % 2 ? 0.15 : -0.12) + rr(-0.03, 0.03), 0.03 + Math.floor(i / 2) * 0.065, (i % 2 ? 0.08 : -0.06), rr(-0.08, 0.08), 0, rr(-0.08, 0.08));
      if (n === 1) add(new THREE.CylinderGeometry(0.2, 0.2, 0.05, 18), m, 0.18, 0.16, 0.12, 1.2, 0.5, 0);
      break;
    }
    case 'perla': case 'perla_negra': {
      const sh = S({ color: '#ecc9b6', roughness: 0.6, side: THREE.DoubleSide });
      const hg = new THREE.SphereGeometry(0.4, 18, 8, 0, Math.PI * 2, Math.PI / 2, Math.PI / 2); hg.scale(1, 0.35, 1);
      add(hg, sh, 0, 0.14, 0); const tg = hg.clone(); add(tg, sh, 0, 0.18, -0.2, -2.2, 0, 0);
      add(new THREE.SphereGeometry(0.15, 20, 14), pearlMat(id), 0, 0.17, 0.04);
      break;
    }
    case 'rubi': case 'zafiro': case 'esmeralda': { const [geo, m] = gem(id, 0.32); add(geo, m, 0, 0.28, 0, 0.3, 0.4, 0.9); break; }
    case 'corona': {
      const m = gold(); const R = 0.78;
      const band = new THREE.Mesh(new THREE.CylinderGeometry(R, R * 0.94, 0.5, 30, 1, true), S({ color: '#e3b448', metalness: 0.95, roughness: 0.26, side: THREE.DoubleSide })); band.position.y = 0.25; g.add(band);
      add(new THREE.CylinderGeometry(R * 0.95, R * 0.9, 0.36, 30), S({ color: '#7a1426', roughness: 0.9 }), 0, 0.2, 0);
      for (let i = 0; i < 6; i++) { const a = (i / 6) * Math.PI * 2 + 0.26; add(new THREE.ConeGeometry(0.12, 0.42, 6), m, Math.sin(a) * R, 0.7, Math.cos(a) * R); add(new THREE.SphereGeometry(0.07, 10, 8), pearlMat('perla'), Math.sin(a) * R, 0.94, Math.cos(a) * R); }
      add(new THREE.TorusGeometry(R, 0.05, 6, 30), m, 0, 0.5, 0, Math.PI / 2);
      const gems = ex.g || [];
      [-0.6, 0, 0.6].forEach((a, k) => {
        const x = Math.sin(a) * (R + 0.02), z = Math.cos(a) * (R + 0.02);
        if (gems[k]) { const [geo, gm] = gem(gems[k], 0.13); add(geo, gm, x, 0.27, z, 0, a, 0); }
        else add(new THREE.SphereGeometry(0.08, 10, 8), S({ color: '#2a1d12', roughness: 0.9 }), x, 0.27, z);
      });
      break;
    }
    case 'idolo': {
      const jade = S({ color: '#3f9a72', roughness: 0.35, metalness: 0.05 });
      const bx = (w, h, d, x, y, z) => { const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), jade); m.position.set(x, y, z); upright.add(m); };
      bx(0.8, 0.22, 0.6, 0, 0.11, 0); bx(0.74, 0.3, 0.55, 0, 0.37, 0.02); bx(0.58, 0.55, 0.44, 0, 0.8, 0);
      bx(0.14, 0.45, 0.14, 0.36, 0.78, 0.08); bx(0.14, 0.45, 0.14, -0.36, 0.78, 0.08);
      bx(0.82, 0.6, 0.58, 0, 1.38, 0); bx(0.95, 0.2, 0.5, 0, 1.77, -0.02); bx(0.12, 0.3, 0.2, 0.47, 1.4, 0); bx(0.12, 0.3, 0.2, -0.47, 1.4, 0);
      const mouth = new THREE.Mesh(new THREE.BoxGeometry(0.34, 0.07, 0.04), S({ color: '#163a2b' })); mouth.position.set(0, 1.2, 0.3); upright.add(mouth);
      const p = ex.g || [];
      [-0.18, 0.18].forEach((x, k) => { const e = new THREE.Mesh(new THREE.SphereGeometry(0.085, 14, 10), p[k] ? pearlMat(p[k]) : S({ color: '#0d1f17', roughness: 0.9 })); e.position.set(x, 1.45, 0.29); upright.add(e); });
      upright.position.y = -0.9; const piv = new THREE.Group(); piv.add(upright); piv.rotation.x = -Math.PI / 2; piv.position.y = 0.3; g.add(piv);
      break;
    }
    case 'anfora': case 'anfora_inc': case 'anfora_cuello': case 'anfora_asa': case 'anfora_cuerpo': {
      const parts = id === 'anfora' ? ['anfora_cuello', 'anfora_asa', 'anfora_cuerpo'] : id === 'anfora_inc' ? ex.parts || [] : [id];
      const tc = S({ color: '#b9643d', roughness: 0.85, side: THREE.DoubleSide }); const dark = S({ color: '#2a1a14', roughness: 0.8 });
      const gap = id === 'anfora' ? 0 : 0.07;
      if (parts.includes('anfora_cuerpo')) { const m = new THREE.Mesh(lathe(AMPH.filter((p) => p[1] <= 1.08)), tc); upright.add(m); const b = new THREE.Mesh(new THREE.TorusGeometry(0.36, 0.025, 6, 24), dark); b.position.y = 0.6; b.rotation.x = Math.PI / 2; upright.add(b); }
      if (parts.includes('anfora_cuello')) { const m = new THREE.Mesh(lathe(AMPH.filter((p) => p[1] >= 1.08 || p[0] < 0.01).map((p) => [p[0], Math.max(p[1], 1.08)])), tc); m.position.y = gap; upright.add(m); }
      if (parts.includes('anfora_asa')) for (const s of [-1, 1]) { const m = new THREE.Mesh(new THREE.TorusGeometry(0.17, 0.045, 6, 12, Math.PI), tc); m.position.set(s * (0.2 + gap), 1.08, 0); m.rotation.z = s > 0 ? -Math.PI / 2 : Math.PI / 2; upright.add(m); }
      upright.position.y = -0.74; const piv = new THREE.Group(); piv.add(upright); piv.rotation.x = -Math.PI / 2; piv.position.y = 0.36; g.add(piv);
      break;
    }
    case 'carta': case 'carta_inc': case 'carta_a': case 'carta_b': case 'carta_c': {
      const parts = id === 'carta' ? ['carta_a', 'carta_b', 'carta_c'] : id === 'carta_inc' ? ex.parts || [] : [id];
      const full = id === 'carta'; const order = ['carta_a', 'carta_b', 'carta_c'];
      const pw = full ? 0.64 : 0.62;
      const n = parts.length;
      parts.slice().sort((a, b) => order.indexOf(a) - order.indexOf(b)).forEach((p, k) => {
        const i = order.indexOf(p), t = mapTex().clone(); t.needsUpdate = true; t.repeat.set(1 / 3, 1); t.offset.set(i / 3, 0);
        const geo = new THREE.BoxGeometry(pw, 0.02, pw * 1.5 * (full ? 0.98 : 1));
        const mats = [S({ color: '#cbb27e' }), S({ color: '#cbb27e' }), S({ map: t, roughness: 0.9 }), S({ color: '#bba06c' }), S({ color: '#cbb27e' }), S({ color: '#cbb27e' })];
        const m = new THREE.Mesh(geo, mats); m.position.set((k - (n - 1) / 2) * (pw + (full ? 0 : 0.04)), 0.02 + k * 0.004, 0); m.rotation.y = full ? 0 : (k - 1) * 0.06; g.add(m);
      });
      if (!full && n === 1) g.scale.setScalar(1.2);
      break;
    }
    case 'lingote': {
      const geo = new THREE.BoxGeometry(1.6, 0.36, 0.7); const p = geo.attributes.position;
      for (let i = 0; i < p.count; i++) if (p.getY(i) > 0) { p.setX(i, p.getX(i) * 0.84); p.setZ(i, p.getZ(i) * 0.7); }
      geo.computeVertexNormals(); add(geo, S({ color: '#d4dbe0', metalness: 0.95, roughness: 0.22 }), 0, 0.18, 0);
      break;
    }
    case 'mascara': {
      const m = gold();
      const face = new THREE.SphereGeometry(0.62, 28, 18, 0, Math.PI * 2, 0, Math.PI * 0.5); face.scale(0.9, 1.15, 0.45);
      const f = new THREE.Mesh(face, m); f.rotation.x = -Math.PI / 2; f.position.y = 0.02; g.add(f);
      const dark = S({ color: '#1d1410', roughness: 0.8 }), nacre = S({ color: '#e9f2f0', metalness: 0.3, roughness: 0.15, emissive: '#5ad6c8', emissiveIntensity: 0.25 });
      for (const sx of [-1, 1]) { add(new THREE.SphereGeometry(0.12, 14, 10), nacre, sx * 0.22, 0.28, -0.18).scale.set(1.25, 0.5, 0.8); add(new THREE.BoxGeometry(0.26, 0.04, 0.05), m, sx * 0.22, 0.3, -0.33, 0, 0, sx * 0.15); }
      add(new THREE.ConeGeometry(0.09, 0.28, 4), m, 0, 0.3, 0.02, Math.PI / 2, Math.PI / 4, 0);
      add(new THREE.BoxGeometry(0.3, 0.05, 0.06), dark, 0, 0.22, 0.3);
      const rays = new THREE.TorusGeometry(0.66, 0.05, 6, 36); add(rays, m, 0, 0.04, 0, Math.PI / 2, 0, 0);
      break;
    }
    case 'caliz': {
      const m = gold();
      upright.add(new THREE.Mesh(lathe([[0.001, 0], [0.32, 0], [0.32, 0.05], [0.1, 0.13], [0.07, 0.45], [0.12, 0.55], [0.09, 0.62], [0.3, 0.76], [0.4, 1.05], [0.42, 1.28], [0.38, 1.28], [0.34, 1.02], [0.001, 0.84]], 24), m));
      for (let i = 0; i < 4; i++) { const a = (i / 4) * 6.28; const r = new THREE.Mesh(new THREE.SphereGeometry(0.05, 8, 6), S({ color: '#d1123f', emissive: '#d1123f', emissiveIntensity: 0.3, roughness: 0.1 })); r.position.set(Math.sin(a) * 0.4, 1.02, Math.cos(a) * 0.4); upright.add(r); }
      upright.position.y = -0.64; const piv = new THREE.Group(); piv.add(upright); piv.rotation.x = -Math.PI / 2; piv.position.y = 0.36; g.add(piv);
      break;
    }
    case 'brujula': {
      const br = S({ color: '#c99a45', metalness: 0.9, roughness: 0.3 });
      add(new THREE.CylinderGeometry(0.42, 0.44, 0.14, 28), br, 0, 0.07, 0);
      add(new THREE.CylinderGeometry(0.36, 0.36, 0.02, 28), S({ color: '#efe6cf', roughness: 0.8 }), 0, 0.145, 0);
      add(new THREE.BoxGeometry(0.06, 0.02, 0.3), S({ color: '#c0392b' }), 0, 0.16, -0.14, 0, 0.5, 0);
      add(new THREE.BoxGeometry(0.06, 0.02, 0.3), S({ color: '#283238' }), 0, 0.16, 0.14, 0, 0.5, 0);
      add(new THREE.TorusGeometry(0.1, 0.03, 6, 14), br, 0, 0.1, -0.5, 0, 0, 0);
      add(new THREE.TorusGeometry(0.36, 0.03, 6, 28), br, 0, 0.15, 0, Math.PI / 2);
      break;
    }
    case 'concrecion': {
      const geo = new THREE.IcosahedronGeometry(0.85, 1); jitter(geo, 0.45, 1.8, 7); geo.scale(1, 0.55, 1);
      add(geo, S({ color: '#7d8670', roughness: 1, flatShading: true }), 0, 0.35, 0);
      const bm = S({ color: '#ddd6c5', roughness: 0.8 });
      for (let i = 0; i < 12; i++) { const a = i * 2.4, r = 0.3 + (i % 4) * 0.12; add(new THREE.ConeGeometry(0.07, 0.12, 6), bm, Math.cos(a) * r, 0.62 - r * 0.2, Math.sin(a) * r); }
      add(new THREE.CylinderGeometry(0.16, 0.16, 0.04, 14), gold(), 0.35, 0.58, 0.25, 0.9, 0, 0.3);
      add(new THREE.CylinderGeometry(0.12, 0.12, 0.3, 8), S({ color: '#6b4a3a', roughness: 0.9 }), -0.4, 0.5, -0.2, 0.6, 0, 1.2);
      break;
    }
    case 'bota': {
      const m = S({ color: '#5b3a25', roughness: 0.8 });
      const a = new THREE.Mesh(new THREE.CylinderGeometry(0.18, 0.2, 0.8, 12), m); a.position.y = 0.6; upright.add(a);
      const f = new THREE.Mesh(new THREE.BoxGeometry(0.34, 0.26, 0.62), m); f.position.set(0, 0.13, 0.16); upright.add(f);
      const s = new THREE.Mesh(new THREE.BoxGeometry(0.36, 0.06, 0.64), S({ color: '#2a2a2a' })); s.position.set(0, 0.03, 0.16); upright.add(s);
      upright.position.y = -0.55; const piv = new THREE.Group(); piv.add(upright); piv.rotation.x = -Math.PI / 2; piv.position.y = 0.3; g.add(piv);
      break;
    }
    case 'botella': {
      upright.add(new THREE.Mesh(lathe([[0.001, 0], [0.17, 0], [0.18, 0.05], [0.18, 0.7], [0.08, 0.95], [0.06, 1.2], [0.065, 1.28], [0.001, 1.28]], 18), S({ color: '#3f8a5a', roughness: 0.08, transparent: true, opacity: 0.6 })));
      const pp = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.07, 0.5, 10), S({ color: '#efe2bd', roughness: 0.9 })); pp.position.y = 0.42; upright.add(pp);
      const ck = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.055, 0.12, 10), S({ color: '#9a7046' })); ck.position.y = 1.3; upright.add(ck);
      upright.position.y = -0.64; const piv = new THREE.Group(); piv.add(upright); piv.rotation.x = -Math.PI / 2; piv.position.y = 0.2; g.add(piv);
      break;
    }
    case 'cofre': {
      const wood = S({ color: '#6e4024', roughness: 0.75 }), br = S({ color: '#caa04e', metalness: 0.9, roughness: 0.3 });
      add(new THREE.BoxGeometry(2.5, 0.85, 1.45), wood, 0, 0.43, 0);
      for (const x of [-0.95, 0, 0.95]) add(new THREE.BoxGeometry(0.12, 0.87, 1.47), br, x, 0.43, 0);
      add(new THREE.BoxGeometry(2.3, 0.08, 1.25), S({ color: '#ffcf5a', metalness: 0.8, roughness: 0.3, emissive: '#c08a10', emissiveIntensity: 0.4 }), 0, 0.84, 0);
      for (let i = 0; i < 10; i++) add(new THREE.CylinderGeometry(0.13, 0.13, 0.04, 12), gold(), rr(-1, 1), 0.9, rr(-0.5, 0.5), rr(-0.5, 0.5), 0, rr(-0.5, 0.5));
      for (const k of ['rubi', 'zafiro', 'esmeralda']) { const [geo, m] = gem(k, 0.12); add(geo, m, rr(-0.9, 0.9), 0.95, rr(-0.4, 0.4), 0.3, 0, 1); }
      const lid = new THREE.Group(); lid.position.set(0, 0.86, -0.72); g.add(lid);
      const lg = new THREE.CylinderGeometry(0.72, 0.72, 2.5, 14, 1, false, 0, Math.PI); lg.rotateZ(Math.PI / 2); lg.rotateX(Math.PI / 2);
      const lm = new THREE.Mesh(lg, wood); lm.position.z = 0.72; lm.scale.set(1, 0.6, 1); lid.add(lm);
      lid.rotation.x = -1.05;
      break;
    }
    default: add(new THREE.BoxGeometry(0.5, 0.5, 0.5), S({ color: '#f0f' }));
  }
  g.traverse((m) => { if (m.isMesh) { m.castShadow = true; } });
  return g;
}

// Icono 3D de cada tesoro para el maletín (iluminación de estudio, fondo transparente)
export class IconMaker {
  constructor(env) {
    this.cv = document.createElement('canvas');
    this.r = new THREE.WebGLRenderer({ canvas: this.cv, alpha: true, antialias: true, preserveDrawingBuffer: true });
    this.r.toneMapping = THREE.ACESFilmicToneMapping; this.r.toneMappingExposure = 1.05;
    this.scene = new THREE.Scene(); this.scene.environment = makeEnv(this.r, 2.6);
    this.scene.add(new THREE.HemisphereLight('#fff6e8', '#4a3b2e', 1.6));
    const k = new THREE.DirectionalLight('#fff1dc', 3.2); k.position.set(-3, 6, 4); this.scene.add(k);
    const rim = new THREE.DirectionalLight('#bfe8ff', 1.8); rim.position.set(4, 3, -5); this.scene.add(rim);
    this.cam = new THREE.OrthographicCamera(-1, 1, 1, -1, 0.1, 50);
    this.cache = new Map();
  }
  get(id, ex, w, h) {
    const key = id + JSON.stringify(ex || {});
    if (this.cache.has(key)) return this.cache.get(key);
    const m = itemModel(id, ex, false);
    const el = 0.95;
    const box = new THREE.Box3().setFromObject(m), size = box.getSize(new THREE.Vector3()), ctr = box.getCenter(new THREE.Vector3());
    const projH = size.z * Math.sin(el) + size.y * Math.cos(el);
    const s = 0.84 * Math.min(w / size.x, h / projH);
    m.scale.multiplyScalar(s); m.position.sub(ctr.multiplyScalar(s));
    this.scene.add(m);
    this.cam.left = -w / 2; this.cam.right = w / 2; this.cam.top = h / 2; this.cam.bottom = -h / 2; this.cam.updateProjectionMatrix();
    this.cam.position.set(0, Math.sin(el) * 10, Math.cos(el) * 10); this.cam.lookAt(0, 0, 0);
    const px = 96; this.r.setPixelRatio(1); this.r.setSize(w * px, h * px, false);
    this.r.setClearColor(0x000000, 0); this.r.render(this.scene, this.cam);
    const url = this.cv.toDataURL('image/png');
    this.scene.remove(m); m.traverse((o) => { if (o.isMesh) { o.geometry.dispose(); } });
    this.cache.set(key, url); return url;
  }
}

export function glintTexture() {
  return canvasTex(64, 64, (x) => {
    const g = x.createRadialGradient(32, 32, 0, 32, 32, 30); g.addColorStop(0, 'rgba(255,255,255,1)'); g.addColorStop(0.15, 'rgba(255,250,220,.7)'); g.addColorStop(1, 'rgba(255,240,200,0)');
    x.fillStyle = g; x.fillRect(0, 0, 64, 64);
    x.fillStyle = 'rgba(255,255,240,.9)'; x.fillRect(31, 2, 2, 60); x.fillRect(2, 31, 60, 2);
  });
}

// ---------- guardianes koi ----------
export function buildKoi(phase, seed) {
  const L = 7.9;
  const prof = [[0.001, 0], [0.2, 0.4], [0.48, 1.4], [0.66, 2.8], [0.74, 4.2], [0.64, 5.6], [0.42, 6.8], [0.16, 7.6], [0.001, 7.9]];
  const geo = lathe(prof, 18); geo.rotateZ(-Math.PI / 2); geo.translate(-L / 2, 0, 0); geo.scale(1, 0.72, 1);
  const tex = canvasTex(256, 512, (x, w, h) => {
    x.fillStyle = '#f3eee6'; x.fillRect(0, 0, w, h);
    let s = seed; const r = () => { s = (s * 16807) % 2147483647; return s / 2147483647; };
    for (let i = 0; i < 9; i++) { x.fillStyle = r() < 0.8 ? (r() < 0.5 ? '#e2471f' : '#ef6a2a') : '#1c1c1c'; x.beginPath(); x.ellipse(r() * w, (0.15 + r() * 0.8) * h, 20 + r() * 50, 30 + r() * 70, r() * 3, 0, 6.3); x.fill(); }
    for (let i = 0; i < 300; i++) { x.fillStyle = 'rgba(255,255,255,.12)'; x.beginPath(); x.arc(r() * w, r() * h, 3, 0, 6.3); x.fill(); }
  });
  const SW = `float sx=transformed.x; transformed.z+=sin(sx*0.55-uTime*2.0+${phase.toFixed(2)})*0.5*smoothstep(3.5,-5.5,sx);`;
  const mat = uw(new THREE.MeshStandardMaterial({ map: tex, roughness: 0.45 }), { vtx: SW });
  const finMat = uw(new THREE.MeshStandardMaterial({ color: '#f6e6da', roughness: 0.6, transparent: true, opacity: 0.8, side: THREE.DoubleSide }), { vtx: SW });
  const g = new THREE.Group();
  const body = new THREE.Mesh(geo, mat); g.add(body);
  const tail = new THREE.BufferGeometry();
  tail.setAttribute('position', new THREE.Float32BufferAttribute([-3.8, 0, 0, -5.9, 0.05, 1.5, -5.3, 0, 0, -3.8, 0, 0, -5.3, 0, 0, -5.9, 0.05, -1.5], 3)); tail.computeVertexNormals();
  g.add(new THREE.Mesh(tail, finMat));
  for (const s of [-1, 1]) { const f = new THREE.BufferGeometry(); f.setAttribute('position', new THREE.Float32BufferAttribute([1.8, -0.2, s * 0.6, 0.6, -0.25, s * 1.9, 0.9, -0.2, s * 0.6], 3)); f.computeVertexNormals(); g.add(new THREE.Mesh(f, finMat)); }
  const d = new THREE.BufferGeometry(); d.setAttribute('position', new THREE.Float32BufferAttribute([1.2, 0.5, 0, -1.8, 0.95, 0, -2.2, 0.35, 0], 3)); d.computeVertexNormals(); g.add(new THREE.Mesh(d, finMat));
  const eyeM = uw(new THREE.MeshStandardMaterial({ color: '#111', roughness: 0.2 }));
  for (const s of [-1, 1]) { const e = new THREE.Mesh(new THREE.SphereGeometry(0.09, 8, 6), eyeM); e.position.set(3.45, 0.12, s * 0.33); g.add(e); }
  g.traverse((m) => { if (m.isMesh) m.castShadow = true; });
  return g;
}

// ---------- la serpiente de La Garganta ----------
export class Serpent {
  constructor(scene) {
    this.n = 30; this.sp = 0.85;
    this.mat = uw(new THREE.MeshStandardMaterial({ color: '#ffffff', roughness: 0.55, metalness: 0.1 }));
    this.im = new THREE.InstancedMesh(new THREE.SphereGeometry(1, 14, 10), this.mat, this.n); this.im.castShadow = true; this.im.frustumCulled = false;
    this.pts = []; const x0 = 0, z0 = trenchLine(0);
    for (let i = 0; i < this.n; i++) { this.pts.push(new THREE.Vector3(x0 - i * this.sp, -10, z0)); const t = i / this.n; this.im.setColorAt(i, new THREE.Color().setHSL(0.48, 0.25, 0.12 + 0.06 * Math.sin(i * 1.3) + t * 0.05)); }
    scene.add(this.im);
    this.head = new THREE.Group();
    const dm = uw(new THREE.MeshStandardMaterial({ color: '#16292b', roughness: 0.5 }));
    const hg = new THREE.SphereGeometry(1.15, 16, 12); hg.scale(1.5, 0.8, 1.1);
    this.head.add(new THREE.Mesh(hg, dm));
    const jaw = new THREE.Mesh(hg.clone().scale(0.9, 0.6, 0.9), dm); jaw.position.set(0.3, -0.55, 0); this.head.add(jaw); this.jaw = jaw;
    this.eyeMat = uw(new THREE.MeshStandardMaterial({ color: '#ffe08a', emissive: '#ffcf4a', emissiveIntensity: 2.2 }), { caus: 0 });
    for (const s of [-1, 1]) { const e = new THREE.Mesh(new THREE.SphereGeometry(0.17, 10, 8), this.eyeMat); e.position.set(0.95, 0.35, s * 0.62); this.head.add(e); }
    const tm = uw(new THREE.MeshStandardMaterial({ color: '#efe9da', roughness: 0.4 }));
    for (let i = 0; i < 8; i++) { const a = (i / 7 - 0.5) * 1.6; const t = new THREE.Mesh(new THREE.ConeGeometry(0.07, 0.32, 5), tm); t.position.set(1.15 + Math.cos(a) * 0.4 - 0.4, -0.15, Math.sin(a) * 0.7); t.rotation.x = Math.PI; this.head.add(t); }
    this.head.traverse((m) => { if (m.isMesh) m.castShadow = true; });
    scene.add(this.head);
    this.t = 0; this.cool = 0; this.chase = false; this.m4 = new THREE.Matrix4();
  }
  update(dt, diver) {
    this.t += dt; this.cool = Math.max(0, this.cool - dt);
    const hp = this.pts[0];
    let target;
    this.chase = !!diver && this.cool <= 0 && diver.distanceTo(hp) < 11 && Math.abs(diver.z - trenchLine(diver.x)) < 12;
    if (this.chase) target = diver;
    else { const x = 5 + 48 * Math.sin(this.t * 0.06); target = new THREE.Vector3(x, -10.2 + 1.2 * Math.sin(this.t * 0.5), trenchLine(x) + 3 * Math.sin(this.t * 0.31)); if (this.cool > 0) target.y = -11; }
    const dir = target.clone().sub(hp); const dist = dir.length(); const spd = this.chase ? 3.1 : 2.2;
    if (dist > 0.05) hp.addScaledVector(dir.normalize(), Math.min(dist, spd * dt));
    hp.y = clamp(hp.y, hAt(hp.x, hp.z) + 0.9, -1.2);
    for (let i = 1; i < this.n; i++) { const a = this.pts[i - 1], b = this.pts[i]; const d = b.clone().sub(a); const l = d.length() || 1; b.copy(a).addScaledVector(d, this.sp / l); b.y = Math.max(b.y, hAt(b.x, b.z) + 0.5); }
    for (let i = 0; i < this.n; i++) {
      const p = this.pts[i], t = i / (this.n - 1), r = lerp(0.9, 0.16, Math.pow(t, 0.8)) * (1 + 0.08 * Math.sin(this.t * 3 - i * 0.6));
      this.m4.makeScale(r, r * 0.85, r).setPosition(p.x + Math.sin(this.t * 2.6 - i * 0.5) * 0.25 * t, p.y, p.z + Math.cos(this.t * 2.6 - i * 0.5) * 0.25 * t);
      this.im.setMatrixAt(i, this.m4);
    }
    this.im.instanceMatrix.needsUpdate = true;
    const fw = hp.clone().sub(this.pts[2]); this.head.position.copy(hp); this.head.rotation.set(0, Math.atan2(-fw.z, fw.x), Math.atan2(fw.y, Math.hypot(fw.x, fw.z)) * 0.6);
    this.jaw.rotation.z = this.chase ? -0.35 - Math.sin(this.t * 8) * 0.12 : -0.05;
    return { head: hp, chase: this.chase };
  }
}

// ---------- bancos de peces ----------
export class Fishes {
  constructor(scene, anchors) {
    const geo = merge([[new THREE.ConeGeometry(0.07, 0.32, 6), T(0, 0, 0, 0, 0, -Math.PI / 2), '#ffffff'], [new THREE.ConeGeometry(0.06, 0.12, 4), T(-0.2, 0, 0, 0, 0, Math.PI / 2, [1, 1, 0.3]), '#ffffff']]);
    this.per = 26; this.schools = anchors.map((a, i) => ({ a, c: new THREE.Vector3(a.x, 0, a.z), ph: i * 2.1, col: a.col }));
    const n = this.per * anchors.length;
    this.im = new THREE.InstancedMesh(geo, uw(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.5 })), n); this.im.castShadow = true; this.im.frustumCulled = false;
    this.f = []; for (let i = 0; i < n; i++) { this.f.push({ r: rr(0.6, 2.6), sp: rr(0.5, 0.9), y: rr(-0.6, 0.6), off: rnd() * 6.28 }); this.im.setColorAt(i, new THREE.Color(anchors[(i / this.per) | 0].col).offsetHSL(rr(-0.03, 0.03), 0, rr(-0.08, 0.08))); }
    scene.add(this.im); this.m4 = new THREE.Matrix4(); this.q = new THREE.Quaternion(); this.e = new THREE.Euler();
  }
  update(t, scare) {
    this.schools.forEach((s, si) => {
      s.c.x = s.a.x + Math.sin(t * 0.07 + s.ph) * 6; s.c.z = s.a.z + Math.cos(t * 0.05 + s.ph) * 6;
      s.c.y = Math.min(hAt(s.c.x, s.c.z) + 2.2, -1.2);
      for (let k = 0; k < this.per; k++) {
        const i = si * this.per + k, F = this.f[i], a = t * F.sp + F.off;
        let x = s.c.x + Math.cos(a) * F.r * 1.6, z = s.c.z + Math.sin(a) * F.r, y = s.c.y + F.y + Math.sin(t * 2 + F.off) * 0.15;
        if (scare) { const dx = x - scare.x, dz = z - scare.z, d = Math.hypot(dx, dz); if (d < 3) { x += (dx / d) * (3 - d); z += (dz / d) * (3 - d); } }
        this.e.set(0, -Math.atan2(Math.cos(a) * F.r, -Math.sin(a) * F.r * 1.6), Math.sin(t * 6 + F.off) * 0.15); this.q.setFromEuler(this.e);
        this.m4.compose(new THREE.Vector3(x, y, z), this.q, new THREE.Vector3(1, 1, 1)); this.im.setMatrixAt(i, this.m4);
      }
    });
    this.im.instanceMatrix.needsUpdate = true;
  }
}

// ---------- gaviotas ----------
export class Birds {
  constructor(scene, centers) {
    this.b = [];
    const mat = uw(new THREE.MeshStandardMaterial({ color: '#f6f3ee', roughness: 0.7, side: THREE.DoubleSide }));
    const tip = uw(new THREE.MeshStandardMaterial({ color: '#2d2d2d', side: THREE.DoubleSide }));
    for (let i = 0; i < 14; i++) {
      const g = new THREE.Group(); const c = centers[i % centers.length];
      const body = new THREE.Mesh(new THREE.CapsuleGeometry(0.06, 0.22, 3, 6), mat); body.rotation.z = Math.PI / 2; g.add(body);
      const wings = [];
      for (const s of [-1, 1]) {
        const w = new THREE.Group(); const wg = new THREE.PlaneGeometry(0.16, 0.5); wg.rotateX(-Math.PI / 2); wg.translate(0, 0, s * 0.25);
        w.add(new THREE.Mesh(wg, mat)); const tg = new THREE.PlaneGeometry(0.1, 0.12); tg.rotateX(-Math.PI / 2); tg.translate(0, 0.001, s * 0.46); w.add(new THREE.Mesh(tg, tip));
        g.add(w); wings.push([w, s]);
      }
      g.traverse((m) => { if (m.isMesh) m.castShadow = true; });
      scene.add(g); this.b.push({ g, wings, c, r: rr(5, 13), sp: rr(0.25, 0.45) * (i % 2 ? 1 : -1), ph: rnd() * 6.28, y: rr(3.5, 6) });
    }
  }
  update(t) {
    for (const B of this.b) {
      const a = t * B.sp + B.ph, x = B.c.x + Math.cos(a) * B.r, z = B.c.z + Math.sin(a) * B.r * 0.8;
      B.g.position.set(x, B.y + Math.sin(t * 0.8 + B.ph) * 0.4, z);
      B.g.rotation.set(Math.sign(B.sp) * 0.25, -Math.atan2(Math.cos(a) * B.sp, -Math.sin(a) * B.sp), 0);
      const fl = Math.sin(t * 7 + B.ph) * 0.55; for (const [w, s] of B.wings) w.rotation.x = -s * fl;
    }
  }
}

// ---------- pool de partículas planas (estela, burbujas) ----------
export class Pool {
  constructor(scene, geo, mat, n, order) { this.im = new THREE.InstancedMesh(geo, mat, n); this.im.frustumCulled = false; this.im.renderOrder = order; scene.add(this.im); this.p = []; for (let i = 0; i < n; i++) this.p.push({ life: 0 }); this.m4 = new THREE.Matrix4(); this.i = 0; this.zero(); }
  zero() { const z = new THREE.Matrix4().makeScale(0, 0, 0); for (let i = 0; i < this.p.length; i++) this.im.setMatrixAt(i, z); this.im.instanceMatrix.needsUpdate = true; }
  spawn(o) { const p = this.p[this.i]; this.i = (this.i + 1) % this.p.length; Object.assign(p, { life: 1, age: 0 }, o); }
}
