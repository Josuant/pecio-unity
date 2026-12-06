// Pecio — el mundo: relieve, cortes de la vitrina, arrecife, islas, Coloso y pecio
import * as THREE from 'three';
import { uw, U, waterWallMat } from './fx.js';

export const WIN = 34, HALF = 17, BASE = -13, WH = 120, GN = 241, EDGE = 104;
export const clamp = (v, a, b) => (v < a ? a : v > b ? b : v);
export const lerp = (a, b, t) => a + (b - a) * t;
export const smooth = (a, b, x) => { const t = clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); };
let _s = 12345;
export const rnd = () => { _s = (_s * 16807) % 2147483647; return (_s - 1) / 2147483646; };
export const rr = (a, b) => a + (b - a) * rnd();

export function hash2(x, y) {
  let h = (Math.imul(x | 0, 374761393) + Math.imul(y | 0, 668265263)) | 0;
  h = Math.imul(h ^ (h >>> 13), 1274126177); h ^= h >>> 16; return (h >>> 0) / 4294967296;
}
export function vnoise(x, y) {
  const xi = Math.floor(x), yi = Math.floor(y), xf = x - xi, yf = y - yi;
  const u = xf * xf * (3 - 2 * xf), v = yf * yf * (3 - 2 * yf);
  const a = hash2(xi, yi), b = hash2(xi + 1, yi), c = hash2(xi, yi + 1), d = hash2(xi + 1, yi + 1);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
export function fbm(x, y, o = 5) { let s = 0, a = 0.5, f = 1, n = 0; for (let i = 0; i < o; i++) { s += a * vnoise(x * f, y * f); n += a; f *= 2.03; a *= 0.5; } return s / n; }

// ---------- Geografía ----------
export const ISLANDS = [
  { x: 10, z: 12, r: 9, h: 1.8 },   // Puerto Albor
  { x: 58, z: 44, r: 6, h: 1.2 },   // Isla de las Columnas
  { x: -72, z: -4, r: 5, h: 1.4 },
  { x: -18, z: 72, r: 4.5, h: 1.0 },
  { x: 72, z: -58, r: 3, h: 0.8 },
];
export const SITES = {
  port: { x: 4, z: 6, r: 22, name: 'Puerto Albor' },
  statue: { x: -36, z: -34, r: 16, name: 'El Coloso Dormido' },
  wreck: { x: 40, z: -30, r: 14, name: 'La Garza de Plata' },
  koi: { x: -48, z: 38, r: 16, name: 'Laguna de los Guardianes' },
  ruins: { x: 58, z: 44, r: 14, name: 'Isla de las Columnas' },
  trench: { x: 5, z: -70, r: 0, name: 'La Garganta' },
  hole: { x: 78, z: 2, r: 13, name: 'El Pozo Azul' },
};
export const HOLE = SITES.hole;
// repisas del pozo: radio efectivo -> profundidad
export const HOLE_LEDGES = [[2.6, -32], [4.6, -25], [6.6, -18], [8.6, -11]];
export function holeR(x, z) { const d = Math.hypot(x - HOLE.x, z - HOLE.z), a = Math.atan2(z - HOLE.z, x - HOLE.x); return d + 0.9 * Math.sin(a * 3 + d * 0.25); }
export const trenchLine = (x) => -70 + 9 * Math.sin(x * 0.05);
export function inTrench(x, z) { return x > -62 && x < 72 && Math.abs(z - trenchLine(x)) < 11; }

export function height(x, z) {
  let h = -5.6 + (fbm(x * 0.03 + 11, z * 0.03 - 7) - 0.5) * 7.5;
  h += (fbm(x * 0.17 + 40, z * 0.17) - 0.5) * 1.1;
  const flat = (s, r, y) => { const d = Math.hypot(x - s.x, z - s.z); const k = 1 - smooth(r * 0.5, r, d); h = lerp(h, y + (fbm(x * 0.2, z * 0.2) - 0.5) * 0.8, k); };
  flat(SITES.statue, 17, -7); flat(SITES.wreck, 15, -8.4); flat(SITES.koi, 16, -6.2);
  if (x > -75 && x < 85) {
    const dz = Math.abs(z - trenchLine(x));
    const k = (1 - smooth(5, 14, dz)) * smooth(-72, -52, x) * (1 - smooth(62, 82, x));
    h = lerp(h, -12.2 + fbm(x * 0.1, z * 0.1) * 1.2, k);
  }
  for (const I of ISLANDS) {
    const d = Math.hypot(x - I.x, z - I.z);
    const shelf = 1 - smooth(I.r * 1.1, I.r * 2.7, d);
    if (shelf > 0) h = lerp(h, Math.max(h, -2.0 + (fbm(x * 0.3, z * 0.3) - 0.5) * 1.4), shelf);
    const top = I.h * (1 - (d / I.r) ** 2) + (d < I.r ? (fbm(x * 0.25 + 3, z * 0.25) - 0.5) * 0.6 : 0);
    h = Math.max(h, top);
  }
  if (Math.hypot(x - HOLE.x, z - HOLE.z) < 15) {
    const r = holeR(x, z); let y = null;
    for (const [R, Y] of HOLE_LEDGES) if (r < R) { y = Y + (fbm(x * 0.5, z * 0.5) - 0.5) * 0.5; break; }
    if (y === null) y = lerp(-11, h, smooth(8.6, 13.5, r));
    h = Math.min(h, y);
  }
  const e = Math.max(Math.abs(x), Math.abs(z));
  h = lerp(h, -12, smooth(EDGE - 6, WH, e));
  return clamp(h, -33, 4);
}

export const HG = new Float32Array(GN * GN);
for (let iz = 0; iz < GN; iz++) for (let ix = 0; ix < GN; ix++) HG[iz * GN + ix] = height(ix - WH, iz - WH);

// Altura exacta de la malla (misma triangulación que el terreno)
export function hAt(x, z) {
  const fx0 = clamp(x + WH, 0, GN - 1.001), fz0 = clamp(z + WH, 0, GN - 1.001);
  const ix = fx0 | 0, iz = fz0 | 0, fx = fx0 - ix, fz = fz0 - iz;
  const a = HG[iz * GN + ix], d = HG[iz * GN + ix + 1], b = HG[(iz + 1) * GN + ix], c = HG[(iz + 1) * GN + ix + 1];
  return fx + fz <= 1 ? a + (d - a) * fx + (b - a) * fz : c + (b - c) * (1 - fx) + (d - c) * (1 - fz);
}

export function heightTexture() {
  const data = new Uint8Array(GN * GN * 4);
  for (let i = 0; i < GN * GN; i++) { const v = clamp((HG[i] + 34) / 38, 0, 1) * 255; data[i * 4] = v; data[i * 4 + 3] = 255; }
  const t = new THREE.DataTexture(data, GN, GN, THREE.RGBAFormat);
  t.magFilter = THREE.LinearFilter; t.minFilter = THREE.LinearFilter; t.needsUpdate = true;
  return t;
}

// ---------- utilidades de modelado ----------
export const C = (h) => new THREE.Color(h);
export function T(x = 0, y = 0, z = 0, rx = 0, ry = 0, rz = 0, s = 1) {
  const sc = typeof s === 'number' ? new THREE.Vector3(s, s, s) : new THREE.Vector3(s[0], s[1], s[2]);
  return new THREE.Matrix4().compose(new THREE.Vector3(x, y, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(rx, ry, rz)), sc);
}
// Fusiona piezas [geometría, matriz, color] en una sola geometría con colores por vértice
export function merge(parts) {
  const pos = [], nor = [], col = [], uvs = [];
  for (const [g0, m, c0] of parts) {
    const g = g0.index ? g0.toNonIndexed() : g0.clone();
    g.applyMatrix4(m);
    if (!g.attributes.normal) g.computeVertexNormals();
    const P = g.attributes.position.array, N = g.attributes.normal.array, UV = g.attributes.uv ? g.attributes.uv.array : null;
    const c = c0 instanceof THREE.Color ? c0 : new THREE.Color(c0 ?? '#ffffff');
    const VC = g.attributes.color ? g.attributes.color.array : null;
    for (let i = 0; i < P.length / 3; i++) {
      pos.push(P[3 * i], P[3 * i + 1], P[3 * i + 2]); nor.push(N[3 * i], N[3 * i + 1], N[3 * i + 2]);
      if (VC) col.push(VC[3 * i] * c.r, VC[3 * i + 1] * c.g, VC[3 * i + 2] * c.b); else col.push(c.r, c.g, c.b);
      uvs.push(UV ? UV[2 * i] : 0, UV ? UV[2 * i + 1] : 0);
    }
    g.dispose();
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3));
  g.setAttribute('normal', new THREE.Float32BufferAttribute(nor, 3));
  g.setAttribute('color', new THREE.Float32BufferAttribute(col, 3));
  g.setAttribute('uv', new THREE.Float32BufferAttribute(uvs, 2));
  return g;
}
export function jitter(g, amt, freq = 2.2, seed = 0) {
  const p = g.attributes.position;
  for (let i = 0; i < p.count; i++) {
    const x = p.getX(i), y = p.getY(i), z = p.getZ(i);
    const n = vnoise(x * freq + seed + z * 1.7, y * freq - z * freq + seed * 0.3) - 0.5;
    const l = Math.hypot(x, y, z) || 1; const k = 1 + n * amt;
    p.setXYZ(i, x * k, y * k, z * k);
  }
  g.computeVertexNormals(); return g;
}
const vcMat = (o = {}) => uw(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.85, ...o }), o.uwo || {});

