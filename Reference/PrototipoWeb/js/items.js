// Pecio — tesoros, maletín espacial (rotar, encajar, combinar, engastar), Lonja y bitácora
import { S, bus, UPG, upVal, fmt } from './state.js';

export const DEFS = {
  doblones: { n: 'Doblones', w: 1, h: 1, v: 60, kg: 0.2, cat: 'oro', d: 'Monedas de oro con la efigie borrada por la sal. Se apilan hasta cinco en la misma casilla.' },
  perla: { n: 'Perla', w: 1, h: 1, v: 110, kg: 0.1, cat: 'gemas', d: 'Blanca y perfecta. Algunos ídolos tienen las cuencas a su medida.' },
  perla_negra: { n: 'Perla negra', w: 1, h: 1, v: 320, kg: 0.1, cat: 'gemas', d: 'Solo crece en la oscuridad de La Garganta. Muy codiciada.' },
  rubi: { n: 'Rubí', w: 1, h: 1, v: 160, kg: 0.1, cat: 'gemas', d: 'Rojo como una brasa bajo el agua. Encaja en la corona.' },
  zafiro: { n: 'Zafiro', w: 1, h: 1, v: 190, kg: 0.1, cat: 'gemas', d: 'Azul profundo. Encaja en la corona.' },
  esmeralda: { n: 'Esmeralda', w: 1, h: 1, v: 175, kg: 0.1, cat: 'gemas', d: 'Verde de laguna. Encaja en la corona.' },
  corona: { n: 'Corona del Rey Ahogado', w: 2, h: 2, v: 450, kg: 1.2, cat: 'oro', d: 'Tiene tres engastes vacíos. Cada gema vale 1,5 veces más montada; el juego completo multiplica la corona ×1,6.', sockets: ['rubi', 'zafiro', 'esmeralda'], max: 3 },
  idolo: { n: 'Ídolo de jade', w: 1, h: 2, v: 380, kg: 2, cat: 'arte', d: 'Sus cuencas vacías esperan dos perlas. Dos perlas iguales lo despiertan del todo (×1,5).', sockets: ['perla', 'perla_negra'], max: 2 },
  anfora_cuello: { n: 'Cuello de ánfora', w: 1, h: 1, v: 45, kg: 0.4, cat: 'arte', set: 'anfora', d: 'Un fragmento. Junto a las otras dos piezas, el ánfora vale muchísimo más.' },
  anfora_asa: { n: 'Asas de ánfora', w: 1, h: 1, v: 40, kg: 0.3, cat: 'arte', set: 'anfora', d: 'Un fragmento. Junto a las otras dos piezas, el ánfora vale muchísimo más.' },
  anfora_cuerpo: { n: 'Cuerpo de ánfora', w: 1, h: 2, v: 90, kg: 1.2, cat: 'arte', set: 'anfora', d: 'La pieza mayor. Faltan el cuello y las asas.' },
  anfora_inc: { n: 'Ánfora incompleta', w: 1, h: 2, v: 0, kg: 1.6, cat: 'arte', set: 'anfora', partial: true, d: 'Casi está. Falta una pieza.' },
  anfora: { n: 'Ánfora restaurada', w: 1, h: 2, v: 900, kg: 2, cat: 'arte', d: 'Tres fragmentos que vuelven a ser una sola pieza de museo.' },
  carta_a: { n: 'Trozo de carta (I)', w: 1, h: 1, v: 20, kg: 0.05, cat: 'arte', set: 'carta', d: 'Un tercio de una carta náutica. Úne los tres trozos para leerla.' },
  carta_b: { n: 'Trozo de carta (II)', w: 1, h: 1, v: 20, kg: 0.05, cat: 'arte', set: 'carta', d: 'Un tercio de una carta náutica. Úne los tres trozos para leerla.' },
  carta_c: { n: 'Trozo de carta (III)', w: 1, h: 1, v: 20, kg: 0.05, cat: 'arte', set: 'carta', d: 'Un tercio de una carta náutica. Úne los tres trozos para leerla.' },
  carta_inc: { n: 'Carta incompleta', w: 1, h: 1, v: 0, kg: 0.1, cat: 'arte', set: 'carta', partial: true, d: 'Dos tercios. Ya se intuye una X sobre la fosa.' },
  carta: { n: 'Carta de La Garganta', w: 2, h: 1, v: 150, kg: 0.15, cat: 'arte', d: 'Marca con una X el lugar del cofre del Rey Ahogado, en la fosa del sur.' },
  lingote: { n: 'Lingote de plata', w: 2, h: 1, v: 260, kg: 3, cat: 'oro', d: 'Pesado. Hunde el barco unos centímetros.' },
  caliz: { n: 'Cáliz votivo', w: 1, h: 2, v: 420, kg: 1, cat: 'oro', d: 'Oro con cuatro rubíes diminutos incrustados.' },
  brujula: { n: 'Brújula de latón', w: 1, h: 1, v: 210, kg: 0.5, cat: 'arte', d: 'Todavía señala el norte. Los capitanes la adoran.' },
  concrecion: { n: 'Concreción', w: 2, h: 2, v: 25, kg: 3.5, cat: 'basura', d: 'Un bloque de coral y óxido con algo dentro. En la Lonja te la limpian por 40 doblones… a ver qué sale.' },
  bota: { n: 'Bota vieja', w: 1, h: 2, v: 3, kg: 1, cat: 'basura', d: 'Una bota. Solo una.' },
  botella: { n: 'Botella con mensaje', w: 1, h: 2, v: 12, kg: 0.4, cat: 'basura', d: 'Hay un papel enrollado dentro.' },
  mascara: { n: 'Máscara del Pozo', w: 2, h: 2, v: 1200, kg: 1.5, cat: 'oro', d: 'Oro batido con ojos de nácar. La dejaron en el fondo del Pozo Azul como ofrenda: nadie esperaba que alguien bajara tanto.' },
  cofre: { n: 'Cofre del Rey Ahogado', w: 3, h: 2, v: 2400, kg: 6, cat: 'oro', d: 'Rebosante de oro. Ocupa medio maletín y pesa como un ancla.' },
};
export const SETS = {
  anfora: { parts: ['anfora_cuello', 'anfora_asa', 'anfora_cuerpo'], inc: 'anfora_inc', full: 'anfora' },
  carta: { parts: ['carta_a', 'carta_b', 'carta_c'], inc: 'carta_inc', full: 'carta' },
};
export const NOTES = [
  '«Al Rey Ahogado le arrancaron la corona antes de hundirse con su flota. Dicen que el Coloso todavía la busca con la mano abierta.»',
  '«Las tres gemas se repartieron por el mar: el fuego en la mano de piedra, el azul en el vientre de La Garza, el verde donde nadan los guardianes.»',
  '«Los guardianes de la laguna no muerden. Nadan en círculo sobre lo que custodian.»',
  '«Partí la carta en tres para que nadie la leyera entera. Si la unes, no te entretengas sobre La Garganta: algo largo duerme allí y odia las burbujas.»',
];
const CAT = { oro: 'Oro y plata', gemas: 'Gemas y perlas', arte: 'Arte y antigüedades', basura: 'Chatarra' };
const ORDERS = [
  { k: 'anfora', n: 'Ánfora restaurada', who: 'Ondina, coleccionista', m: 1.5, t: (i) => i.id === 'anfora' },
  { k: 'corona', n: 'Corona con 2 gemas o más', who: 'Gremio de joyeros', m: 1.35, t: (i) => i.id === 'corona' && i.ex.g.length >= 2 },
  { k: 'negra', n: 'Perla negra', who: 'La Marquesa de Albor', m: 1.6, t: (i) => i.id === 'perla_negra' },
  { k: 'plata', n: 'Lingote de plata', who: 'Casa de la Moneda', m: 1.4, t: (i) => i.id === 'lingote' },
  { k: 'pila', n: 'Pila de 5 doblones', who: 'Banco de Albor', m: 1.3, t: (i) => i.id === 'doblones' && i.ex.count >= 5 },
  { k: 'brujula', n: 'Brújula de latón', who: 'Capitana Ribera', m: 1.7, t: (i) => i.id === 'brujula' },
  { k: 'idolo', n: 'Ídolo con ojos', who: 'Museo del Puerto', m: 1.5, t: (i) => i.id === 'idolo' && i.ex.g.length >= 1 },
  { k: 'caliz', n: 'Cáliz votivo', who: 'El obispo', m: 1.45, t: (i) => i.id === 'caliz' },
  { k: 'gema', n: 'Cualquier gema suelta', who: 'Taller de Lía', m: 1.3, t: (i) => ['rubi', 'zafiro', 'esmeralda'].includes(i.id) },
];
export function newDay() {
  S.demand = ['oro', 'gemas', 'arte'][Math.floor(Math.random() * 3)];
  const pool = ORDERS.slice().sort(() => Math.random() - 0.5);
  S.orders = pool.slice(0, 3).map((o) => o.k);
}

