// Pecio — sonido procedural (WebAudio): mar, burbujas, latón y monedas
let ctx = null, master, ambF, amb, white, muted = false, windG = null, windF = null;
// ---------- música generativa ----------
// Dos modos (día: re mayor pentatónico; noche: re dórico) y un filtro que se cierra bajo el agua y en lo hondo.
let mus = null, mood = { under: false, depth: 0, night: false };
const mtof = (m) => 440 * 2 ** ((m - 69) / 12);
const PROG = {
  day: [[50, 57, 62, 66, 69], [47, 54, 59, 62, 66], [43, 50, 59, 62, 66], [45, 52, 57, 61, 64]],
  night: [[50, 57, 62, 65, 69], [46, 53, 58, 62, 65], [43, 50, 58, 62, 65], [45, 52, 57, 60, 64]],
};
const SCALE = { day: [62, 64, 66, 69, 71, 74, 76, 78, 81, 83], night: [62, 65, 67, 69, 72, 74, 77, 79, 81, 84] };
function startMusic() {
  const bus = ctx.createGain(); bus.gain.value = 0.0001; bus.gain.setTargetAtTime(0.42, now(), 4);
  const lp = ctx.createBiquadFilter(); lp.type = 'lowpass'; lp.frequency.value = 3200; lp.Q.value = 0.3;
  const dl = ctx.createDelay(1.5), fb = ctx.createGain(), dlf = ctx.createBiquadFilter(); dl.delayTime.value = 0.63; fb.gain.value = 0.38; dlf.type = 'lowpass'; dlf.frequency.value = 1800;
  bus.connect(lp); lp.connect(master); lp.connect(dl); dl.connect(dlf).connect(fb).connect(dl); dlf.connect(master);
  mus = { bus, lp, t: now() + 0.3, step: 0, chord: 0, walk: 4, drone: null };
  setInterval(tick, 120);
}
function pad(notes, t, dur, vol) {
  for (const n of notes) for (const det of [-5, 5]) {
    const o = ctx.createOscillator(), g = ctx.createGain(), f = ctx.createBiquadFilter();
    o.type = 'triangle'; o.frequency.value = mtof(n); o.detune.value = det; f.type = 'lowpass'; f.frequency.value = 900;
    g.gain.setValueAtTime(0.0001, t); g.gain.linearRampToValueAtTime(vol, t + 2.2); g.gain.setValueAtTime(vol, t + dur - 1.5); g.gain.linearRampToValueAtTime(0.0001, t + dur + 1.8);
    o.connect(f).connect(g).connect(mus.bus); o.start(t); o.stop(t + dur + 2);
  }
}
function pluck(n, t, vol) {
  for (const [mul, v, d] of [[1, 1, 1.6], [4, 0.18, 0.25], [2, 0.3, 0.6]]) {
    const o = ctx.createOscillator(), g = ctx.createGain(); o.type = 'sine'; o.frequency.value = mtof(n) * mul;
    g.gain.setValueAtTime(0.0001, t); g.gain.exponentialRampToValueAtTime(vol * v, t + 0.008); g.gain.exponentialRampToValueAtTime(0.0001, t + d);
    o.connect(g).connect(mus.bus); o.start(t); o.stop(t + d + 0.05);
  }
}
function tick() {
  if (!ctx || ctx.state !== 'running') return;
  const deep = mood.under && mood.depth > 14, key = mood.night ? 'night' : 'day', beat = mood.night ? 0.5 : 0.42;
  mus.lp.frequency.setTargetAtTime(deep ? 420 : mood.under ? 900 : 3200, now(), 0.8);
  if (deep && !mus.drone) {
    const o = ctx.createOscillator(), o2 = ctx.createOscillator(), g = ctx.createGain(); o.type = 'sawtooth'; o.frequency.value = mtof(38); o2.type = 'sine'; o2.frequency.value = mtof(45);
    g.gain.value = 0.0001; g.gain.setTargetAtTime(0.05, now(), 2); o.connect(g); o2.connect(g); g.connect(mus.bus); o.start(); o2.start(); mus.drone = { o, o2, g };
  } else if (!deep && mus.drone) { const d = mus.drone; d.g.gain.setTargetAtTime(0.0001, now(), 1.5); d.o.stop(now() + 6); d.o2.stop(now() + 6); mus.drone = null; }
  while (mus.t < now() + 0.4) {
    const t = mus.t;
    if (mus.step % 16 === 0) { const ch = PROG[key][mus.chord % 4]; pad(deep ? ch.slice(0, 2) : ch, t, beat * 16, deep ? 0.03 : 0.022); mus.chord++; }
    const sc = SCALE[key], p = deep ? 0.06 : mood.under ? 0.16 : mood.night ? 0.22 : 0.3;
    if (Math.random() < p && (mus.step % 2 === 0 || Math.random() < 0.35)) {
      mus.walk = Math.max(0, Math.min(sc.length - 1, mus.walk + [-2, -1, -1, 1, 1, 2][(Math.random() * 6) | 0]));
      pluck(sc[mus.walk] - (mood.under ? 12 : 0), t, deep ? 0.05 : 0.07);
      if (Math.random() < 0.2) pluck(sc[Math.max(0, mus.walk - 2)], t + beat * 0.5, 0.04);
    }
    mus.t += beat; mus.step++;
  }
}
const now = () => ctx.currentTime;
function tone(f, dur, type = 'sine', vol = 0.15, when = 0, slide = 0, dest) {
  const o = ctx.createOscillator(), g = ctx.createGain(); o.type = type; o.frequency.setValueAtTime(f, now() + when);
  if (slide) o.frequency.exponentialRampToValueAtTime(Math.max(20, f * slide), now() + when + dur);
  g.gain.setValueAtTime(0.0001, now() + when); g.gain.exponentialRampToValueAtTime(vol, now() + when + 0.01); g.gain.exponentialRampToValueAtTime(0.0001, now() + when + dur);
  o.connect(g).connect(dest || master); o.start(now() + when); o.stop(now() + when + dur + 0.05);
}
function noise(dur, freq, q = 1, vol = 0.2, type = 'bandpass', when = 0) {
  const s = ctx.createBufferSource(); s.buffer = white; const f = ctx.createBiquadFilter(); f.type = type; f.frequency.value = freq; f.Q.value = q;
  const g = ctx.createGain(); g.gain.setValueAtTime(vol, now() + when); g.gain.exponentialRampToValueAtTime(0.0001, now() + when + dur);
  s.connect(f).connect(g).connect(master); s.start(now() + when, Math.random()); s.stop(now() + when + dur + 0.05);
}
export const A = {
  init() {
    if (ctx) { ctx.resume(); return; }
    try { ctx = new (window.AudioContext || window.webkitAudioContext)(); } catch (e) { return; }
    master = ctx.createGain(); master.gain.value = 0.7; master.connect(ctx.destination);
    const len = ctx.sampleRate * 3; white = ctx.createBuffer(1, len, ctx.sampleRate); const w = white.getChannelData(0); for (let i = 0; i < len; i++) w[i] = Math.random() * 2 - 1;
    const bb = ctx.createBuffer(1, len, ctx.sampleRate), d = bb.getChannelData(0); let last = 0;
    for (let i = 0; i < len; i++) { last = (last + 0.02 * (Math.random() * 2 - 1)) / 1.02; d[i] = last * 3.5; }
    const src = ctx.createBufferSource(); src.buffer = bb; src.loop = true;
    ambF = ctx.createBiquadFilter(); ambF.type = 'lowpass'; ambF.frequency.value = 650;
    amb = ctx.createGain(); amb.gain.value = 0.32; src.connect(ambF).connect(amb).connect(master); src.start();
    const lfo = ctx.createOscillator(), lg = ctx.createGain(); lfo.frequency.value = 0.12; lg.gain.value = 0.14; lfo.connect(lg).connect(amb.gain); lfo.start();
  },
  under(b) { if (ctx) ambF.frequency.setTargetAtTime(b ? 240 : 650, now(), 0.4); },
  // viento de la ráfaga (0..1)
  wind(v) {
    if (!ctx) return;
    if (!windG) { const src = ctx.createBufferSource(); src.buffer = white; src.loop = true; windF = ctx.createBiquadFilter(); windF.type = 'bandpass'; windF.Q.value = 0.8; windG = ctx.createGain(); windG.gain.value = 0; src.connect(windF).connect(windG).connect(master); src.start(); }
    windG.gain.setTargetAtTime(v * 0.16, now(), 0.15); windF.frequency.setTargetAtTime(700 + v * 900, now(), 0.2);
  },
  // estado musical: { under, depth, night }
  mood(m) { mood = m; if (ctx && !mus) startMusic(); },
  toggle() { muted = !muted; if (master) master.gain.value = muted ? 0 : 0.7; return muted; },
  play(n) {
    if (!ctx || muted) return;
    switch (n) {
      case 'pick': [660, 880, 1320].forEach((f, i) => tone(f, 0.25, 'triangle', 0.09, i * 0.06)); break;
      case 'place': tone(220, 0.08, 'square', 0.04); noise(0.06, 900, 2, 0.08); break;
      case 'combine': [523, 659, 784, 1046].forEach((f, i) => tone(f, 0.5, 'sine', 0.08, i * 0.07)); tone(2093, 0.8, 'sine', 0.03, 0.3); break;
      case 'coin': for (let i = 0; i < 5; i++) tone(2400 + Math.random() * 1600, 0.18, 'sine', 0.05, i * 0.045); break;
      case 'sell': for (let i = 0; i < 8; i++) tone(1800 + Math.random() * 2200, 0.2, 'sine', 0.05, i * 0.05); tone(392, 0.4, 'triangle', 0.06, 0.1); break;
      case 'splash': noise(0.7, 900, 0.6, 0.35); noise(0.4, 2600, 1, 0.12, 'bandpass', 0.05); break;
      case 'bubble': tone(300 + Math.random() * 500, 0.08, 'sine', 0.05, 0, 2.2); break;
      case 'ping': tone(1250, 1.6, 'sine', 0.12); tone(1250, 1.2, 'sine', 0.05, 0.35); break;
      case 'bump': tone(90, 0.3, 'sine', 0.3, 0, 0.6); noise(0.25, 300, 1, 0.2); break;
      case 'deny': tone(180, 0.15, 'square', 0.05); tone(140, 0.2, 'square', 0.05, 0.1); break;
      case 'dig': noise(0.18, 500 + Math.random() * 400, 1.5, 0.12); break;
      case 'growl': tone(55, 1.4, 'sawtooth', 0.12, 0, 0.7); tone(41, 1.6, 'sawtooth', 0.08, 0.1, 0.8); break;
      case 'bite': noise(0.3, 400, 1, 0.4); tone(70, 0.5, 'sawtooth', 0.2, 0, 0.5); break;
      case 'warn': tone(880, 0.12, 'sine', 0.06); tone(880, 0.12, 'sine', 0.06, 0.2); break;
      case 'click': tone(1200, 0.04, 'triangle', 0.04); break;
      case 'upgrade': [392, 494, 587, 784].forEach((f, i) => tone(f, 0.35, 'triangle', 0.07, i * 0.08)); break;
      case 'bell': tone(1568, 2.2, 'sine', 0.08); tone(2352, 1.5, 'sine', 0.03); break;
    }
  },
};