// ---------- terreno ----------
const TC = {
  grass: C('#8db85c'), grass2: C('#6d9a46'), dirt: C('#ad9064'), beach: C('#f2e3ba'), sand: C('#efe4c3'),
  sand2: C('#d5c7a2'), deep: C('#a99f88'), grassSea: C('#86a466'), rock: C('#8d887b'),
};
function tcol(x, z, h, sl) {
  const n = fbm(x * 0.09 + 5, z * 0.09 - 3, 3);
  const c = new THREE.Color();
  if (h > 0.5) { c.copy(TC.grass).lerp(TC.grass2, n); c.lerp(TC.dirt, smooth(0.35, 0.7, sl)); }
  else if (h > -0.3) c.copy(TC.beach).lerp(TC.grass, smooth(0.35, 0.5, h));
  else {
    const d = -h;
    c.copy(TC.sand).lerp(TC.sand2, smooth(1, 6, d)).lerp(TC.deep, smooth(6, 11, d));
    const g = smooth(0.56, 0.66, n) * smooth(1.2, 2.2, d) * (1 - smooth(6, 8, d));
    c.lerp(TC.grassSea, g * 0.85);
    c.lerp(TC.rock, smooth(0.45, 0.85, sl));
    c.multiplyScalar(0.94 + hash2(Math.round(x * 3), Math.round(z * 3)) * 0.08);
  }
  return c;
}
export function buildTerrain() {
  const n = GN * GN; const pos = new Float32Array(n * 3), col = new Float32Array(n * 3);
  for (let iz = 0; iz < GN; iz++) for (let ix = 0; ix < GN; ix++) {
    const i = iz * GN + ix, x = ix - WH, z = iz - WH, h = HG[i];
    pos[i * 3] = x; pos[i * 3 + 1] = h; pos[i * 3 + 2] = z;
    const hx = HG[iz * GN + Math.min(ix + 1, GN - 1)] - HG[iz * GN + Math.max(ix - 1, 0)];
    const hz = HG[Math.min(iz + 1, GN - 1) * GN + ix] - HG[Math.max(iz - 1, 0) * GN + ix];
    const c = tcol(x, z, h, Math.hypot(hx, hz) * 0.5);
    col[i * 3] = c.r; col[i * 3 + 1] = c.g; col[i * 3 + 2] = c.b;
  }
  const idx = new Uint32Array((GN - 1) * (GN - 1) * 6); let k = 0;
  for (let iz = 0; iz < GN - 1; iz++) for (let ix = 0; ix < GN - 1; ix++) {
    const a = iz * GN + ix, b = (iz + 1) * GN + ix, c = (iz + 1) * GN + ix + 1, d = iz * GN + ix + 1;
    idx[k++] = a; idx[k++] = b; idx[k++] = d; idx[k++] = b; idx[k++] = c; idx[k++] = d;
  }
  const g = new THREE.BufferGeometry();
  g.setAttribute('position', new THREE.BufferAttribute(pos, 3));
  g.setAttribute('color', new THREE.BufferAttribute(col, 3));
  g.setIndex(new THREE.BufferAttribute(idx, 1)); g.computeVertexNormals();
  const m = new THREE.Mesh(g, vcMat({ roughness: 0.95 }));
  m.receiveShadow = true; m.castShadow = true;
  return m;
}