export const Inv = { cols: 6, rows: 5, items: [] };
let UID = 1;
export function makeItem(id, ex = {}) {
  const e = JSON.parse(JSON.stringify(ex || {}));
  if (id === 'doblones' && !e.count) e.count = 1;
  if (DEFS[id].sockets && !e.g) e.g = [];
  if (DEFS[id].partial && !e.parts) e.parts = [];
  return { uid: UID++, id, ex: e, x: 0, y: 0, r: 0 };
}
export const fp = (it) => { const d = DEFS[it.id]; return it.r ? [d.h, d.w] : [d.w, d.h]; };
const partsOf = (it) => (DEFS[it.id].partial ? it.ex.parts : [it.id]);
export function itemName(it) {
  const d = DEFS[it.id];
  if (it.id === 'doblones') return it.ex.count > 1 ? `${it.ex.count} doblones` : '1 doblón';
  if (it.id === 'corona' && it.ex.g.length === 3) return 'Corona del Rey Ahogado, restaurada';
  if (it.id === 'idolo' && it.ex.g.length === 2) return 'Ídolo de jade despierto';
  if (d.partial) return `${d.n} (${it.ex.parts.length}/3)`;
  return d.n;
}
export function valueOf(it) {
  const d = DEFS[it.id];
  if (it.id === 'doblones') return 60 * it.ex.count;
  if (d.partial) return Math.round(it.ex.parts.reduce((s, p) => s + DEFS[p].v, 0) * 1.15);
  if (it.id === 'corona') { let v = d.v + it.ex.g.reduce((s, x) => s + DEFS[x].v * 1.5, 0); if (it.ex.g.length === 3) v *= 1.6; return Math.round(v); }
  if (it.id === 'idolo') { const p = it.ex.g; let v = d.v + p.reduce((s, x) => s + DEFS[x].v * 1.8, 0); if (p.length === 2 && p[0] === p[1]) v *= 1.5; return Math.round(v); }
  return d.v;
}
export function weightOf(it) { const d = DEFS[it.id]; return it.id === 'doblones' ? d.kg * it.ex.count : d.kg + (it.ex.g ? it.ex.g.length * 0.1 : 0); }
export const totalWeight = () => Inv.items.reduce((s, i) => s + weightOf(i), 0) + (held ? weightOf(held) : 0);
const iconEx = (it) => (it.id === 'doblones' ? { count: it.ex.count } : it.ex.g ? { g: it.ex.g } : it.ex.parts ? { parts: it.ex.parts } : {});
const icon = (it) => bus.icon(it.id, iconEx(it), DEFS[it.id].w, DEFS[it.id].h);

