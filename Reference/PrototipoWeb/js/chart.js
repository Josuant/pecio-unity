// Pecio — carta náutica: se dibuja a medida que navegas (niebla), gira con la cámara
import { HG, GN, WH, SITES } from './world.js';

const N = GN; // 241 px = 1 px por unidad
let base, fog, fctx, cv, cx;

function bake() {
  base = document.createElement('canvas'); base.width = base.height = N;
  const g = base.getContext('2d'), im = g.createImageData(N, N), d = im.data;
  const H = (i, j) => HG[Math.min(N - 1, Math.max(0, j)) * N + Math.min(N - 1, Math.max(0, i))];
  for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
    const h = H(i, j), k = (j * N + i) * 4; let r, gg, b;
    if (h > 0) { const t = Math.min(1, h / 3); r = 232 - t * 70; gg = 214 - t * 40; b = 168 - t * 80; } // tierra: arena → verde
    else { const t = Math.min(1, -h / 14); r = 150 - t * 120; gg = 222 - t * 140; b = 214 - t * 90; } // agua: turquesa → azul
    // curvas de nivel cada 3 m (y la costa)
    const band = (v) => Math.floor(v / 3);
    const edge = h <= 0 && (band(H(i + 1, j)) !== band(h) || band(H(i, j + 1)) !== band(h));
    const coast = (h > 0) !== (H(i + 1, j) > 0) || (h > 0) !== (H(i, j + 1) > 0);
    if (coast) { r = 80; gg = 58; b = 40; } else if (edge) { r *= 0.82; gg *= 0.86; b *= 0.9; }
    d[k] = r; d[k + 1] = gg; d[k + 2] = b; d[k + 3] = 255;
  }
  g.putImageData(im, 0, 0);
  fog = document.createElement('canvas'); fog.width = fog.height = N; fctx = fog.getContext('2d');
  fctx.fillStyle = '#d9c49a'; fctx.fillRect(0, 0, N, N);
  // papel: un poco de grano
  for (let n = 0; n < 2400; n++) { fctx.fillStyle = `rgba(120,90,50,${Math.random() * 0.08})`; fctx.fillRect(Math.random() * N, Math.random() * N, 2, 2); }
}

export function initChart(canvas) { cv = canvas; cx = cv.getContext('2d'); bake(); }

// descubre la carta alrededor de (x, z)
export function reveal(x, z, r = 24) {
  if (!fctx) return;
  fctx.save(); fctx.globalCompositeOperation = 'destination-out';
  const gr = fctx.createRadialGradient(x + WH, z + WH, r * 0.55, x + WH, z + WH, r);
  gr.addColorStop(0, 'rgba(0,0,0,1)'); gr.addColorStop(1, 'rgba(0,0,0,0)');
  fctx.fillStyle = gr; fctx.beginPath(); fctx.arc(x + WH, z + WH, r, 0, 6.29); fctx.fill(); fctx.restore();
}