// ---------- cortes: estratos del suelo + columna de agua ----------
const SC = ['#e7d7aa', '#d6bf8c', '#c19b68', '#a87b56', '#86614b', '#634c42', '#4d4a55', '#3b3d4c'].map(C);
const S_TOPG = C('#79a54d'), S_TOPS = C('#ece0b8'), S_BASE = C('#3a2b24');
function strata(s, y, top, base) {
  const dd = top - y;
  if (dd < 0.3) return top > 0.4 ? S_TOPG : S_TOPS;
  if (y < base + 0.25) return S_BASE;
  const b = y + Math.sin(s * 0.33) * 0.55 + (vnoise(s * 0.15, y * 0.35) - 0.5) * 1.4;
  const idx = b > -2.5 ? 0 : b > -4.5 ? 1 : b > -6.5 ? 2 : b > -8.7 ? 3 : b > -10.8 ? 4 : b > -16 ? 5 : b > -24 ? 6 : 7;
  const c = SC[idx].clone().multiplyScalar(0.9 + 0.1 * Math.sin(b * 7.0));
  return c;
}
export class Walls {
  constructor(scene) {
    this.N = 68; this.M = 22; this.sides = [];
    const N = this.N, M = this.M;
    const tmat = new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 0.9 });
    this.wmat = waterWallMat();
    for (let s = 0; s < 4; s++) {
      const n = (N + 1) * (M + 1);
      const g = new THREE.BufferGeometry();
      g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(n * 3), 3));
      g.setAttribute('normal', new THREE.BufferAttribute(new Float32Array(n * 3), 3));
      g.setAttribute('color', new THREE.BufferAttribute(new Float32Array(n * 3), 3));
      const idx = [];
      for (let i = 0; i < N; i++) for (let j = 0; j < M; j++) { const a = i * (M + 1) + j, b = a + 1, c = a + M + 1, d = c + 1; idx.push(a, b, c, c, b, d); }
      g.setIndex(idx);
      const mesh = new THREE.Mesh(g, tmat); mesh.frustumCulled = false; mesh.receiveShadow = true; scene.add(mesh);
      const wg = new THREE.BufferGeometry(); const nw = (N + 1) * 2;
      wg.setAttribute('position', new THREE.BufferAttribute(new Float32Array(nw * 3), 3));
      wg.setAttribute('aD', new THREE.BufferAttribute(new Float32Array(nw), 1));
      wg.setAttribute('aU', new THREE.BufferAttribute(new Float32Array(nw), 1));
      const wi = []; for (let i = 0; i < N; i++) { const a = i * 2, b = a + 1, c = a + 2, d = a + 3; wi.push(a, b, c, c, b, d); }
      wg.setIndex(wi);
      const wmesh = new THREE.Mesh(wg, this.wmat); wmesh.frustumCulled = false; wmesh.renderOrder = 2; scene.add(wmesh);
      this.sides.push({ g, mesh, wg, wmesh });
    }
  }
  update(cx, cz, t, wave, base = BASE) {
    const N = this.N, M = this.M, st = WIN / N;
    const defs = [
      [cx + HALF, cz + HALF, 0, -1, 1, 0],
      [cx - HALF, cz - HALF, 0, 1, -1, 0],
      [cx - HALF, cz + HALF, 1, 0, 0, 1],
      [cx + HALF, cz - HALF, -1, 0, 0, -1],
    ];
    for (let s = 0; s < 4; s++) {
      const [ox, oz, ax, az, nx, nz] = defs[s], S = this.sides[s];
      const P = S.g.attributes.position.array, Nn = S.g.attributes.normal.array, Cc = S.g.attributes.color.array;
      const WP = S.wg.attributes.position.array, AD = S.wg.attributes.aD.array, AU = S.wg.attributes.aU.array;
      for (let i = 0; i <= N; i++) {
        const x = ox + ax * st * i, z = oz + az * st * i, top = hAt(x, z), along = ax !== 0 ? x : z;
        for (let j = 0; j <= M; j++) {
          const y = lerp(top, base, j / M), k = (i * (M + 1) + j) * 3;
          P[k] = x; P[k + 1] = y; P[k + 2] = z; Nn[k] = nx; Nn[k + 1] = 0; Nn[k + 2] = nz;
          const c = strata(along, y, top, base); Cc[k] = c.r; Cc[k + 1] = c.g; Cc[k + 2] = c.b;
        }
        const wy = wave(x, z, t), bot = Math.min(top, wy), k2 = i * 2;
        WP[k2 * 3] = x; WP[k2 * 3 + 1] = wy; WP[k2 * 3 + 2] = z;
        WP[k2 * 3 + 3] = x; WP[k2 * 3 + 4] = bot; WP[k2 * 3 + 5] = z;
        AD[k2] = 0; AD[k2 + 1] = wy - bot; AU[k2] = AU[k2 + 1] = i / N;
      }
      S.g.attributes.position.needsUpdate = true; S.g.attributes.normal.needsUpdate = true; S.g.attributes.color.needsUpdate = true;
      S.wg.attributes.position.needsUpdate = true; S.wg.attributes.aD.needsUpdate = true; S.wg.attributes.aU.needsUpdate = true;
    }
  }
}

// ---------- arrecife instanciado ----------
const SWAY = `
#ifdef USE_INSTANCING
float swph=instanceMatrix[3].x*0.7+instanceMatrix[3].z*0.5;
#else
float swph=0.0;
#endif
transformed.x+=sin(uTime*1.4+swph)*0.16*position.y*position.y;
transformed.z+=cos(uTime*1.1+swph)*0.1*position.y*position.y;`;