function occ() {
  const g = Array.from({ length: Inv.rows }, () => Array(Inv.cols).fill(null));
  for (const it of Inv.items) { const [w, h] = fp(it); for (let dy = 0; dy < h; dy++) for (let dx = 0; dx < w; dx++) if (g[it.y + dy]) g[it.y + dy][it.x + dx] = it; }
  return g;
}
export function fits(it, x, y, r) {
  const d = DEFS[it.id], [w, h] = r ? [d.h, d.w] : [d.w, d.h];
  if (x < 0 || y < 0 || x + w > Inv.cols || y + h > Inv.rows) return false;
  const g = occ(); for (let dy = 0; dy < h; dy++) for (let dx = 0; dx < w; dx++) { const o = g[y + dy][x + dx]; if (o && o !== it) return false; }
  return true;
}
export function autoPlace(it) {
  for (const r of [it.r, 1 - it.r]) for (let y = 0; y < Inv.rows; y++) for (let x = 0; x < Inv.cols; x++)
    if (fits(it, x, y, r)) { it.x = x; it.y = y; it.r = r; if (!Inv.items.includes(it)) Inv.items.push(it); return true; }
  return false;
}
export function resizeInv() {
  const [c, r] = upVal('case'); Inv.cols = c; Inv.rows = r;
}
export function combo(a, b) {
  if (a.id === 'doblones' && b.id === 'doblones') return b.ex.count < 5 ? 'stack' : null;
  const da = DEFS[a.id], db = DEFS[b.id];
  if (db.sockets && db.sockets.includes(a.id)) return 'intoB';
  if (da.sockets && da.sockets.includes(b.id)) return 'intoA';
  if (da.set && da.set === db.set) { const pa = partsOf(a), pb = partsOf(b); if (!pa.some((p) => pb.includes(p))) return 'set'; }
  return null;
}
function hint(it) {
  const id = it.id, d = DEFS[id];
  if (id === 'doblones') return 'otros doblones (pila de 5)';
  if (id === 'corona') return 'rubí, zafiro, esmeralda';
  if (['rubi', 'zafiro', 'esmeralda'].includes(id)) return 'la Corona del Rey Ahogado';
  if (id === 'perla' || id === 'perla_negra') return 'el Ídolo de jade';
  if (id === 'idolo') return 'perlas';
  if (d.set === 'anfora') return 'los demás fragmentos de ánfora';
  if (d.set === 'carta') return 'los demás trozos de carta';
  return '';
}

// ---------- precios de la Lonja ----------
export function priceOf(it) {
  const d = DEFS[it.id]; let m = d.cat === S.demand ? 1.3 : 1; let order = null;
  for (const k of S.orders) { const o = ORDERS.find((x) => x.k === k); if (o && o.t(it) && (!order || o.m > order.m)) order = o; }
  if (order) m *= order.m;
  return { price: Math.round(valueOf(it) * m), order, demand: d.cat === S.demand };
}

// ---------- interfaz del maletín ----------
const $ = (s) => document.querySelector(s);
let sel = null, drag = null, sellConfirm = false, dropConfirm = null;
let held = null, heldFrom = null, ctx = { mode: 'view' }, CELL = 56, tab = 'up', lastPt = { x: 0, y: 0 }, infoIt = null;
export const isHolding = () => !!held;
const gridEl = () => $('#grid');