// o = { x, z, ang, az, cen:{x,z}, half, port:{x,z}, sites:Set, marks:[{x,z}], bottles:[{x,z}] }
export function drawChart(o) {
  if (!cx) return;
  const W = cv.width, R = W / 2, s = W / 115; // ~115 unidades de diámetro
  const c = Math.cos(o.az), sn = Math.sin(o.az);
  cx.setTransform(1, 0, 0, 1, 0, 0); cx.clearRect(0, 0, W, W);
  cx.save(); cx.beginPath(); cx.arc(R, R, R, 0, 6.29); cx.clip();
  cx.fillStyle = '#d9c49a'; cx.fillRect(0, 0, W, W);
  // mundo → carta: x' = s(cos·dx − sin·dz), y' = s(sin·dx + cos·dz)
  cx.setTransform(s * c, s * sn, -s * sn, s * c, R, R); cx.translate(-o.x, -o.z);
  cx.imageSmoothingEnabled = true;
  cx.drawImage(base, -WH - 0.5, -WH - 0.5, N, N);
  cx.drawImage(fog, -WH - 0.5, -WH - 0.5, N, N);
  // la vitrina: el trozo de mar que estás mirando
  cx.strokeStyle = 'rgba(255,255,255,.75)'; cx.lineWidth = 1.2 / s; cx.setLineDash([3 / s, 2 / s]);
  cx.strokeRect(o.cen.x - o.half, o.cen.z - o.half, o.half * 2, o.half * 2); cx.setLineDash([]);
  cx.setTransform(1, 0, 0, 1, 0, 0);
  const P = (x, z) => { const dx = x - o.x, dz = z - o.z; return [R + s * (c * dx - sn * dz), R + s * (sn * dx + c * dz)]; };
  const edge = ([px, py], m = 10) => { const dx = px - R, dy = py - R, d = Math.hypot(dx, dy), lim = R - m; return d > lim ? [R + (dx / d) * lim, R + (dy / d) * lim, true] : [px, py, false]; };
  // lugares descubiertos
  for (const k in SITES) if (o.sites.has(k) && SITES[k].r) { const [px, py] = P(SITES[k].x, SITES[k].z); cx.fillStyle = 'rgba(60,38,20,.85)'; cx.beginPath(); cx.arc(px, py, 3.2, 0, 6.29); cx.fill(); }
  // botellas a la deriva (destellos)
  for (const b of o.bottles) { const [px, py, out] = edge(P(b.x, b.z), 8); if (out) continue; cx.fillStyle = '#ffffff'; cx.beginPath(); cx.arc(px, py, 3.2 + Math.sin(performance.now() / 200) * 0.8, 0, 6.29); cx.fill(); cx.strokeStyle = '#2f7f6e'; cx.lineWidth = 1.5; cx.stroke(); }
  // marcas de tesoro
  cx.lineWidth = 3; cx.strokeStyle = '#d2412c'; cx.lineCap = 'round';
  for (const m of o.marks) { const [px, py] = edge(P(m.x, m.z), 10); cx.beginPath(); cx.moveTo(px - 5, py - 5); cx.lineTo(px + 5, py + 5); cx.moveTo(px + 5, py - 5); cx.lineTo(px - 5, py + 5); cx.stroke(); }
  if (o.pin) { const [px, py, out] = edge(P(o.pin.x, o.pin.z), 10); cx.fillStyle = '#2b7de0'; cx.strokeStyle = '#fff'; cx.lineWidth = 2; cx.beginPath(); cx.arc(px, py, out ? 6 : 5, 0, 6.29); cx.fill(); cx.stroke(); }
  // la Lonja
  { const [px, py] = edge(P(o.port.x, o.port.z), 10); cx.fillStyle = '#f2c357'; cx.strokeStyle = '#3a2619'; cx.lineWidth = 2; cx.beginPath(); cx.arc(px, py, 8, 0, 6.29); cx.fill(); cx.stroke(); cx.fillStyle = '#3a2619'; cx.font = '700 11px system-ui'; cx.textAlign = 'center'; cx.textBaseline = 'middle'; cx.fillText('L', px, py + 0.5); }
  // la barca, en el centro
  const a = Math.atan2(c * Math.sin(o.ang) - sn * Math.cos(o.ang), -(sn * Math.sin(o.ang) + c * Math.cos(o.ang)));
  cx.translate(R, R); cx.rotate(a); cx.fillStyle = '#fff4dc'; cx.strokeStyle = '#3a2619'; cx.lineWidth = 2;
  cx.beginPath(); cx.moveTo(0, -10); cx.lineTo(6.5, 8); cx.lineTo(0, 4); cx.lineTo(-6.5, 8); cx.closePath(); cx.fill(); cx.stroke();
  cx.restore();
  // norte en el borde
  cx.setTransform(1, 0, 0, 1, 0, 0);
  const qx = R + sn * (R - 12), qy = R - c * (R - 12); // norte = z−
  cx.fillStyle = '#c0392b'; cx.font = '700 15px Georgia, serif'; cx.textAlign = 'center'; cx.textBaseline = 'middle'; cx.fillText('N', qx, qy);
}