export function white(g) { const n = g.attributes.position.count; g.setAttribute('color', new THREE.Float32BufferAttribute(new Float32Array(n * 3).fill(1), 3)); return g; }
function brainGeo() { const g = new THREE.IcosahedronGeometry(0.5, 2); jitter(g, 0.35, 3); g.scale(1, 0.7, 1); g.translate(0, 0.18, 0); return white(g); }
function plateGeo() {
  return merge([
    [new THREE.CylinderGeometry(0.06, 0.09, 0.6, 5), T(0, 0.3, 0), '#cfc7a8'],
    [new THREE.CylinderGeometry(0.62, 0.5, 0.08, 11), T(0.05, 0.62, 0, 0.12, 0, 0.05), '#ffffff'],
    [new THREE.CylinderGeometry(0.45, 0.38, 0.07, 10), T(-0.2, 0.36, 0.15, -0.1, 0, 0.1), '#ffffff'],
    [new THREE.CylinderGeometry(0.34, 0.28, 0.06, 9), T(0.25, 0.2, -0.2, 0.05, 0, -0.12), '#ffffff'],
  ]);
}
function branchGeo() {
  const parts = [];
  for (let i = 0; i < 7; i++) { const a = (i / 7) * 6.28, t = 0.35 + (i % 3) * 0.12; parts.push([new THREE.CylinderGeometry(0.025, 0.06, 0.75, 5), T(Math.cos(a) * 0.12, 0.35, Math.sin(a) * 0.12, Math.sin(a) * t, 0, -Math.cos(a) * t), '#ffffff']); }
  parts.push([new THREE.CylinderGeometry(0.03, 0.05, 0.9, 5), T(0, 0.45, 0), '#ffffff']);
  return merge(parts);
}
function grassGeo() {
  const parts = [];
  for (let i = 0; i < 6; i++) { const g = new THREE.PlaneGeometry(0.09, 1, 1, 4); g.translate(0, 0.5, 0); parts.push([g, T((i % 3 - 1) * 0.12, 0, (i / 3 | 0) * 0.14 - 0.07, 0, i * 1.1, 0, [1, 0.6 + (i % 4) * 0.18, 1]), '#ffffff']); }
  return merge(parts);
}
function anemoneGeo() {
  const parts = [[new THREE.IcosahedronGeometry(0.16, 0), T(0, 0.12, 0), '#ffffff']];
  for (let i = 0; i < 16; i++) { const a = rnd() * 6.28, b = rnd() * 1.2; parts.push([new THREE.ConeGeometry(0.02, 0.34, 3), T(Math.cos(a) * Math.sin(b) * 0.16, 0.12 + Math.cos(b) * 0.16, Math.sin(a) * Math.sin(b) * 0.16, Math.sin(a) * b, 0, -Math.cos(a) * b), '#ffffff']); }
  return merge(parts);
}
function rockGeo() { const g = new THREE.DodecahedronGeometry(0.7, 1); jitter(g, 0.5, 1.6, 3); g.scale(1, 0.6, 1); return white(g); }
function tubeGeo() {
  const parts = [];
  for (let i = 0; i < 5; i++) parts.push([new THREE.CylinderGeometry(0.05, 0.07, 0.5 + i * 0.12, 6, 1, true), T((i % 3 - 1) * 0.12, 0.3, (i / 3 | 0) * 0.13, 0, 0, (i - 2) * 0.08), '#ffffff']);
  return merge(parts);
}

export function buildScatter(scene) {
  const kinds = {
    brain: { geo: brainGeo(), cols: ['#f1e7c9', '#cfe9df', '#bcd7ea', '#ebb9aa', '#d8c6ec', '#f3d88f', '#a6dcc9'], rough: 0.9, L: [] },
    plate: { geo: plateGeo(), cols: ['#c9d87c', '#e8c47c', '#b9dcb8', '#d9e9a8', '#f0b28e'], rough: 0.8, L: [] },
    branch: { geo: branchGeo(), cols: ['#f6efe0', '#e7a9b9', '#bfe5f2', '#f2c07c', '#d4b8f0'], rough: 0.8, L: [] },
    grass: { geo: grassGeo(), cols: ['#5f9e4f', '#7fb55a', '#4b8a52', '#93b860'], rough: 0.8, L: [], sway: true, side: THREE.DoubleSide },
    anem: { geo: anemoneGeo(), cols: ['#f3f6ee', '#e6f3f0', '#f6e9d8'], rough: 0.7, L: [] },
    rock: { geo: rockGeo(), cols: ['#8f8b80', '#7d7a72', '#9d978a', '#6f6c66'], rough: 1, L: [] },
    tube: { geo: tubeGeo(), cols: ['#5ff2e4', '#7fb8ff', '#b28bff'], rough: 0.5, L: [], glow: true },
  };
  const near = (x, z, s) => Math.hypot(x - s.x, z - s.z) < s.r;
  const add = (k, x, z, s, sink = 0.05) => kinds[k].L.push([x, hAt(x, z) - sink, z, rnd() * 6.28, s, (rnd() * kinds[k].cols.length) | 0]);
  for (let i = 0; i < 14000; i++) {
    const x = rr(-112, 112), z = rr(-112, 112), h = hAt(x, z); if (h > -0.9) continue;
    const d = -h, patch = fbm(x * 0.07, z * 0.07, 3);
    let p = (0.08 + 0.55 * (1 - smooth(2.5, 8, d))) * (smooth(0.3, 0.62, patch) * 1.3 + 0.12);
    if (near(x, z, SITES.statue) || near(x, z, SITES.koi) || near(x, z, SITES.wreck)) p *= 1.5;
    if (rnd() > p) continue;
    const r = rnd();
    if (d > 10.5 && near(x, z, HOLE)) { if (r < 0.5) add('tube', x, z, rr(0.7, 1.5)); else if (r < 0.75) add('anem', x, z, rr(0.6, 1.1)); else add('rock', x, z, rr(0.5, 1.2), 0.2); continue; }
    if (inTrench(x, z) && d > 9) { if (r < 0.45) add('tube', x, z, rr(0.8, 1.6)); else add('rock', x, z, rr(0.6, 1.8), 0.2); continue; }
    if (d < 7.5) {
      if (r < 0.3) add('brain', x, z, rr(0.5, 1.4));
      else if (r < 0.52) add('plate', x, z, rr(0.7, 1.5));
      else if (r < 0.72) add('branch', x, z, rr(0.6, 1.3));
      else if (r < 0.9) add('anem', x, z, rr(0.7, 1.4));
      else add('rock', x, z, rr(0.4, 1.2), 0.2);
    } else {
      if (r < 0.45) add('rock', x, z, rr(0.6, 1.8), 0.2); else if (r < 0.7) add('brain', x, z, rr(0.5, 1.1)); else add('branch', x, z, rr(0.5, 1));
    }
  }
  for (let i = 0; i < 9000; i++) {
    const x = rr(-112, 112), z = rr(-112, 112), h = hAt(x, z), d = -h;
    if (d < 1.4 || d > 7.5) continue;
    const n = fbm(x * 0.09 + 5, z * 0.09 - 3, 3);
    if (n < 0.57 || rnd() > 0.65) continue;
    add('grass', x, z, rr(0.6, 1.3), 0.02);
  }
  const out = {};
  const m4 = new THREE.Matrix4(), q = new THREE.Quaternion(), e = new THREE.Euler();
  for (const [k, K] of Object.entries(kinds)) {
    const mat = uw(new THREE.MeshStandardMaterial({ vertexColors: true, roughness: K.rough, side: K.side || THREE.FrontSide,
      emissive: K.glow ? new THREE.Color('#3fe8d8') : new THREE.Color(0), emissiveIntensity: K.glow ? 0.2 : 0 }), { vtx: K.sway ? SWAY : '' });
    const im = new THREE.InstancedMesh(K.geo, mat, K.L.length);
    K.L.forEach(([x, y, z, ry, s, ci], i) => {
      e.set((rnd() - 0.5) * 0.25, ry, (rnd() - 0.5) * 0.25); q.setFromEuler(e);
      m4.compose(new THREE.Vector3(x, y, z), q, new THREE.Vector3(s, s * (0.85 + rnd() * 0.3), s));
      im.setMatrixAt(i, m4); im.setColorAt(i, new THREE.Color(K.cols[ci]));
    });
    im.castShadow = k !== 'grass'; im.receiveShadow = true; im.frustumCulled = false;
    scene.add(im); out[k] = im;
  }
  return out;
}