function computeCell() {
  const w = innerWidth, wide = w > 940, shop = ctx.mode === 'shop';
  const avail = Math.min(w - 40, 1240) - (wide ? (shop ? 640 : 330) : 0);
  const availH = innerHeight - (wide ? 230 : 420);
  CELL = Math.max(34, Math.min(66, Math.floor(avail / Inv.cols), Math.floor(Math.max(availH, 200) / Inv.rows)));
}
function itemHTML(it) {
  const d = DEFS[it.id], [w, h] = fp(it);
  const iw = d.w * CELL, ih = d.h * CELL, ow = w * CELL, oh = h * CELL;
  const img = `<img alt="" draggable="false" src="${icon(it)}" style="width:${iw}px;height:${ih}px;left:${(ow - iw) / 2}px;top:${(oh - ih) / 2}px;transform:rotate(${it.r ? 90 : 0}deg)">`;
  const badge = it.id === 'doblones' ? `<span class="badge">×${it.ex.count}</span>` : it.ex.g && it.ex.g.length ? `<span class="badge">${it.ex.g.length}/${d.max}</span>` : '';
  return { img, badge, w: ow, h: oh };
}
export function renderGrid() {
  computeCell();
  const g = gridEl(); g.style.width = Inv.cols * CELL + 'px'; g.style.height = Inv.rows * CELL + 'px'; g.style.setProperty('--c', CELL + 'px');
  g.innerHTML = Inv.items.map((it) => { const H = itemHTML(it); return `<div class="it${sel === it ? ' sel' : ''}" data-uid="${it.uid}" style="left:${it.x * CELL}px;top:${it.y * CELL}px;width:${H.w}px;height:${H.h}px">${H.img}${H.badge}</div>`; }).join('') + '<div id="ghost"></div>';
  const v = Inv.items.reduce((s, i) => s + valueOf(i), 0) + (held ? valueOf(held) : 0);
  $('#cWeight').textContent = `Carga ${totalWeight().toFixed(1).replace('.', ',')} kg`;
  $('#cValue').textContent = `Tasación ${fmt(v)} doblones`;
  renderHeld(); updateGhost();
}
function renderHeld() {
  const el = $('#held');
  if (!held) { el.innerHTML = ''; el.style.display = 'none'; return; }
  const H = itemHTML(held); el.style.display = 'block'; el.style.width = H.w + 'px'; el.style.height = H.h + 'px';
  el.innerHTML = H.img + H.badge; moveHeld();
}
function moveHeld() { const el = $('#held'); if (!held) return; const [w, h] = fp(held); el.style.transform = `translate(${lastPt.x - (w * CELL) / 2}px,${lastPt.y - (h * CELL) / 2}px)`; }
function evalDrop(px, py) {
  if (!held) return null;
  const r = gridEl().getBoundingClientRect(); const cx = (px - r.left) / CELL, cy = (py - r.top) / CELL;
  if (px < r.left || px > r.right || py < r.top || py > r.bottom) return { type: 'out' };
  const [w, h] = fp(held); const gx = Math.round(cx - w / 2), gy = Math.round(cy - h / 2);
  const t = occ()[Math.floor(cy)]?.[Math.floor(cx)];
  if (t && combo(held, t)) return { type: 'combine', target: t };
  if (fits(held, gx, gy, held.r)) return { type: 'place', x: gx, y: gy };
  return { type: 'block', x: Math.max(0, Math.min(Inv.cols - w, gx)), y: Math.max(0, Math.min(Inv.rows - h, gy)) };
}
function updateGhost() {
  const gh = $('#ghost'); if (!gh) return;
  const e = evalDrop(lastPt.x, lastPt.y);
  if (!e || e.type === 'out') { gh.style.display = 'none'; return; }
  gh.style.display = 'block';
  if (e.type === 'combine') { const t = e.target, [w, h] = fp(t); Object.assign(gh.style, { left: t.x * CELL + 'px', top: t.y * CELL + 'px', width: w * CELL + 'px', height: h * CELL + 'px' }); gh.className = 'combine'; gh.dataset.l = 'Combinar'; return; }
  const [w, h] = fp(held); Object.assign(gh.style, { left: e.x * CELL + 'px', top: e.y * CELL + 'px', width: w * CELL + 'px', height: h * CELL + 'px' });
  gh.className = e.type === 'place' ? 'ok' : 'no'; gh.dataset.l = '';
}

function showInfo(it, isHeld) {
  infoIt = it; if (it) sellConfirm = false; const el = $('#cInfo');
  if (!it) {
    let sh = '';
    if (ctx.mode === 'shop' && Inv.items.length) {
      const tot = Inv.items.reduce((v, i) => v + priceOf(i).price, 0), comb = Inv.items.filter((i) => Inv.items.some((o) => o !== i && (combo(i, o) || combo(o, i)))).length;
      sh = `<p class="muted">Toca un tesoro para venderlo suelto, o vende todo de una vez.</p><div class="acts"><button class="btn ${sellConfirm ? 'gold' : ''}" data-a="sellall">${sellConfirm ? `Confirmar: ${Inv.items.length} piezas por ${fmt(tot)}` : `Vender todo · ${fmt(tot)}`}</button></div>${sellConfirm && comb ? `<p class="hint">Ojo: ${comb} de esas piezas aún se pueden combinar y valdrían más.</p>` : ''}`;
    }
    el.innerHTML = `<h3>${ctx.mode === 'shop' ? 'Lonja de Puerto Albor' : 'Tu maletín'}</h3><p class="muted">Toca un tesoro para ver qué puedes hacer con él. <b>Arrástralo</b> para moverlo y suéltalo sobre otra pieza compatible para <b>combinarlas</b>: gemas en la corona, perlas en el ídolo, fragmentos que encajan, doblones que se apilan. <b>R</b> o clic derecho lo gira.</p>${sh}`;
    return;
  }
  const d = DEFS[it.id], [w, h] = [d.w, d.h], v = valueOf(it), hn = hint(it);
  let s = `<div class="ii"><img alt="" src="${icon(it)}" style="aspect-ratio:${w}/${h}"></div><h3>${itemName(it)}</h3>`;
  s += `<p class="meta"><span>Tasación <b>${fmt(v)}</b></span><span>${weightOf(it).toFixed(1).replace('.', ',')} kg</span><span>${w}×${h}</span><span>${CAT[d.cat]}</span></p><p>${d.d}</p>`;
  if (d.sockets) s += `<p class="sock">${Array.from({ length: d.max }, (_, k) => `<i class="${it.ex.g[k] || 'empty'}"></i>`).join('')}<span>${it.ex.g.length}/${d.max} engastes</span></p>`;
  if (hn) s += `<p class="hint">Combina con ${hn}.</p>`;
  if (it.id === 'botella' && it.ex.read) s += `<blockquote>${it.ex.note >= 0 ? NOTES[it.ex.note] : 'Dentro solo hay arena húmeda y el dibujo de un barco. Bonito, pero no vale nada.'}</blockquote>`;
  if (isHeld) {
    s += '<div class="acts">';
    s += `<button class="btn small" data-a="rot">Girar <kbd>R</kbd></button>`;
    if (it.id === 'botella' && !it.ex.read) s += `<button class="btn small" data-a="read">Leer el mensaje</button>`;
    if (ctx.mode === 'shop') {
      const p = priceOf(it);
      s += `<button class="btn gold" data-a="sell">Vender · ${fmt(p.price)}</button>`;
      if (p.order) s += `<p class="order">Encargo de ${p.order.who}: ×${String(p.order.m).replace('.', ',')}</p>`;
      else if (p.demand) s += `<p class="order">Demanda del día: ×1,3</p>`;
      if (it.id === 'concrecion') s += `<button class="btn" data-a="clean">Limpiar · 40</button>`;
    }
    s += ctx.mode === 'shop' ? '</div>' : `<button class="btn small ghost" data-a="drop">${dropConfirm === it ? '¿Seguro? Pulsa otra vez' : 'Devolver al mar'}</button></div>`;
  } else s += `<p class="muted small">Toca para seleccionarlo; arrástralo para moverlo.</p>`;
  el.innerHTML = s;
}
function deny(msg) { bus.sfx('deny'); bus.toast(msg, 'bad'); const g = gridEl(); g.classList.remove('shake'); void g.offsetWidth; g.classList.add('shake'); }