// carta completa (norte arriba), con nombres de lo descubierto y un rumbo marcable
export function drawFull(cvs, o) {
  const g = cvs.getContext('2d'), W = cvs.width, s = W / N;
  g.setTransform(1, 0, 0, 1, 0, 0); g.fillStyle = '#d9c49a'; g.fillRect(0, 0, W, W);
  g.imageSmoothingEnabled = true; g.drawImage(base, 0, 0, W, W); g.drawImage(fog, 0, 0, W, W);
  const P = (x, z) => [(x + WH + 0.5) * s, (z + WH + 0.5) * s];
  // retícula de carta
  g.strokeStyle = 'rgba(90,60,30,.18)'; g.lineWidth = 1; for (let k = 1; k < 8; k++) { const v = (k / 8) * W; g.beginPath(); g.moveTo(v, 0); g.lineTo(v, W); g.moveTo(0, v); g.lineTo(W, v); g.stroke(); }
  g.textAlign = 'center'; g.textBaseline = 'middle';
  for (const k in SITES) if (o.sites.has(k) && SITES[k].r && k !== 'port') { const [px, py] = P(SITES[k].x, SITES[k].z); g.fillStyle = 'rgba(60,38,20,.9)'; g.beginPath(); g.arc(px, py, 4, 0, 6.29); g.fill(); g.font = 'italic 600 15px Georgia, serif'; g.lineWidth = 4; g.strokeStyle = 'rgba(240,226,190,.85)'; g.strokeText(SITES[k].name, px, py - 14); g.fillText(SITES[k].name, px, py - 14); }
  for (const b of o.bottles) { const [px, py] = P(b.x, b.z); g.fillStyle = '#fff'; g.strokeStyle = '#2f7f6e'; g.lineWidth = 2; g.beginPath(); g.arc(px, py, 5, 0, 6.29); g.fill(); g.stroke(); }
  g.strokeStyle = '#d2412c'; g.lineWidth = 4; g.lineCap = 'round';
  for (const m of o.marks) { const [px, py] = P(m.x, m.z); g.beginPath(); g.moveTo(px - 7, py - 7); g.lineTo(px + 7, py + 7); g.moveTo(px + 7, py - 7); g.lineTo(px - 7, py + 7); g.stroke(); }
  { const [px, py] = P(o.port.x, o.port.z); g.fillStyle = '#f2c357'; g.strokeStyle = '#3a2619'; g.lineWidth = 2.5; g.beginPath(); g.arc(px, py, 10, 0, 6.29); g.fill(); g.stroke(); g.fillStyle = '#3a2619'; g.font = '700 13px system-ui'; g.fillText('L', px, py + 0.5); }
  if (o.pin) { const [px, py] = P(o.pin.x, o.pin.z); g.fillStyle = '#2b7de0'; g.strokeStyle = '#fff'; g.lineWidth = 2.5; g.beginPath(); g.moveTo(px, py); g.arc(px, py - 16, 8, Math.PI * 0.8, Math.PI * 2.2); g.closePath(); g.fill(); g.stroke(); }
  // la barca
  const [bx, by] = P(o.x, o.z); g.save(); g.translate(bx, by); g.rotate(Math.PI - o.ang);
  g.fillStyle = '#fff4dc'; g.strokeStyle = '#3a2619'; g.lineWidth = 2.5; g.beginPath(); g.moveTo(0, -13); g.lineTo(8.5, 10); g.lineTo(0, 5); g.lineTo(-8.5, 10); g.closePath(); g.fill(); g.stroke(); g.restore();
  g.fillStyle = '#c0392b'; g.font = '700 22px Georgia, serif'; g.fillText('N', W / 2, 18);
}
export const fullToWorld = (cvs, px, py) => { const s = cvs.clientWidth / N; return { x: px / s - WH - 0.5, z: py / s - WH - 0.5 }; };