// ---------- decorados: puerto, faro, Coloso, pecio, ruinas ----------
export const PORT = { x: 10, z: 12 };
const dd = new THREE.Vector2(-0.67, -0.74).normalize();
export const DOCK = { a: { x: PORT.x + dd.x * 6, z: PORT.z + dd.y * 6 }, b: { x: PORT.x + dd.x * 13, z: PORT.z + dd.y * 13 }, dir: { x: dd.x, z: dd.y } };
export const DOCK_PT = { x: PORT.x + dd.x * 15, z: PORT.z + dd.y * 15 };
export const START = { x: PORT.x + dd.x * 17.5, z: PORT.z + dd.y * 17.5, ang: Math.atan2(dd.x, dd.y) };
export const STATUE = { x: -36, z: -34, y: -7, yaw: 0.6 };
const sv = (lx, lz) => { const c = Math.cos(STATUE.yaw), s = Math.sin(STATUE.yaw); return { x: STATUE.x + lx * c + lz * s, z: STATUE.z - lx * s + lz * c }; };
export const STATUE_HAND = sv(5.6, -1.2);

function house(parts, x, z, w, d, h, wall, roof, ry) {
  const y = hAt(x, z) - 0.1;
  parts.push([new THREE.BoxGeometry(w, h, d), T(x, y + h / 2, z, 0, ry), wall]);
  parts.push([new THREE.ConeGeometry(Math.max(w, d) * 0.78, h * 0.75, 4), T(x, y + h + h * 0.37, z, 0, ry + Math.PI / 4, 0, [1, 1, d / w]), roof]);
  parts.push([new THREE.BoxGeometry(0.28, 0.5, 0.05), T(x + Math.sin(ry) * (d / 2 + 0.01), y + 0.25, z + Math.cos(ry) * (d / 2 + 0.01), 0, ry), '#5b3a26']);
  parts.push([new THREE.BoxGeometry(0.22, 0.22, 0.05), T(x + Math.sin(ry) * (d / 2 + 0.01) + Math.cos(ry) * 0.4, y + h * 0.6, z + Math.cos(ry) * (d / 2 + 0.01) - Math.sin(ry) * 0.4, 0, ry), '#2d4b5c']);
}
function palm(parts, x, z, s = 1) {
  const y = hAt(x, z) - 0.05; let px = x, py = y, pz = z; const lean = rnd() * 6.28, bend = 0.12 + rnd() * 0.1;
  for (let i = 0; i < 6; i++) {
    const nx = px + Math.cos(lean) * bend * i * 0.25 * s, nz = pz + Math.sin(lean) * bend * i * 0.25 * s, ny = py + 0.42 * s;
    parts.push([new THREE.CylinderGeometry(0.07 * s, 0.09 * s, 0.44 * s, 6), T((px + nx) / 2, (py + ny) / 2, (pz + nz) / 2, Math.sin(lean) * bend * i * 0.5, 0, -Math.cos(lean) * bend * i * 0.5), i % 2 ? '#8a6a46' : '#7a5c3c']);
    px = nx; py = ny; pz = nz;
  }
  for (let i = 0; i < 7; i++) {
    const a = (i / 7) * 6.28 + rnd() * 0.3, g = new THREE.PlaneGeometry(0.28 * s, 1.3 * s, 1, 3);
    const p = g.attributes.position; for (let k = 0; k < p.count; k++) { const yy = p.getY(k); p.setZ(k, -((yy / (1.3 * s) + 0.5) ** 2) * 0.45 * s); }
    g.translate(0, 0.65 * s, 0); g.computeVertexNormals();
    parts.push([g, T(px, py, pz, 1.25, a, 0), i % 2 ? '#4f8f3a' : '#3f7d34']);
  }
  parts.push([new THREE.SphereGeometry(0.09 * s, 6, 4), T(px + 0.08, py - 0.06, pz, 0), '#6b4a2a']);
}
function person(parts, x, z, ry, shirt) {
  const y = hAt(x, z);
  parts.push([new THREE.CylinderGeometry(0.09, 0.11, 0.38, 8), T(x, y + 0.19 + 0.2, z, 0, ry), shirt]);
  parts.push([new THREE.CylinderGeometry(0.1, 0.1, 0.2, 8), T(x, y + 0.1, z, 0, ry), '#3a3f4a']);
  parts.push([new THREE.SphereGeometry(0.09, 10, 8), T(x, y + 0.7, z), '#e0b18a']);
  parts.push([new THREE.CylinderGeometry(0.16, 0.16, 0.02, 12), T(x, y + 0.78, z), '#e9d6a0']);
  parts.push([new THREE.CylinderGeometry(0.07, 0.09, 0.08, 10), T(x, y + 0.83, z), '#e9d6a0']);
}
function stoneColor(i) { return ['#b9b3a2', '#a9a592', '#c4bdab', '#97987f', '#aaa591'][i % 5]; }