function doCombine(a, b) {
  const t = combo(a, b);
  if (t === 'stack') { const tot = a.ex.count + b.ex.count; b.ex.count = Math.min(5, tot); const rem = tot - b.ex.count; if (rem > 0) a.ex.count = rem; else held = null; bus.sfx('coin'); sel = b; showInfo(held || b, true); return; }
  if (t === 'intoB' || t === 'intoA') {
    const host = t === 'intoB' ? b : a, gem = t === 'intoB' ? a : b, hd = DEFS[host.id];
    if (host.id === 'corona' && host.ex.g.includes(gem.id)) return deny(`La corona ya tiene ${DEFS[gem.id].n.toLowerCase()}.`);
    if (host.ex.g.length >= hd.max) return deny('No quedan engastes libres.');
    host.ex.g.push(gem.id);
    if (t === 'intoB') held = null; else Inv.items.splice(Inv.items.indexOf(b), 1);
    bus.sfx('combine'); bus.tel('combine', { id: host.id, g: gem.id, v: valueOf(host) });
    if (host.id === 'corona' && host.ex.g.length === 3) { S.flags.add('corona'); bus.toast('¡La corona brilla completa! Su valor se dispara.', 'gold'); }
    else if (host.id === 'idolo' && host.ex.g.length === 2) { S.flags.add('idolo'); bus.toast('El ídolo abre los ojos.', 'gold'); }
    else bus.toast(`${DEFS[gem.id].n} engastado. Tasación: ${fmt(valueOf(host))}`, 'gold');
    sel = host; showInfo(held || host, true); return;
  }
  if (t === 'set') {
    const set = SETS[DEFS[a.id].set], parts = [...partsOf(a), ...partsOf(b)], full = parts.length === set.parts.length;
    const res = makeItem(full ? set.full : set.inc, full ? {} : { parts });
    Inv.items.splice(Inv.items.indexOf(b), 1);
    res.x = b.x; res.y = b.y; res.r = b.r;
    if (fits(res, b.x, b.y, b.r)) Inv.items.push(res);
    else if (fits(res, b.x, b.y, 1 - b.r)) { res.r = 1 - b.r; Inv.items.push(res); }
    else if (!autoPlace(res)) { Inv.items.push(b); return deny('No hay hueco para la pieza unida. Haz sitio primero.'); }
    held = null; S.found.add(res.id); bus.sfx('combine'); bus.tel('combine', { id: res.id, v: valueOf(res) });
    if (full) { S.flags.add(set.full); bus.toast(`${DEFS[set.full].n}: ¡pieza completa!`, 'gold'); if (set.full === 'carta') bus.onCarta(); }
    else bus.toast('Las piezas encajan. Falta una.', 'gold');
    sel = res; showInfo(res, true); return;
  }
}

