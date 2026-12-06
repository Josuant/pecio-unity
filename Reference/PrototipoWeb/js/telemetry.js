// Pecio — registro de la sesión de pruebas (solo en memoria; se copia como texto al final)
import { S } from './state.js';

const t0 = performance.now();
const ev = [];
const snaps = [];
let lastInput = performance.now(), idle = 0, idleN = 0, caseT = 0, caseOpen = null, diveT = null;
const now = () => Math.round((performance.now() - t0) / 100) / 10;
const clockStr = () => { const m = Math.floor(S.clock * 1440); return `${String(Math.floor(m / 60)).padStart(2, '0')}:${String(m % 60).padStart(2, '0')}`; };

export function log(type, data = {}) {
  ev.push({ t: now(), d: S.day, h: clockStr(), type, ...data });
  if (type === 'case_open') caseOpen = performance.now();
  if (type === 'case_close' && caseOpen) { caseT += (performance.now() - caseOpen) / 1000; caseOpen = null; }
  if (type === 'dive_start') diveT = performance.now();
}
export const diveSecs = () => (diveT ? Math.round((performance.now() - diveT) / 100) / 10 : 0);

export function input() {
  const n = performance.now(), gap = (n - lastInput) / 1000;
  if (gap > 15 && S.mode !== 'title') { idle += gap; idleN++; ev.push({ t: now(), d: S.day, h: clockStr(), type: 'idle', s: Math.round(gap) }); }
  lastInput = n;
}
export function snapshot(invValue) { snaps.push({ t: now(), gold: S.gold, debt: S.debt, inv: Math.round(invValue) }); }

const firstT = (type, f = () => true) => { const e = ev.find((x) => x.type === type && f(x)); return e ? e.t : null; };
const mmss = (s) => (s == null ? '—' : `${Math.floor(s / 60)}:${String(Math.round(s % 60)).padStart(2, '0')}`);

export function report() {
  const c = (type) => ev.filter((e) => e.type === type);
  const dives = c('dive_end'), sells = c('sell'), zones = [...new Set(c('zone').map((e) => e.z))];
  const earned = sells.reduce((s, e) => s + e.price, 0);
  const sum = {
    version: 1,
    duracion: now(),
    dias: S.day,
    oro: S.gold, deuda: S.debt, ganado_en_ventas: earned,
    deuda_pagada: c('pay').reduce((s, e) => s + e.v, 0),
    primera_inmersion: firstT('dive_start'), primera_recogida: firstT('pickup'), primera_combinacion: firstT('combine'),
    primera_venta: firstT('sell'), primera_mejora: firstT('upgrade'),
    inmersiones: dives.length,
    duracion_media_inmersion: dives.length ? Math.round(dives.reduce((s, e) => s + e.dur, 0) / dives.length) : 0,
    sin_aire: dives.filter((e) => e.why === 'air').length,
    inmersiones_vacias: dives.filter((e) => e.n === 0).length,
    recogidos: c('pickup').length, devueltos_al_mar: c('drop').length,
    combinaciones: c('combine').length, ventas: sells.length, encargos_cumplidos: sells.filter((e) => e.order).length,
    concreciones_limpiadas: c('clean').length, mejoras: c('upgrade').map((e) => `${e.k}${e.lvl}`),
    rafagas: c('gust').length, botellas: c('bottle').length, mapas_de_botella_encontrados: ev.filter((e) => e.type === 'pickup' && e.bm).length,
    mordiscos: c('bite').length, zonas_visitadas: zones,
    tiempo_en_maletin: Math.round(caseT), pausas_largas: idleN, tiempo_parado: Math.round(idle),
    gano: S.won,
  };
  return { resumen: sum, oro_por_minuto: snaps, eventos: ev };
}

export function reportText() {
  const r = report(), s = r.resumen;
  const lines = [
    `Sesión de ${mmss(s.duracion)} · día ${s.dias} · ${s.gano ? 'deuda saldada' : `deuda pendiente ${s.deuda}`}`,
    `Primera inmersión ${mmss(s.primera_inmersion)} · primera recogida ${mmss(s.primera_recogida)} · primera combinación ${mmss(s.primera_combinacion)} · primera venta ${mmss(s.primera_venta)}`,
    `${s.inmersiones} inmersiones (media ${s.duracion_media_inmersion} s, ${s.sin_aire} sin aire, ${s.inmersiones_vacias} vacías) · ${s.mordiscos} mordiscos`,
    `${s.rafagas} ráfagas · ${s.botellas} botellas · ${s.recogidos} recogidos · ${s.combinaciones} combinaciones · ${s.ventas} ventas (${s.encargos_cumplidos} encargos) · ${s.ganado_en_ventas} doblones ganados`,
    `Mejoras: ${s.mejoras.join(', ') || 'ninguna'} · zonas: ${s.zonas_visitadas.join(', ') || 'ninguna'}`,
    `${s.tiempo_en_maletin} s en el maletín · ${s.pausas_largas} pausas de más de 15 s (${s.tiempo_parado} s parado)`,
  ];
  return { text: lines.join('\n'), json: JSON.stringify(r) };
}
