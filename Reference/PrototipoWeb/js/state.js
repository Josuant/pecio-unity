// Pecio — estado compartido de la partida
export const S = {
  mode: 'title', gold: 120, debt: 6000, day: 1, clock: 0.36,
  ups: { case: 0, hose: 0, air: 0, sonar: 0, sail: 0 },
  found: new Set(), sites: new Set(), notes: new Set(), flags: new Set(),
  mapRevealed: false, demand: 'oro', orders: [], atPort: false, won: false,
  stats: { dives: 0, sold: 0, earned: 0, bites: 0 },
};
export const bus = {};
export const UPG = {
  case: { n: 'Maletín de cuero', d: 'Más casillas para tesoros.', vals: [[6, 5], [8, 5], [8, 6], [10, 6]], cost: [400, 950, 1800], fmt: (v) => `${v[0]}×${v[1]}` },
  hose: { n: 'Manguera de aire', d: 'El buzo se aleja más del barco.', vals: [8, 11, 14], cost: [300, 750], fmt: (v) => `${v} m` },
  air: { n: 'Bomba de aire', d: 'Inmersiones más largas.', vals: [45, 70, 100], cost: [350, 800], fmt: (v) => `${v} s` },
  sonar: { n: 'Sonar de latón', d: 'Q: un pulso revela tesoros enterrados cercanos.', vals: [0, 1], cost: [500], fmt: (v) => (v ? 'Instalado' : 'No') },
  sail: { n: 'Velas de lona fina', d: 'Navegas más rápido, incluso cargado.', vals: [1, 1.25, 1.5], cost: [450, 1000], fmt: (v) => `×${v}` },
};
export const upVal = (k) => UPG[k].vals[S.ups[k]];
export const fmt = (n) => Math.round(n).toLocaleString('es-ES');