const itemAt = (x, y) => { const g = gridEl().getBoundingClientRect(); return occ()[Math.floor((y - g.top) / CELL)]?.[Math.floor((x - g.left) / CELL)]; };
function placeHeld(px, py) {
  const r = evalDrop(px, py);
  if (!r || r.type === 'out') return false;
  if (r.type === 'place') { held.x = r.x; held.y = r.y; Inv.items.push(held); const it = held; held = null; heldFrom = null; bus.sfx('place'); sel = it; showInfo(it, true); }
  else if (r.type === 'combine') doCombine(held, r.target);
  else { deny('No cabe ahí.'); return false; }
  return true;
}
function returnHeld() {
  if (!held || !heldFrom || heldFrom === 'world') return;
  held.x = heldFrom.x; held.y = heldFrom.y; held.r = heldFrom.r;
  if (fits(held, held.x, held.y, held.r)) Inv.items.push(held); else if (!autoPlace(held)) return;
  sel = held; held = null; heldFrom = null; showInfo(sel, true);
}
function onGridDown(e) {
  e.preventDefault(); lastPt = { x: e.clientX, y: e.clientY };
  if (held) { placeHeld(e.clientX, e.clientY); renderGrid(); return; }
  const it = itemAt(e.clientX, e.clientY);
  if (!it) { sel = null; showInfo(null); renderGrid(); return; }
  sel = it; drag = { x: e.clientX, y: e.clientY, it, on: false };
  bus.sfx('click'); showInfo(it, true); renderGrid();
}
function onMove(e) {
  if (S.mode !== 'case') return;
  lastPt = { x: e.clientX, y: e.clientY };
  if (drag && !drag.on && Math.hypot(e.clientX - drag.x, e.clientY - drag.y) > 6 && Inv.items.includes(drag.it)) {
    drag.on = true; held = drag.it; heldFrom = { x: held.x, y: held.y, r: held.r }; Inv.items.splice(Inv.items.indexOf(held), 1); sel = null; renderGrid();
  }
  if (held) { moveHeld(); updateGhost(); return; }
  if (!sel) { const it = itemAt(e.clientX, e.clientY); if (it && it !== infoIt) { showInfo(it, false); gridEl().querySelectorAll('.it').forEach((n) => n.classList.toggle('hov', +n.dataset.uid === it.uid)); } }
}
function onUp(e) {
  if (!drag) return;
  const d = drag; drag = null;
  if (d.on && held) { placeHeld(e.clientX, e.clientY); if (held) returnHeld(); renderGrid(); if (sel) showInfo(sel, true); }
}
function rotate() {
  if (held) { const d = DEFS[held.id]; if (d.w === d.h) { held.r = 0; return; } held.r = 1 - held.r; bus.sfx('click'); renderHeld(); updateGhost(); return; }
  if (!sel || DEFS[sel.id].w === DEFS[sel.id].h) return;
  const i = Inv.items.indexOf(sel); if (i < 0) return;
  Inv.items.splice(i, 1); sel.r = 1 - sel.r;
  if (!fits(sel, sel.x, sel.y, sel.r)) { sel.r = 1 - sel.r; Inv.items.splice(i, 0, sel); return deny('No hay sitio para girarlo aquí. Arrástralo a un hueco.'); }
  Inv.items.splice(i, 0, sel); bus.sfx('click'); renderGrid();
}
const detach = (it) => { if (it === held) { held = null; heldFrom = null; } else { const i = Inv.items.indexOf(it); if (i >= 0) Inv.items.splice(i, 1); } if (sel === it) sel = null; };
function sellOne(it) {
  const p = priceOf(it); S.gold += p.price; S.stats.sold++; S.stats.earned += p.price; S.flags.add('sold_' + it.id);
  bus.tel('sell', { id: it.id, price: p.price, order: p.order ? p.order.k : null, demand: p.demand });
  if (p.order) S.orders = S.orders.filter((k) => k !== p.order.k);
  if (it.id === 'cofre') S.flags.add('cofre');
  detach(it); return p;
}

function act(a) {
  if (a === 'rot') { rotate(); return; }
  if (a === 'sellall') {
    if (!Inv.items.length) return;
    if (!sellConfirm) { sellConfirm = true; showInfo(null); return; }
    let tot = 0, n = 0; for (const it of Inv.items.slice()) { tot += sellOne(it).price; n++; }
    sellConfirm = false; bus.sfx('sell'); bus.toast(`Vendes ${n} piezas · +${fmt(tot)}`, 'gold'); showInfo(null); renderShop(); bus.hud(); renderGrid(); return;
  }
  const it = held || sel; if (!it) return;
  if (a === 'read') { it.ex.read = true; if (it.ex.note >= 0) S.notes.add(it.ex.note); bus.sfx('click'); showInfo(it, true); }
  else if (a === 'sell') {
    const p = sellOne(it);
    bus.toast(p.order ? `Encargo cumplido para ${p.order.who}: +${fmt(p.price)}` : `Vendido: ${itemName(it)} · +${fmt(p.price)}`, 'gold');
    bus.sfx('sell'); showInfo(null); renderShop(); bus.hud();
  } else if (a === 'clean') {
    if (S.gold < 40) return deny('No tienes 40 doblones.');
    S.gold -= 40; const r = Math.random(); bus.tel('clean');
    const out = r < 0.3 ? ['doblones', { count: 3 }] : r < 0.48 ? ['perla', {}] : r < 0.63 ? [['rubi', 'zafiro', 'esmeralda'][Math.floor(Math.random() * 3)], {}] : r < 0.73 ? ['brujula', {}] : r < 0.83 ? ['caliz', {}] : r < 0.9 ? ['perla_negra', {}] : ['bota', {}];
    const n = makeItem(out[0], out[1]); n.r = 0; S.found.add(n.id);
    const wasHeld = it === held, px = it.x, py = it.y; detach(it);
    if (wasHeld) { held = n; } else { n.x = px; n.y = py; if (fits(n, px, py, 0)) { Inv.items.push(n); sel = n; } else if (autoPlace(n)) sel = n; else { held = n; heldFrom = 'world'; } }
    bus.sfx(out[0] === 'bota' ? 'deny' : 'combine'); bus.toast(out[0] === 'bota' ? 'Dentro había… una bota.' : `¡Dentro había: ${itemName(n)}!`, out[0] === 'bota' ? 'bad' : 'gold');
    showInfo(n, true); bus.hud();
  } else if (a === 'drop' && valueOf(it) >= 150 && dropConfirm !== it) { dropConfirm = it; showInfo(it);
  } else if (a === 'drop') { bus.tel('drop', { id: it.id }); detach(it); bus.dropToWorld(it); bus.toast(`${itemName(it)} vuelve al fondo.`); showInfo(null); }
  renderGrid();
}