export function buildDecor(scene) {
  const out = {};
  // Puerto Albor
  const P = [];
  const ux = DOCK.dir.x, uz = DOCK.dir.z, ang = Math.atan2(ux, uz), mx = (DOCK.a.x + DOCK.b.x) / 2, mz = (DOCK.a.z + DOCK.b.z) / 2, len = 7.6;
  for (let i = 0; i < 14; i++) { const t = (i + 0.5) / 14 - 0.5; P.push([new THREE.BoxGeometry(1.5, 0.08, len / 14 - 0.05), T(mx + ux * t * len, 0.72, mz + uz * t * len, 0, ang), i % 3 ? '#b88d5e' : '#a77d50']); }
  for (let i = 0; i <= 5; i++) {
    const t = i / 5 - 0.5;
    for (const sd of [-1, 1]) {
      const px = mx + ux * t * len + Math.cos(ang) * 0.7 * sd, pz = mz + uz * t * len - Math.sin(ang) * 0.7 * sd, b = hAt(px, pz) - 0.3, top = 0.95;
      P.push([new THREE.CylinderGeometry(0.08, 0.09, top - b, 7), T(px, (top + b) / 2, pz), '#6b4b30']);
    }
  }
  P.push([new THREE.CylinderGeometry(0.2, 0.2, 0.35, 10), T(DOCK.b.x + 0.4, 0.95, DOCK.b.z - 0.2), '#7a4a2a']);
  P.push([new THREE.BoxGeometry(0.45, 0.4, 0.45), T(DOCK.b.x - 0.3, 0.98, DOCK.b.z + 0.4, 0, 0.3), '#a37a48']);
  P.push([new THREE.TorusGeometry(0.22, 0.05, 6, 14), T(DOCK.b.x + 0.1, 0.8, DOCK.b.z + 0.1, Math.PI / 2), '#d9c79a']);
  house(P, PORT.x - 2, PORT.z + 1, 1.7, 1.4, 1.2, '#f3efe6', '#c4623f', ang);
  house(P, PORT.x + 2.6, PORT.z - 1.6, 1.4, 1.4, 1.0, '#f1e6d2', '#2e7c80', ang + 0.4);
  house(P, PORT.x - 0.6, PORT.z - 3.4, 1.9, 1.3, 1.1, '#eef1ea', '#d29a3e', ang - 0.3);
  house(P, PORT.x + 3.6, PORT.z + 2.4, 1.2, 1.1, 0.9, '#f5ede0', '#c4623f', ang + 1.2);
  // Lonja: toldo a rayas
  const sx = DOCK.a.x + Math.cos(ang) * 1.6, sz = DOCK.a.z - Math.sin(ang) * 1.6, sy = hAt(sx, sz);
  P.push([new THREE.BoxGeometry(1.6, 0.6, 0.8), T(sx, sy + 0.3, sz, 0, ang), '#8a5a36']);
  for (let i = 0; i < 6; i++) P.push([new THREE.BoxGeometry(0.28, 0.05, 1.1), T(sx + Math.cos(ang) * (i - 2.5) * 0.28, sy + 1.25, sz - Math.sin(ang) * (i - 2.5) * 0.28, -0.25, ang), i % 2 ? '#f4efe4' : '#2e7c80']);
  for (const k of [-1, 1]) P.push([new THREE.CylinderGeometry(0.035, 0.035, 1.25, 5), T(sx + Math.cos(ang) * 0.78 * k, sy + 0.62, sz - Math.sin(ang) * 0.78 * k), '#6b4b30']);
  person(P, sx + uz * 0.8, sz - ux * 0.8 + 0.3, 0, '#c4623f');
  person(P, DOCK.b.x - ux * 1.2, DOCK.b.z - uz * 1.2, 0, '#2e7c80');
  person(P, PORT.x + 0.8, PORT.z - 0.2, 0, '#d29a3e');
  // faro
  const lx = PORT.x + 3.2, lz = PORT.z + 3.6, ly = hAt(lx, lz) - 0.1;
  for (let i = 0; i < 5; i++) P.push([new THREE.CylinderGeometry(0.46 - i * 0.04 - 0.04, 0.46 - i * 0.04, 0.6, 14), T(lx, ly + 0.3 + i * 0.6, lz), i % 2 ? '#c8432f' : '#f4efe6']);
  P.push([new THREE.CylinderGeometry(0.42, 0.42, 0.08, 14), T(lx, ly + 3.04, lz), '#2f3a3a']);
  P.push([new THREE.ConeGeometry(0.36, 0.45, 14), T(lx, ly + 3.75, lz), '#c8432f']);
  for (let i = 0; i < 4; i++) { const a = i * 1.57; P.push([new THREE.CylinderGeometry(0.025, 0.025, 0.45, 4), T(lx + Math.cos(a) * 0.26, ly + 3.3, lz + Math.sin(a) * 0.26), '#2f3a3a']); }
  for (const [x, z, s] of [[2, 6, 1.1], [5, 3, 0.9], [15, 6, 1.2], [16, 15, 1], [6, 18, 1.15], [13, 19, 0.9], [3, 13, 1], [17, 10, 0.8]]) palm(P, x, z, s);
  // otras islas
  for (const [x, z, s] of [[-72, -4, 1.1], [-70, -7, 0.9], [-74, -2, 0.8], [-18, 72, 1], [-16, 70, 0.8], [72, -58, 0.8], [60, 47, 0.9]]) palm(P, x, z, s);
  person(P, -72.5, -5.5, 0, '#5b6d79');
  const portMesh = new THREE.Mesh(merge(P), vcMat({ roughness: 0.8 }));
  portMesh.castShadow = true; portMesh.receiveShadow = true; scene.add(portMesh);
  // linterna del faro + haz
  out.lampMat = new THREE.MeshStandardMaterial({ color: '#fff2c4', emissive: '#ffcf6b', emissiveIntensity: 1.5 });
  uw(out.lampMat);
  const lamp = new THREE.Mesh(new THREE.SphereGeometry(0.22, 12, 10), out.lampMat); lamp.position.set(lx, ly + 3.33, lz); scene.add(lamp);
  const beamG = new THREE.ConeGeometry(1.4, 9, 20, 1, true); beamG.translate(0, -4.5, 0); beamG.rotateZ(Math.PI / 2);
  out.beam = new THREE.Mesh(beamG, new THREE.MeshBasicMaterial({ color: '#ffe3a0', transparent: true, opacity: 0, blending: THREE.AdditiveBlending, depthWrite: false, side: THREE.DoubleSide, clippingPlanes: lamp.material.clippingPlanes }));
  out.beam.position.copy(lamp.position); out.beam.renderOrder = 6; scene.add(out.beam);

  // Isla de las Columnas
  const R = [];
  for (let i = 0; i < 8; i++) {
    const a = (i / 8) * 6.28, x = 58 + Math.cos(a) * 3.4, z = 44 + Math.sin(a) * 3.4, y = hAt(x, z) - 0.2, h = [2.4, 1.1, 2.4, 0.6, 2.4, 1.6, 2.4, 0.9][i];
    R.push([new THREE.CylinderGeometry(0.28, 0.32, h, 10), T(x, y + h / 2, z), '#ece4d2']);
    R.push([new THREE.BoxGeometry(0.75, 0.18, 0.75), T(x, y + 0.09, z), '#d9cfba']);
    if (h > 2) R.push([new THREE.BoxGeometry(0.7, 0.16, 0.7), T(x, y + h + 0.08, z), '#d9cfba']);
  }
  R.push([new THREE.BoxGeometry(3.6, 0.35, 0.7), T(58 + 3.4 * Math.cos(0) * 0.7 + 1.2, 1.2 + 2.6, 44 + 1.2, 0, -0.8), '#e3dac6']);
  for (const [x, z, r] of [[52.5, 40, 0.8], [63, 49.5, -0.5], [55, 50, 1.3]]) { const y = hAt(x, z); R.push([new THREE.CylinderGeometry(0.3, 0.3, 2.2, 10), T(x, y + 0.3, z, Math.PI / 2, r, 0), '#d6cdb9']); }
  const ruins = new THREE.Mesh(merge(R), vcMat({ roughness: 0.9 })); ruins.castShadow = ruins.receiveShadow = true; scene.add(ruins);

  // El Coloso Dormido (boca arriba en el fondo, mirando a la superficie)
  const Sx = [], hz = 4.6, hy = 0.2;
  const head = new THREE.SphereGeometry(1, 28, 20); head.scale(2.5, 1.9, 3.1); jitter(head, 0.03, 1.5);
  Sx.push([head, T(0, hy, hz), stoneColor(0)]);
  const F = (g, x, y, z, rx = 0, ry = 0, rz = 0, sc = 1, c = stoneColor(2)) => Sx.push([g, T(x, hy + y, hz + z, rx, ry, rz, sc), c]);
  F(new THREE.CylinderGeometry(0.62, 0.62, 2.2, 3), 0, 1.75, -0.2, Math.PI / 2 - 0.12, 0, Math.PI, [1, 1, 0.8], stoneColor(1));
  F(new THREE.SphereGeometry(0.42, 12, 8), 0, 1.62, -1.25, 0, 0, 0, [1.3, 0.7, 0.8], stoneColor(1));
  F(new THREE.CapsuleGeometry(0.3, 3.0, 4, 10), 0, 1.72, 1.05, 0, 0, Math.PI / 2, [1, 1, 0.9], stoneColor(2));
  for (const sx of [-1, 1]) {
    F(new THREE.SphereGeometry(0.62, 16, 10, 0, Math.PI * 2, 0, Math.PI / 2), sx * 1.0, 1.42, 0.45, 0, 0, 0, [1.1, 0.42, 0.75], stoneColor(0));
    F(new THREE.BoxGeometry(1.25, 0.06, 0.1), sx * 1.0, 1.66, 0.25, 0, sx * 0.12, 0, 1, '#33413a');
    F(new THREE.SphereGeometry(0.7, 12, 8, 0, Math.PI), sx * 2.35, 0.55, 0.3, 0, sx > 0 ? Math.PI / 2 : -Math.PI / 2, 0, [0.35, 1.1, 1], stoneColor(3));
  }
  F(new THREE.CapsuleGeometry(0.2, 1.0, 4, 8), 0, 1.5, -1.95, 0, 0, Math.PI / 2, [1, 1, 0.8], '#6e7d68');
  F(new THREE.CapsuleGeometry(0.22, 0.9, 4, 8), 0, 1.42, -2.3, 0, 0, Math.PI / 2, [1, 1, 0.8], stoneColor(1));
  F(new THREE.SphereGeometry(0.9, 14, 10), 0, 0.95, -2.75, 0, 0, 0, [1.2, 0.8, 0.8], stoneColor(0));
  for (let i = 0; i < 7; i++) F(new THREE.CapsuleGeometry(0.18, 1.6, 3, 6), (i - 3) * 0.62, 1.05 - Math.abs(i - 3) * 0.12, 2.5, -0.5, 0, 0, 1, i % 2 ? stoneColor(3) : stoneColor(4));
  F(new THREE.TorusGeometry(2.45, 0.24, 6, 26, Math.PI * 1.25), 0, 0.7, 1.4, -Math.PI / 2, 0, Math.PI * 0.1, [1, 1.2, 1], '#8a8f6a');
  for (let i = 0; i < 4; i++) { const a = -0.6 + i * 0.5; F(new THREE.ConeGeometry(0.3, 0.9, 4), Math.sin(a) * 2.45, 0.95, 1.4 + Math.cos(a) * 2.45, -0.4, 0, 0, 1, '#8a8f6a'); }
  Sx.push([new THREE.CylinderGeometry(1.5, 1.7, 2.4, 14), T(0, -0.3, 1.0, Math.PI / 2, 0, 0), stoneColor(4)]);
  const torso = new THREE.SphereGeometry(1, 22, 14); torso.scale(4.0, 1.5, 3.4); jitter(torso, 0.05, 1.2, 5);
  Sx.push([torso, T(0, -0.5, -2.4), stoneColor(1)]);
  for (let i = 0; i < 4; i++) Sx.push([new THREE.TorusGeometry(2.6 - i * 0.25, 0.1, 5, 20, Math.PI * 0.9), T(0, 0.55, -1.4 - i * 0.85, -Math.PI / 2, 0, Math.PI * 0.05), '#5d6b57']);
  Sx.push([new THREE.SphereGeometry(1.5, 14, 10), T(3.7, -0.1, -0.6, 0, 0, 0, [1, 0.75, 1.1]), stoneColor(2)]);
  Sx.push([new THREE.SphereGeometry(1.5, 14, 10), T(-3.7, -0.1, -0.6, 0, 0, 0, [1, 0.75, 1.1]), stoneColor(0)]);
  Sx.push([new THREE.CylinderGeometry(0.9, 1.0, 3.2, 10), T(4.6, -0.3, -2.0, Math.PI / 2, 0, 0.3), stoneColor(3)]);
  Sx.push([new THREE.CylinderGeometry(0.9, 1.0, 2.6, 10), T(-4.5, -0.5, -2.6, Math.PI / 2, 0, -0.2), stoneColor(4)]);
  Sx.push([new THREE.BoxGeometry(1.9, 0.6, 2.0, 2, 1, 2), T(5.6, -0.15, -1.2), stoneColor(4)]);
  for (let i = 0; i < 4; i++) Sx.push([new THREE.CapsuleGeometry(0.22, 0.9, 3, 6), T(4.9 + i * 0.45, 0.35, -0.05, -0.9, 0, 0), stoneColor(i)]);
  Sx.push([new THREE.CapsuleGeometry(0.24, 0.7, 3, 6), T(6.6, 0.25, -1.4, 0, 0, -0.9), stoneColor(2)]);
  for (let i = 0; i < 9; i++) Sx.push([new THREE.DodecahedronGeometry(0.4 + rnd() * 0.7, 0), T(rr(-6, 7), -0.3, rr(-8, 9), rnd(), rnd(), rnd()), stoneColor(i)]);
  const sg = merge(Sx);
  { const p = sg.attributes.position, c = sg.attributes.color; for (let i = 0; i < p.count; i++) { const n = fbm(p.getX(i) * 0.6 + 3, p.getZ(i) * 0.6 + p.getY(i) * 0.4, 3); const m = smooth(0.5, 0.68, n) * smooth(-0.5, 1.2, p.getY(i)); c.setXYZ(i, lerp(c.getX(i), 0.28, m * 0.7), lerp(c.getY(i), 0.5, m * 0.7), lerp(c.getZ(i), 0.2, m * 0.7)); } }
  const statue = new THREE.Mesh(sg, vcMat({ roughness: 0.95 }));
  statue.position.set(STATUE.x, STATUE.y, STATUE.z); statue.rotation.y = STATUE.yaw; statue.castShadow = statue.receiveShadow = true; scene.add(statue);

  // La Garza de Plata (pecio)
  const Wk = [];
  Wk.push([new THREE.BoxGeometry(0.6, 0.5, 13), T(0, 0.25, 0), '#3f2e21']);
  for (let k = 0; k < 9; k++) {
    const z = -5.6 + k * 1.4, r = 2.2 * (1 - (z / 6.8) ** 2 * 0.55), broken = [2, 5, 7].includes(k);
    Wk.push([new THREE.TorusGeometry(r, 0.15, 5, 12, Math.PI * (broken ? 0.55 : 1)), T(0, r + 0.2, z, 0, 0, Math.PI), k % 2 ? '#4a3626' : '#57402d']);
  }
  for (let i = 0; i < 5; i++) { const a = Math.PI + 0.35 + i * 0.28; Wk.push([new THREE.BoxGeometry(0.12, 0.34, 8 - i * 0.8), T(Math.cos(a) * 2.1, 2.3 + Math.sin(a) * 2.1, -0.6 + i * 0.3, 0, 0, a), i % 2 ? '#5b4330' : '#4a3626']); }
  Wk.push([new THREE.BoxGeometry(3.4, 2.2, 1.8), T(0, 1.5, -6.3, 0.05, 0, 0.04), '#4d3828']);
  Wk.push([new THREE.BoxGeometry(3.2, 0.14, 4), T(0.2, 2.25, -3.6, 0.1, 0, -0.08), '#5f4631']);
  Wk.push([new THREE.CylinderGeometry(0.18, 0.22, 9, 8), T(3.2, 0.35, 2.4, Math.PI / 2, 0.9, 0), '#3a2a1e']);
  Wk.push([new THREE.CylinderGeometry(0.2, 0.26, 1.5, 10), T(-2.6, 0.25, 1.6, Math.PI / 2, 0.4, 0), '#2e3436']);
  Wk.push([new THREE.CylinderGeometry(0.2, 0.26, 1.5, 10), T(2.9, 0.25, -2.6, Math.PI / 2, -0.7, 0), '#2e3436']);
  Wk.push([new THREE.BoxGeometry(1.0, 0.6, 0.65), T(-1.8, 0.3, -4.0, 0, 0.5, 0.2), '#6e4024']);
  Wk.push([new THREE.BoxGeometry(0.9, 0.06, 0.6), T(-1.8, 0.62, -4.0, -0.7, 0.5, 0.2), '#ffcf5a']);
  const wreck = new THREE.Mesh(merge(Wk), vcMat({ roughness: 0.9 }));
  wreck.position.set(40, -8.4, -30); wreck.rotation.set(0, -0.45, 0.16); wreck.castShadow = wreck.receiveShadow = true; scene.add(wreck);
  // monedas dispersas en el pecio
  const coinG = new THREE.CylinderGeometry(0.16, 0.16, 0.04, 10);
  const coins = new THREE.InstancedMesh(coinG, uw(new THREE.MeshStandardMaterial({ color: '#e7bb4f', metalness: 0.9, roughness: 0.3, emissive: '#5a3c00', emissiveIntensity: 0.3 })), 70);
  const m4 = new THREE.Matrix4();
  for (let i = 0; i < 70; i++) { const a = rnd() * 6.28, r = rr(0.3, 3.5), x = 38.4 + Math.cos(a) * r, z = -27.5 + Math.sin(a) * r; m4.compose(new THREE.Vector3(x, hAt(x, z) + 0.03, z), new THREE.Quaternion().setFromEuler(new THREE.Euler(rr(-0.4, 0.4), rnd() * 6, rr(-0.4, 0.4))), new THREE.Vector3(1, 1, 1)); coins.setMatrixAt(i, m4); }
  coins.castShadow = true; coins.frustumCulled = false; scene.add(coins);

  // boyas
  out.buoys = [];
  const buoyGeo = merge([
    [new THREE.CylinderGeometry(0.28, 0.34, 0.5, 12), T(0, 0, 0), '#d9452f'],
    [new THREE.CylinderGeometry(0.29, 0.29, 0.14, 12), T(0, 0.12, 0), '#f4efe6'],
    [new THREE.ConeGeometry(0.2, 0.55, 12), T(0, 0.5, 0), '#d9452f'],
    [new THREE.SphereGeometry(0.08, 8, 6), T(0, 0.82, 0), '#ffd86b'],
  ]);
  const buoyMat = vcMat({ roughness: 0.5 });
  const addBuoy = (x, z, hidden) => { const b = new THREE.Mesh(buoyGeo, buoyMat); b.position.set(x, 0, z); b.castShadow = true; b.visible = !hidden; scene.add(b); out.buoys.push(b); return b; };
  addBuoy(DOCK_PT.x - 3.5, DOCK_PT.z + 2.5); addBuoy(DOCK_PT.x + 2.5, DOCK_PT.z - 3.5);
  out.xBuoy = addBuoy(18 + 1.5, trenchLine(18) + 1.5, true);
  return out;
}