// ---------- Lonja ----------
function renderShop() {
  if (ctx.mode !== 'shop') return;
  $('#shopTabs').innerHTML = [['up', 'Mejoras'], ['ord', 'Encargos'], ['debt', 'Deuda']].map(([k, n]) => `<button class="tab${tab === k ? ' on' : ''}" data-tab="${k}">${n}</button>`).join('');
  let s = '';
  if (tab === 'up') {
    s = Object.entries(UPG).map(([k, u]) => {
      const lv = S.ups[k], max = lv >= u.cost.length, cost = u.cost[lv];
      return `<div class="up"><div><b>${u.n}</b> <span class="pips">${u.vals.map((_, i) => `<i class="${i <= lv ? 'on' : ''}"></i>`).join('')}</span><p>${u.d} <span class="muted">${u.fmt(u.vals[lv])}${max ? '' : ' → ' + u.fmt(u.vals[lv + 1])}</span></p></div>${max ? '<span class="muted small">Al máximo</span>' : `<button class="btn small${S.gold >= cost ? ' gold' : ''}" data-up="${k}" ${S.gold >= cost ? '' : 'disabled'}>${fmt(cost)}</button>`}</div>`;
    }).join('');
  } else if (tab === 'ord') {
    s = `<p class="demand">Demanda de hoy: <b>${CAT[S.demand]}</b> se paga ×1,3.</p>`;
    s += S.orders.length ? S.orders.map((k) => { const o = ORDERS.find((x) => x.k === k); return `<div class="ordr"><b>${o.n}</b><span>${o.who}</span><em>×${String(o.m).replace('.', ',')}</em></div>`; }).join('') : '<p class="muted">Has cumplido todos los encargos de hoy. Mañana habrá más.</p>';
    s += `<button class="btn small ghost" data-a2="junk">Vender toda la chatarra</button>`;
  } else {
    const paid = 6000 - S.debt;
    s = `<p>El astillero Medusa te reclama lo que costó reflotar tu barca.</p><div class="bar big"><i style="width:${(paid / 6000) * 100}%"></i></div><p class="debtline"><b>${fmt(S.debt)}</b> doblones pendientes</p>`;
    s += S.debt > 0 ? `<div class="acts">${[250, 1000].map((v) => `<button class="btn small" data-pay="${v}" ${S.gold >= Math.min(v, S.debt) ? '' : 'disabled'}>Pagar ${fmt(Math.min(v, S.debt))}</button>`).join('')}<button class="btn small gold" data-pay="all" ${S.gold > 0 ? '' : 'disabled'}>Pagar todo lo posible</button></div>` : '<p class="gold-t">Deuda saldada. El mar es tuyo.</p>';
  }
  $('#shopBody').innerHTML = s;
}
function shopClick(e) {
  const t = e.target.closest('button'); if (!t) return;
  if (t.dataset.tab) { tab = t.dataset.tab; bus.sfx('click'); renderShop(); return; }
  if (t.dataset.up) { const k = t.dataset.up, c = UPG[k].cost[S.ups[k]]; if (S.gold < c) return; S.gold -= c; S.ups[k]++; bus.tel('upgrade', { k, lvl: S.ups[k], cost: c }); bus.sfx('upgrade'); bus.toast(`${UPG[k].n} mejorado.`, 'gold'); bus.applyUpgrades(); renderGrid(); renderShop(); bus.hud(); return; }
  if (t.dataset.pay) { const v = t.dataset.pay === 'all' ? Math.min(S.gold, S.debt) : Math.min(+t.dataset.pay, S.debt, S.gold); if (v <= 0) return; S.gold -= v; S.debt -= v; bus.tel('pay', { v }); bus.sfx('coin'); renderShop(); bus.hud(); if (S.debt <= 0 && !S.won) { S.won = true; setTimeout(() => bus.win(), 500); } return; }
  if (t.dataset.a2 === 'junk') { const junk = Inv.items.filter((i) => DEFS[i.id].cat === 'basura' && i.id !== 'concrecion'); if (!junk.length) return deny('No llevas chatarra.'); let sum = 0; for (const j of junk) { sum += priceOf(j).price; Inv.items.splice(Inv.items.indexOf(j), 1); } S.gold += sum; S.stats.earned += sum; bus.sfx('coin'); bus.toast(`Chatarra vendida: +${fmt(sum)}`, 'gold'); renderGrid(); renderShop(); bus.hud(); }
}

let openT = 0;
export function openCase(o = {}) {
  sel = null; drag = null; sellConfirm = false;
  ctx = { mode: o.mode || 'view' }; S.mode = 'case'; openT = performance.now(); bus.tel('case_open', { m: ctx.mode });
  $('#case').classList.remove('hidden');
  $('#shop').classList.toggle('hidden', ctx.mode !== 'shop');
  $('#case').classList.toggle('isshop', ctx.mode === 'shop');
  $('#cTitle').textContent = ctx.mode === 'shop' ? 'La Lonja de Puerto Albor' : ctx.mode === 'pickup' ? 'No cabe en el maletín' : 'Maletín';
  $('#cSub').textContent = ctx.mode === 'pickup' ? `${itemName(o.held)}. Haz sitio: muévelo, combínalo, devuelve algo al mar o deja esta pieza en el fondo.` : ctx.mode === 'shop' ? 'Vende, mejora tu equipo, cumple encargos y paga la deuda.' : 'Ordena tus tesoros. Las piezas combinadas valen más que por separado.';
  if (o.held) { held = o.held; heldFrom = 'world'; lastPt = { x: innerWidth / 2, y: innerHeight / 2 }; }
  renderGrid(); showInfo(held, !!held); renderShop();
  requestAnimationFrame(() => { if (held) { const r = gridEl().getBoundingClientRect(); lastPt = { x: r.left + r.width / 2, y: r.top + r.height / 2 }; moveHeld(); updateGhost(); } });
}
export function closeCase() {
  if (held) {
    if (heldFrom && heldFrom !== 'world') { held.x = heldFrom.x; held.y = heldFrom.y; held.r = heldFrom.r; if (fits(held, held.x, held.y, held.r)) Inv.items.push(held); else if (!autoPlace(held)) bus.dropToWorld(held); }
    else if (autoPlace(held)) bus.toast(`${itemName(held)} guardado.`);
    else { bus.dropToWorld(held); bus.toast('No cabía en el maletín: lo dejas en el fondo.', 'bad'); }
    held = null; heldFrom = null;
  }
  infoIt = null; sel = null; drag = null; $('#case').classList.add('hidden'); S.mode = 'play'; bus.tel('case_close'); bus.onClose();
}
export function sortCase() {
  const all = Inv.items.slice(); const snap = all.map((i) => [i.x, i.y, i.r]);
  Inv.items = []; all.sort((a, b) => DEFS[b.id].w * DEFS[b.id].h - DEFS[a.id].w * DEFS[a.id].h);
  for (const it of all) { it.r = 0; if (!autoPlace(it)) { Inv.items = all; all.forEach((i, k) => { [i.x, i.y, i.r] = snap[k]; }); return deny('No se pudo ordenar mejor.'); } }
  bus.sfx('place'); renderGrid();
}

// ---------- Bitácora ----------
export function renderLog() {
  const sites = [['port', 'Puerto Albor'], ['statue', 'El Coloso Dormido'], ['wreck', 'La Garza de Plata'], ['koi', 'Laguna de los Guardianes'], ['ruins', 'Isla de las Columnas'], ['trench', 'La Garganta']];
  const goals = [
    [S.debt <= 0, `Saldar la deuda con el astillero Medusa (${fmt(S.debt)} pendientes)`],
    [S.flags.has('corona'), 'Restaurar la Corona del Rey Ahogado con sus tres gemas'],
    [S.flags.has('carta'), 'Unir los tres trozos de la carta náutica'],
    [S.flags.has('cofre') || S.found.has('cofre'), 'Recuperar el Cofre del Rey Ahogado'],
    [S.flags.has('idolo'), 'Despertar al ídolo de jade'],
    [S.flags.has('anfora'), 'Restaurar un ánfora'],
  ];
  const cat = Object.keys(DEFS).filter((k) => !DEFS[k].partial);
  $('#logBody').innerHTML = `
    <section><h3>Objetivos</h3><ul class="goals">${goals.map(([d, t]) => `<li class="${d ? 'done' : ''}">${t}</li>`).join('')}</ul></section>
    <section><h3>Lugares</h3><ul class="sites">${sites.map(([k, n]) => `<li class="${S.sites.has(k) ? 'done' : ''}">${S.sites.has(k) ? n : '¿…?'}</li>`).join('')}</ul></section>
    <section class="wide"><h3>Catálogo de tesoros <span class="muted">${cat.filter((k) => S.found.has(k)).length}/${cat.length}</span></h3><div class="cat">${cat.map((k) => { const d = DEFS[k], f = S.found.has(k); return `<figure class="${f ? '' : 'unk'}"><img alt="" src="${bus.icon(k, k === 'doblones' ? { count: 3 } : d.sockets ? { g: [] } : {}, d.w, d.h)}"><figcaption>${f ? d.n : '¿?'}</figcaption></figure>`; }).join('')}</div></section>
    <section class="wide"><h3>Mensajes en botellas</h3>${S.notes.size ? [...S.notes].sort().map((n) => `<blockquote>${NOTES[n]}</blockquote>`).join('') : '<p class="muted">Aún no has leído ninguno. Coge una botella y pulsa «Leer el mensaje».</p>'}</section>`;
}

export function initCase() {
  gridEl().addEventListener('pointerdown', onGridDown);
  gridEl().addEventListener('contextmenu', (e) => { e.preventDefault(); rotate(); });
  addEventListener('pointermove', onMove);
  addEventListener('pointerup', onUp);
  addEventListener('pointercancel', onUp);
  $('#cInfo').addEventListener('click', (e) => { const b = e.target.closest('button'); if (b && b.dataset.a) act(b.dataset.a); });
  $('#shop').addEventListener('click', shopClick);
  $('#cClose').addEventListener('click', closeCase);
  $('#cSort').addEventListener('click', sortCase);
  addEventListener('keydown', (e) => { if (S.mode !== 'case') return; if (e.code === 'KeyR') rotate(); if (e.code === 'Escape' || e.code === 'Tab' || e.code === 'KeyI') { e.preventDefault(); if (e.timeStamp > openT + 30 && !e.repeat) closeCase(); } });
  addEventListener('resize', () => { if (S.mode === 'case') renderGrid(); });
  newDay();
}
