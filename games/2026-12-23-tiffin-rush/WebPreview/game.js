// Tiffin Rush - the web version: drawing, sound and input on one 1080 x 1920 canvas. Rules are in logic.js.
(function () {
  'use strict';
  const W = 1080, H = 1920, canvas = document.getElementById('game'), ctx = canvas.getContext('2d');
  const C = { ink: '#23235B', board: '#34347F', cream: '#FFF1D0', paper: '#FFF9EA', mari: '#FFB31A', verm: '#E8432B', teal: '#12948A', violet: '#7A4FC9', sky: '#8FD6CC', dim: '#B9B8DC', soft: '#5C5C8F', grey: '#D9D4C6' };
  const BOXCOL = [C.verm, C.mari, C.teal, C.violet], LINECOL = [C.verm, C.teal, C.violet];
  const LX = TR.LANE_X, CX = [180, 540, 900], CRATE = 1010, GROUND = 1185, BH = [68, 96, 68], SPREAD = 44;
  const HOME = { x: TR.HOME_X, y: 1654 }, VP = { x: 540, y: 650 };
  const clamp = (v, a, b) => Math.max(a, Math.min(b, v)), lerp = (a, b, k) => a + (b - a) * k;
  const Ease = { out: t => 1 - Math.pow(1 - t, 3), inn: t => t * t, inout: t => (t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2), back: t => 1 + 2.70158 * Math.pow(t - 1, 3) + 1.70158 * Math.pow(t - 1, 2), lin: t => t };
  const num = n => Math.round(n).toLocaleString('en-US');
  const calm = !!(window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches);

  // ------------------------------------------------------------------ saved between visits
  const KEY = 'tiffinrush.v1';
  let save = { best: 0, runs: 0, stamps: new Array(12).fill(0), mute: false, tut: false };
  try { const s = JSON.parse(localStorage.getItem(KEY)); if (s && Array.isArray(s.stamps) && s.stamps.length === 12) save = Object.assign(save, s); } catch (e) { /* storage may be off */ }
  const store = () => { try { localStorage.setItem(KEY, JSON.stringify(save)); } catch (e) { /* fine */ } };

  // ------------------------------------------------------------------ assets
  const IMG = {}, seq = (p, n) => Array.from({ length: n }, (_, i) => p + i);
  const NAMES = [].concat(['bike', 'postmark', 'star_silver', 'star_gold', 'stamp_empty', 'panel', 'button', 'board', 'tag', 'meter_bg', 'meter_fill', 'clock', 'hand_min', 'hand_hour', 'badge', 'ring', 'petal', 'puff', 'rays', 'coin', 'chevron', 'sound_on', 'sound_off', 'pause', 'tick', 'raindrop', 'chai', 'train', 'logo', 'cart', 'sign'],
    seq('box_0_', 4), seq('box_1_', 4), seq('box_2_', 4), seq('stamp_', 12), seq('help_', 10), [].concat(...[0, 1, 2].map(i => ['idle', 'worry', 'cheer', 'ride'].map(m => 'man_' + i + '_' + m))));
  const SOUNDS = ['flick', 'land_1', 'land_2', 'land_3', 'land_heavy', 'send', 'coin', 'topple', 'creak', 'order', 'stamp', 'click', 'tick', 'horn', 'whistle', 'win', 'fed', 'lose', 'chai', 'unlock', 'ride', 'music_loop'].concat(Array.from({ length: 8 }, (_, i) => 'link_' + (i + 1)));
  function load(done) {
    let left = NAMES.length + 1; const tick = () => { if (--left === 0) done(); };
    const get = (n, file) => { const im = new Image(); im.onload = () => { IMG[n] = im; tick(); }; im.onerror = tick; im.src = 'assets/' + file; };
    NAMES.forEach(n => get(n, n + '.png')); get('bg_street', 'bg_street.jpg');
    if (window.FontFace) [['Yatra', 'YatraOne-Regular'], ['MuktaB', 'Mukta-Bold']].forEach(([f, file]) => { left++; const ff = new FontFace(f, 'url(assets/fonts/' + file + '.ttf)'); ff.load().then(() => { document.fonts.add(ff); tick(); }, tick); });
  }
  const Snd = {
    ctx: null, buf: {}, music: null, gain: null, sfx: null, started: false,
    init() {
      if (this.ctx) { if (this.ctx.state === 'suspended') this.ctx.resume(); return; }
      const AC = window.AudioContext || window.webkitAudioContext; if (!AC) return;
      this.ctx = new AC(); this.sfx = this.ctx.createGain(); this.gain = this.ctx.createGain(); this.gain.gain.value = 0.32; this.sfx.connect(this.ctx.destination); this.gain.connect(this.ctx.destination); this.apply();
      SOUNDS.forEach(n => fetch('assets/audio/' + n + '.mp3').then(r => r.arrayBuffer()).then(b => this.ctx.decodeAudioData(b)).then(b => { this.buf[n] = b; if (n === 'music_loop') this.play1(b); }).catch(() => { /* silent without it */ }));
    },
    play1(b) { const s = this.ctx.createBufferSource(); s.buffer = b; s.loop = true; s.connect(this.gain); s.start(); this.music = s; },
    play(n, vol = 1, rate = 1) { const b = this.buf[n]; if (!b || save.mute) return; const s = this.ctx.createBufferSource(), g = this.ctx.createGain(); s.buffer = b; s.playbackRate.value = rate; g.gain.value = vol; s.connect(g); g.connect(this.sfx); s.start(); },
    duck(sec) { if (!this.ctx || save.mute) return; const g = this.gain.gain, t = this.ctx.currentTime; g.cancelScheduledValues(t); g.setTargetAtTime(0.1, t, 0.05); g.setTargetAtTime(0.32, t + sec, 0.35); },
    rush(on) { if (this.music) this.music.playbackRate.value = on ? 1.08 : 1; },                     // the last ten seconds run a little faster
    apply() { if (this.ctx) { this.gain.gain.cancelScheduledValues(0); this.gain.gain.value = save.mute ? 0 : 0.32; } },
  };
  const buzz = ms => { if (!save.mute && navigator.vibrate) try { navigator.vibrate(ms); } catch (e) { /* no motor */ } };

  // ------------------------------------------------------------------ drawing helpers
  const tints = {};
  function tint(name, col) {
    const k = name + col; if (tints[k]) return tints[k]; const im = IMG[name], c = document.createElement('canvas'); c.width = im.width; c.height = im.height; const x = c.getContext('2d');
    x.drawImage(im, 0, 0); x.globalCompositeOperation = 'multiply'; x.fillStyle = col; x.fillRect(0, 0, c.width, c.height); x.globalCompositeOperation = 'destination-in'; x.drawImage(im, 0, 0); return (tints[k] = c);
  }
  function put(im, x, y, w, h, rot = 0, a = 1) { if (a <= 0 || !im) return; ctx.save(); ctx.globalAlpha *= a; ctx.translate(x, y); if (rot) ctx.rotate(rot); ctx.drawImage(im, -w / 2, -h / 2, w, h); ctx.restore(); }
  function slice(im, x, y, w, h, b = 40) {           // nine-slice from a 160 px sprite with 48 px borders
    const s = 48, m = im.width - 96; b = Math.min(b, w / 2, h / 2); const X = [x, x + b, x + w - b], Y = [y, y + b, y + h - b], DW = [b, w - 2 * b, b], DH = [b, h - 2 * b, b], SX = [0, s, s + m], SW = [s, m, s];
    for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) if (DW[i] > 0 && DH[j] > 0) ctx.drawImage(im, SX[i], SX[j], SW[i], SW[j], X[i], Y[j], DW[i] + (i < 2 ? 0.5 : 0), DH[j] + (j < 2 ? 0.5 : 0));
  }
  const font = (size, heavy) => (heavy ? '' : 'bold ') + size + 'px ' + (heavy ? 'Yatra, "Trebuchet MS"' : 'MuktaB, "Trebuchet MS"') + ', sans-serif';
  /** Text centred on y. heavy = the hand-painted sign face. */
  function txt(s, x, y, size, col, align = 'center', heavy = true, max = 0) {
    ctx.font = font(size, heavy); if (max) { const w = ctx.measureText(s).width; if (w > max) { size *= max / w; ctx.font = font(size, heavy); } }
    ctx.textAlign = align; ctx.textBaseline = 'alphabetic'; ctx.fillStyle = col; ctx.fillText(s, x, y + size * (heavy ? 0.33 : 0.34));
  }
  function outlined(s, x, y, size, col, line = C.ink, w = 0.2) { ctx.font = font(size, true); ctx.textAlign = 'center'; ctx.textBaseline = 'alphabetic'; ctx.lineJoin = 'round'; ctx.strokeStyle = line; ctx.lineWidth = size * w; ctx.strokeText(s, x, y + size * 0.33); ctx.fillStyle = col; ctx.fillText(s, x, y + size * 0.33); }
  function wrap(s, x, y, size, col, width, lead, align = 'left') {     // y is the centre of the whole paragraph
    ctx.font = font(size, false); const lines = []; let cur = '';
    for (const w of s.split(' ')) { const t = cur ? cur + ' ' + w : w; if (cur && ctx.measureText(t).width > width) { lines.push(cur); cur = w; } else cur = t; } lines.push(cur);
    lines.forEach((l, i) => txt(l, x, y + (i - (lines.length - 1) / 2) * lead, size, col, align, false)); return lines.length;
  }
  const dim = a => { ctx.fillStyle = 'rgba(35,35,91,' + a + ')'; ctx.fillRect(-60, -60, W + 120, H + 120); };
  let buttons = [], downOn = null;
  const area = (id, x, y, w, h, fn) => buttons.push({ id, x, y, w, h, fn });
  function button(id, label, x, y, w, h, col, size, fn, ink = C.ink) { const p = downOn === id ? 5 : 0; slice(tint('button', col), x, y + p, w, h, 44); if (label) txt(label, x + w / 2, y + h / 2 - 5 + p, size, ink, 'center', true, w - 50); area(id, x, y, w, h, fn); }
  function round(id, icon, x, y, r, fn) { const p = downOn === id ? 0.92 : 1; put(tint('badge', C.ink), x, y + 4, r * 2 * p, r * 2 * p); put(tint('badge', C.cream), x, y, r * 1.8 * p, r * 1.8 * p); put(IMG[icon], x, y, r * 1.15 * p, r * 1.15 * p); area(id, x - r - 6, y - r - 6, r * 2 + 12, r * 2 + 12, fn); }

  // ------------------------------------------------------------------ state
  let screen = 'title', time = 0, run = null, phase = 'play', paused = false, tutorial = false, tutAsk = false;
  let tweens = [], timers = [], floats = [], parts = [], flights = [], riders = [], tumble = [], rings = [];
  let lanes = [], shownTips = 0, shownScore = 0, meterPop = 0, shake = 0, flash = 0, fade = 1, banner = null, toast = null, train = null, drag = null, handPop = 0, handShake = 0, helper = '', lastTick = 99, over = null, rush = false;
  const drops = Array.from({ length: 46 }, (_, i) => ({ x: (i * 397) % 1180, y: (i * 733) % 1500, v: 1250 + (i * 97) % 500 }));
  const tween = (dur, fn, ease = Ease.out, done) => tweens.push({ t: 0, dur, fn, ease, done }), after = (t, fn) => timers.push({ t, fn });
  const float = (text, x, y, size, col, delay = 0) => floats.push({ text, x, y, size, col, t: -delay });
  function burst(x, y, n, col, img = 'petal', speed = 420, up = 160) { for (let i = 0; i < n; i++) { const a = Math.random() * 6.283, v = speed * (0.3 + Math.random() * 0.7); parts.push({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v - up, t: 0, life: 0.5 + Math.random() * 0.5, size: 14 + Math.random() * 20, col: Array.isArray(col) ? col[i % col.length] : col, img, r: a }); } }
  const go = s => { screen = s; fade = Math.max(fade, 0.6); buttons = []; };
  const newLane = () => ({ a: 0, v: 0, pop: 0, enter: 1, mood: 'idle', moodT: 0, creak: 0, lit: false, wantSend: false });
  const mood = (l, m, t) => { lanes[l].mood = m; lanes[l].moodT = t; };

  function startRun(seed) {
    run = new TR.Run(seed === undefined ? (Math.random() * 4294967296) >>> 0 : seed, save.stamps); save.runs++; store(); shownScore = 0; over = null; paused = false; beginTrain();
    if (!save.tut) { tutorial = true; tutAsk = true; }
  }
  function clearFx() { tweens = []; timers = []; floats = []; parts = []; flights = []; riders = []; tumble = []; rings = []; banner = null; toast = null; train = null; drag = null; }
  function beginTrain() {
    clearFx(); go('play'); phase = 'arrive'; rush = false; Snd.rush(false); shownTips = 0; lastTick = 99; lanes = [0, 1, 2].map(newLane); handPop = 0;
    train = { t: 0 }; Snd.play('horn', 0.7); Snd.duck(1.2); after(0.25, () => Snd.play('ride', 0.9));
    banner = { title: 'Train ' + run.train, sub: run.data().note, t: 0, hold: 2 };
    helper = run.train === 1 ? 'Flick the box onto a bike' : 'The clock starts with your first flick';
    after(0.95, () => { phase = 'play'; handPop = 1; Snd.play('whistle', 0.6); });
  }

  // ------------------------------------------------------------------ flicking
  const canFlick = () => screen === 'play' && phase === 'play' && !paused && !tutorial;
  function release(dx, dy) {
    const a = TR.aim(dx, dy); if (!a) return;
    if (!run.open(a.lane) || lanes[a.lane].wantSend || flights.filter(f => f.lane === a.lane).length + run.bikes[a.lane].boxes.length >= TR.MAX) { handShake = 1; Snd.play('creak', 0.5); helper = 'That bike is out. Pick another'; return; }
    if (!run.running) helper = '';
    const box = run.take(), n = run.bikes[a.lane].boxes.length + flights.filter(f => f.lane === a.lane).length;
    flights.push({ lane: a.lane, off: a.off, box, t: 0, dur: 0.3, x0: HOME.x + clamp(dx, -60, 60) * 0.4, y0: HOME.y + clamp(dy, -160, 0) * 0.5, n }); handPop = 0; tween(0.25, k => { handPop = k; }, Ease.back);
    Snd.play('flick', 0.7, 0.95 + Math.random() * 0.1); if (helper.indexOf('Flick') === 0 || helper.indexOf('That') === 0) helper = '';
  }
  function landed(f) {
    const l = f.lane, L = lanes[l], pos = stackTop(l), r = run.land(l, f.box, f.off);
    if (r.fell) return spill(l);
    L.v += f.off * 2.4; L.pop = 1; const x = LX[l] + f.off * SPREAD, y = pos - 30;
    Snd.play(f.box.kind === 1 ? 'land_heavy' : 'land_' + (1 + (Math.random() * 3 | 0)), 0.8, 0.96 + Math.random() * 0.08); buzz(8);
    burst(x, y + 34, 5, C.paper, 'puff', 190, 40); shake = Math.max(shake, f.box.kind === 1 ? 0.25 : 0.1);
    if (r.add) {
      const m = run.count(run.bikes[l]).mult; Snd.play('link_' + clamp(m - 1, 1, 8), 0.75);
      float('+' + r.add + ' mult', x, y - 40, 44 + Math.min(4, r.add) * 6, r.link === 3 ? C.mari : r.link === 1 ? C.paper : C.sky); burst(x, y, 4 + r.add * 3, r.link === 2 ? C.sky : BOXCOL[f.box.c], 'petal', 380);
      rings.push({ x, y: y + 20, t: 0, dur: 0.4, col: r.link === 2 ? C.sky : BOXCOL[f.box.c], size: 240 });
    }
    const met = run.count(run.bikes[l]).met;
    if (met && !L.lit) { Snd.play('order', 0.55); mood(l, 'cheer', 0.9); }
    if (r.full) { float('Full!', LX[l], y - 100, 60, C.mari); after(0.25, () => { if (run.bikes[l].boxes.length >= TR.MAX) sendBike(l); }); }
    else if (L.wantSend) sendBike(l);
    if (run.train === 1 && run.sent === 0 && run.bikes.some(b => b.boxes.length >= 2) && !helper) helper = 'Tap a bike to send it off';
  }
  function spill(l) {
    const b = run.bikes[l], L = lanes[l]; stackPos(l).forEach(p => tumble.push({ box: p.box, x: p.x, y: p.y, r: p.r, vx: (Math.sign(b.lean) || 1) * (120 + Math.random() * 260), vy: -180 - Math.random() * 260, vr: (Math.random() - 0.3) * 9 * Math.sign(b.lean), t: 0 }));
    run.spill(l); L.a = L.v = 0; L.wantSend = false; mood(l, 'worry', 2.4); Snd.play('topple'); Snd.duck(0.8); buzz([30, 40, 30]); shake = 1; float('Tipped over!', clamp(CX[l], 200, 880), 740, 58, C.paper);
  }
  function sendBike(l, quiet) {
    const b = run.bikes[l], L = lanes[l]; if (b.state !== 0 || !b.boxes.length) return;
    if (flights.some(f => f.lane === l)) { L.wantSend = true; return; }
    const pos = stackPos(l), top = stackTop(l), r = run.send(l); L.wantSend = false; L.lit = false; if (helper.indexOf('Tap') === 0) helper = '';
    riders.push({ lane: l, boxes: pos, a: L.a, t: 0 }); L.a = L.v = 0; L.enter = 0;
    Snd.play('send', 0.5); Snd.play('ride', 0.8); after(0.12, () => Snd.play('coin', 0.7)); buzz(14);
    const big = clamp(56 + r.total * 0.06, 60, 130), y = clamp(top - 70, 420, 900); float('+' + num(r.total), clamp(LX[l], 200, 880), y, big, r.met ? C.mari : C.paper);
    if (r.met) { float('Order met  x' + r.x, clamp(CX[l], 210, 870), y + big * 0.75, 44, C.paper, 0.08); rings.push({ x: LX[l], y: 900, t: 0, dur: 0.6, col: C.mari, size: 620 }); }
    burst(LX[l], y + 60, r.met ? 26 : 10, r.met ? [C.mari, C.verm, C.paper] : C.mari, 'petal', 560, 220); if (r.total >= 400) { flash = 0.5; shake = Math.max(shake, 0.5); }
    const coins = clamp(Math.round(r.total / 30), 3, 12), from = shownTips, to = run.tips, s0 = shownScore, s1 = run.score;
    for (let i = 0; i < coins; i++) parts.push({ fly: true, x: LX[l] + (Math.random() - 0.5) * 160, y: y + 120 + (Math.random() - 0.5) * 160, t: -0.1 - i * 0.035, life: 0.5, size: 52, img: 'coin' });
    after(0.5, () => { meterPop = 1; tween(0.45, k => { shownTips = Math.max(shownTips, lerp(from, to, k)); shownScore = Math.max(shownScore, lerp(s0, s1, k)); }); });
    if (r.stamp) { save.stamps = run.stamps.slice(); store(); toast = { stop: r.stop, level: r.stamp, t: -0.35 }; after(0.6, () => { Snd.play('stamp', 0.9); shake = Math.max(shake, 0.35); }); } else if (r.met) { save.stamps = run.stamps.slice(); store(); }
    if (!quiet && run.tips >= run.goal && phase === 'play') ring(true);
  }

  // ------------------------------------------------------------------ the end of a train
  function ring(goal) {                              // the goal is met, or the clock says one
    phase = 'ring'; drag = null; helper = ''; rush = false; Snd.rush(false); if (!goal) { Snd.play('horn', 0.6); banner = { title: '1 PM!', sub: 'Last bikes away', t: 0, hold: 1.1 }; }
    const wait = () => { if (flights.length) { after(0.1, wait); return; } let d = 0; for (let l = 0; l < 3; l++) if (run.bikes[l].state === 0 && run.bikes[l].boxes.length) { after(d, () => sendBike(l, true)); d += 0.28; } after(d + 1.15, closeTrain); };
    after(goal ? 0.35 : 0.5, wait);
  }
  function closeTrain() {
    run.finish(); shownTips = run.tips;
    if (!run.cleared) { endRun(); return; }
    Snd.play(run.won ? 'fed' : 'win'); Snd.duck(run.won ? 3 : 1.8); flash = 0.6; shake = Math.max(shake, 0.4); for (let l = 0; l < 3; l++) mood(l, 'cheer', 3);
    burst(540, 700, 60, [C.mari, C.verm, C.paper, C.sky], 'petal', 1000, 320);
    banner = { title: run.won ? 'Everyone is fed!' : 'Lunch is served', sub: run.bonus ? '+' + run.bonus + ' for ' + Math.floor(run.time) + (Math.floor(run.time) === 1 ? ' second to spare' : ' seconds to spare') : 'Just in time', t: 0, hold: 2 };
    const s0 = shownScore; after(0.4, () => tween(0.7, k => { shownScore = lerp(s0, run.score, k); }));
    after(2.1, () => { if (run.won) endRun(); else { run.deal(); clearFx(); go('chai'); Snd.play('chai', 0.8); } });
  }
  function endRun() {
    const isBest = run.score > save.best, had = save.best, before = lineDone(over0), now = lineDone(save.stamps); if (isBest) save.best = run.score; store();
    clearFx(); over = { won: run.won, score: run.score, isBest: isBest && had > 0, best: save.best, shown: 0, lines: [0, 1, 2].filter(i => now[i] && !before[i]) }; go('over'); if (!run.won) { Snd.play('lose', 0.8); Snd.duck(1.8); }
    tween(0.9, k => { over.shown = run.score * k; }); if (over.lines.length) after(1, () => Snd.play('unlock', 0.9));
  }
  let over0 = save.stamps.slice();
  const lineDone = st => TR.LINES.map((_, l) => TR.STOPS.every((s, i) => s.line !== l || st[i] > 0));
  const newRun = () => { over0 = save.stamps.slice(); startRun(); };

  // ------------------------------------------------------------------ where things are
  function lean(l) { const b = run.bikes[l], n = Math.max(1, b.boxes.length); return clamp(b.lean / run.limit(n), -1, 1); }
  function stackPos(l) {                             // the stack bends from the carrier up
    const b = run.bikes[l], a = lanes[l].a, out = []; let h = 0;
    for (const bx of b.boxes) { const hh = BH[bx.kind], m = h + hh / 2, bend = a * (0.55 + m / 700); out.push({ box: bx, x: LX[l] + bx.off * SPREAD + Math.sin(bend) * m, y: CRATE - Math.cos(bend) * m, r: bend, h: hh }); h += hh - 2; }
    return out;
  }
  function stackTop(l) { let h = 0; for (const b of run.bikes[l].boxes) h += BH[b.kind] - 2; return CRATE - h; }

  function drawBox(b, x, y, s = 1, r = 0, a = 1) {
    const h = b.kind === 1 ? 102 : 74; ctx.save(); ctx.globalAlpha *= a; ctx.translate(x, y); if (r) ctx.rotate(r); ctx.scale(s, s); ctx.drawImage(IMG['box_' + b.kind + '_' + b.c], -78, -h / 2, 156, h);
    txt(String(b.n), 0, b.kind === 1 ? 6 : 6, 40, C.ink); ctx.restore();
  }
  function drawBike(l, x, y, s, who, pose, stack, a, alpha = 1) {     // x, y: the carrier's middle, on its deck
    ctx.save(); ctx.globalAlpha *= alpha; ctx.translate(x, y); ctx.scale(s, s);
    put(tint('badge', C.ink), -20, GROUND - CRATE + 2, 330, 34, 0, 0.18);
    if (pose !== 'ride') { const bob = Math.sin(time * 2.2 + who * 2) * 1.5; put(IMG['man_' + who + '_' + pose], -158, GROUND - CRATE - 200 + bob, 200, 420); } else put(IMG['man_' + who + '_ride'], 0, -56, 200, 420);
    ctx.drawImage(IMG.bike, -130, -40, 260, 232);
    if (stack) stack.forEach(p => drawBox(p.box, p.x - LX[l], p.y - CRATE, 1, p.r));
    ctx.restore();
  }

  // ------------------------------------------------------------------ the street
  function drawLanes() {
    riders.slice().sort((a, b) => b.t - a.t).forEach(r => { const k = Ease.inn(Math.min(1, r.t / 1.15)) * 0.7 + 0.3 * r.t / 1.15, s = lerp(1, 0.16, k); drawBike(r.lane, lerp(LX[r.lane], VP.x + (r.lane - 1) * 40, k) + Math.sin(r.t * 16) * 5 * s, lerp(CRATE, VP.y - 28, k) - Math.abs(Math.sin(r.t * 14)) * 5, s, r.lane, 'ride', r.boxes, 0, r.t > 1 ? 1 - (r.t - 1) / 0.15 : 1); });
    for (let l = 0; l < 3; l++) {
      const b = run.bikes[l], L = lanes[l]; if (b.state === 1) continue;
      const e = L.enter, s = lerp(0.35, 1, Ease.out(e)), pose = L.moodT > 0 ? L.mood : b.state === 0 && Math.abs(lean(l)) > 0.68 && b.boxes.length ? 'worry' : 'idle';
      drawBike(l, lerp(VP.x, LX[l], Ease.out(e)), lerp(VP.y, CRATE, Ease.out(e)), s, l, pose, null, 0, Math.min(1, e * 3));
      if (b.state !== 0 || e < 1) continue;
      const pos = stackPos(l), c = run.count(b); pos.forEach((p, i) => { const sq = i === pos.length - 1 ? 1 + L.pop * 0.1 : 1; drawBox(p.box, p.x, p.y, sq, p.r); });
      for (let i = 1; i < pos.length; i++) if (c.links[i]) {            // what joins this box to the one below
        const p = pos[i], q = pos[i - 1], side = l === 2 ? -1 : 1, x = (p.x + q.x) / 2 + side * 88, y = (p.y + q.y) / 2; put(tint('badge', C.ink), x, y, 50, 50); put(tint('badge', c.links[i] === 3 ? C.mari : c.links[i] === 1 ? BOXCOL[p.box.c] : C.sky), x, y, 41, 41); txt('+' + c.adds[i], x - 1, y, 25, c.links[i] === 1 && p.box.c !== 1 ? C.paper : C.ink); }
      if (pos.length) {                                                   // the balance level on the carrier
        const k = lean(l), hot = Math.abs(k) > 0.68, x = LX[l], y = CRATE + 26; ctx.fillStyle = C.ink; ctx.beginPath(); ctx.roundRect(x - 62, y - 10, 124, 20, 10); ctx.fill(); ctx.fillStyle = hot ? C.verm : C.sky; ctx.beginPath(); ctx.roundRect(x - 57, y - 6, 114, 12, 6); ctx.fill(); ctx.fillStyle = C.ink; ctx.fillRect(x - 2, y - 9, 4, 18);
        put(tint('badge', C.ink), x + k * 50, y, 28, 28); put(tint('badge', C.mari), x + k * 50, y, 20, 20);
        const top = pos[pos.length - 1], w = 190, by = Math.max(400, top.y - top.h / 2 - 40), bx = clamp(top.x, 100, W - 100); ctx.fillStyle = C.ink; ctx.beginPath(); ctx.roundRect(bx - w / 2, by - 27, w, 54, 27); ctx.fill();
        txt(c.coins + ' x ' + c.mult, bx, by, 36, c.mult > 1 ? C.mari : C.paper, 'center', true, w - 26);
      }
    }
    tumble.forEach(p => drawBox(p.box, p.x, p.y, 1, p.r, p.t > 1.1 ? Math.max(0, 1 - (p.t - 1.1) / 0.3) : 1));
  }
  function drawTags() {
    for (let l = 0; l < 3; l++) {
      const b = run.bikes[l], x = CX[l] - 170, y = 1200, w = 340, L = lanes[l], st = TR.STOPS[b.stop];
      if (b.state !== 0) { const k = 1 - b.t / b.dur; slice(tint('tag', C.grey), x, y, w, 212, 34); txt(b.state === 1 ? 'On the way' : 'Sorting it out', CX[l], y + 74, 40, C.soft, 'center', true, w - 60); ctx.fillStyle = C.ink; ctx.beginPath(); ctx.roundRect(x + 40, y + 122, w - 80, 26, 13); ctx.fill(); ctx.fillStyle = b.state === 1 ? C.teal : C.verm; ctx.beginPath(); ctx.roundRect(x + 45, y + 127, Math.max(16, (w - 90) * k), 16, 8); ctx.fill(); continue; }
      const c = run.count(b), any = b.boxes.length > 0, pulse = c.met ? 1 + Math.sin(time * 7) * 0.012 : 1;
      ctx.save(); ctx.translate(CX[l], y + 104); ctx.scale(pulse, pulse); ctx.translate(-CX[l], -y - 104);
      slice(tint('tag', c.met ? '#FFD86B' : C.paper), x, y, w, 212, 34); ctx.fillStyle = LINECOL[st.line]; ctx.fillRect(x + 7, y + 18, 11, 96);
      txt(st.name, x + 30, y + 36, 38, C.ink, 'left', true, any ? 158 : 220); const pay = st.x + (run.has(TR.H.KIND) ? 1 : 0); if (any) txt(Math.min(c.have, st.need) + '/' + st.need, x + 250, y + 37, 29, c.met ? C.teal : C.soft, 'right', false);
      put(tint('badge', C.ink), x + w - 40, y + 30, 84, 84); put(tint('badge', c.met ? C.teal : C.verm), x + w - 40, y + 30, 72, 72); txt('x' + pay, x + w - 40, y + 29, 34, C.paper, 'center', true, 58);
      wrap(st.order, x + 30, y + 90, 31, C.ink, 270, 30);
      if (any) { const p = downOn === 'send' + l ? 4 : 0; slice(tint('button', c.met ? C.teal : C.mari), x + 14, y + 124 + p, w - 28, 80, 38); txt('Send ' + num(c.total), CX[l], y + 159 + p, 42, c.met ? C.paper : C.ink, 'center', true, w - 80); }
      else { slice(tint('button', C.grey), x + 14, y + 124, w - 28, 80, 38); txt('Load me up', CX[l], y + 159, 34, C.soft); }
      ctx.restore();
      if (any && phase === 'play') { area('send' + l, CX[l] - 176, 420, 352, 994, () => sendBike(l)); }
    }
  }
  function drawHud() {
    slice(IMG.board, 20, 18, 1040, 160, 30); txt('Train ' + run.train, 58, 68, 58, C.cream, 'left'); txt('of ' + TR.TRAINS, 60, 128, 34, C.dim, 'left', false);
    put(IMG.coin, 200, 128, 44, 44); txt(num(shownScore), 232, 128, 38, C.mari, 'left', true, 160);
    round('pause', 'pause', 862, 98, 48, () => { if (phase === 'play') { Snd.play('click'); paused = true; } }); round('mute', save.mute ? 'sound_off' : 'sound_on', 982, 98, 48, toggleMute);
    // the clock: one second is one minute, and lunch is at one
    const t = run.time, hot = run.running && t <= 10, j = hot && !calm ? Math.sin(time * 40) * 0.03 : 0, cs = 238 * (hot ? 1 + 0.04 * Math.abs(Math.sin(time * 6)) : 1);
    put(IMG.clock, 540, 128, cs, cs, j); const m = 60 - t, ma = m / 60 * 6.2832, ha = (12 + m / 60) / 12 * 6.2832;
    for (const [im, an, w, h] of [[IMG.hand_hour, ha, 18, 54], [IMG.hand_min, ma, 18, 82]]) { ctx.save(); ctx.translate(540, 126); ctx.rotate(an); ctx.drawImage(im, -w / 2, -h + 8, w, h); ctx.restore(); }
    put(tint('badge', C.ink), 540, 126, 22, 22); if (hot) outlined(String(Math.ceil(t)), 540, 128, 96, C.verm, C.paper, 0.22);
    const mw = 980, mh = 78 * (1 + meterPop * 0.16), k = clamp(shownTips / run.goal, 0, 1); put(IMG.meter_bg, 540, 292, mw, mh);
    if (k > 0) { ctx.save(); ctx.beginPath(); ctx.rect(540 - mw / 2 + 10, 230, (mw - 20) * k, 130); ctx.clip(); put(IMG.meter_fill, 540, 291, mw - 20, mh - 20); ctx.restore(); }
    outlined(num(Math.min(shownTips, 99999)) + ' / ' + num(run.goal), 540, 290, 42, C.paper); 
  }
  function drawHand() {
    const q = run.queue, show = phase === 'play' || phase === 'arrive', CART = 1712; put(IMG.cart, 742, CART + 50, 660, 176);
    if (!toast || toast.t < 0) { put(IMG.sign, 196, 1690, 340, 260); wrap(run.data().note, 196, 1647, 34, C.ink, 280, 38, 'center'); }
    if (show) { txt('Next', 880, 1566, 34, C.dim, 'center', false); drawBox(q[1], 822, CART - 37 * 1.0 - (q[1].kind === 1 ? 14 : 0), 1); drawBox(q[2], 968, CART - 37 * 0.82 - (q[2].kind === 1 ? 11 : 0), 0.82, 0, 0.9); }
    if (!show || (phase === 'arrive' && train && train.t < 0.55)) { return; }
    const s = 1.55 * (0.6 + 0.4 * handPop), hx = HOME.x + Math.sin(time * 60) * handShake * 14; let x = hx, y = HOME.y - (q[0].kind === 1 ? 22 : 0) + (1 - handPop) * 30;
    if (drag && drag.moved) { x += clamp(drag.dx, -90, 90) * 0.4; y += clamp(drag.dy, -200, 40) * 0.4; }
    else if (!run.running) for (let i = 0; i < 3; i++) { const a = (time * 1.4 + i / 3) % 1; put(tint('chevron', C.mari), HOME.x, 1590 - a * 120, 84, 60, 0, Math.sin(a * Math.PI) * 0.9); }
        if (drag && drag.moved) {
      const a = TR.aim(drag.dx, drag.dy);
      if (a) {
        const open = run.open(a.lane), bad = open && run.wouldFall(a.lane, q[0], a.off), tx = LX[a.lane] + a.off * SPREAD, ty = (open ? stackTop(a.lane) : CRATE) - BH[q[0].kind] / 2, col = !open ? C.dim : bad ? C.verm : C.paper;
        for (let i = 1; i < 12; i++) { const k = (i + (time * 3) % 1) / 12, px = lerp(x, tx, k), py = lerp(y - 60, ty, k) - Math.sin(k * Math.PI) * 60; put(tint('badge', C.ink), px, py, 24, 24); put(tint('badge', col), px, py, 16, 16); }
        if (open) { drawBox(q[0], tx, ty, 1, 0, 0.55); if (bad) txt('Will tip!', tx, ty - 60, 40, C.verm); }
      }
    }
    drawBox(q[0], x, y, s, drag && drag.moved ? clamp(drag.dx / 900, -0.2, 0.2) : 0);
    if (helper) txt(helper, 540, 1500, 38, C.cream, 'center', false, 900);
    run.help.forEach((h, i) => { put(tint('badge', C.cream), 74 + i * 96, 1868, 86, 86); put(IMG['help_' + h], 74 + i * 96, 1868, 64, 64); });
  }
  function drawToast() {
    const t = toast; if (!t || t.t < 0) return; const k = t.t < 0.25 ? Ease.back(t.t / 0.25) : t.t > 2.3 ? 1 - (t.t - 2.3) / 0.25 : 1; if (k <= 0) return;
    ctx.save(); ctx.translate(190, 1640); ctx.scale(k, k); ctx.rotate(-0.06); put(IMG['stamp_' + t.stop], 0, -10, 190, 228); if (t.level > 1) put(IMG[t.level === 3 ? 'star_gold' : 'star_silver'], 80, -104, 76, 76); if (t.t > 0.25) put(IMG.postmark, 56, 60, 130, 130, 0.3, 0.8); ctx.restore();
    if (t.t > 0.2 && t.t < 2.3) outlined(t.level === 1 ? 'New stamp!' : t.level === 2 ? 'Silver stamp!' : 'Gold stamp!', 190, 1782, 44, C.mari);
  }
  function drawWeather() { const d = run.data(); if (d.limit >= 1) return; ctx.fillStyle = 'rgba(35,60,120,.16)'; ctx.fillRect(-40, -40, W + 80, 1470); const im = IMG.raindrop; drops.forEach(p => { const y = (p.y + (calm ? 0 : time * p.v)) % 1480 - 60; if (y < 1400) put(im, (p.x + 60 - y * 0.12 + 1200) % 1180 - 50, y, 8, 46, 0.12, 0.55); }); }
  function drawBanner() {
    const b = banner, a = b.t < 0.25 ? Ease.back(b.t / 0.25) : b.t > b.hold - 0.25 ? 1 - (b.t - b.hold + 0.25) / 0.25 : 1; if (a <= 0) return;
    ctx.save(); ctx.translate(540, 660); ctx.scale(a, a); slice(IMG.panel, -430, -135, 860, 270, 44); txt(b.title, 0, -36, 104, C.verm, 'center', true, 780); txt(b.sub, 0, 66, 42, C.ink, 'center', false, 780); ctx.restore();
  }

  // ------------------------------------------------------------------ screens
  function drawSky(col = '#FFCB5C', ray = '#FFDB84') { ctx.fillStyle = col; ctx.fillRect(0, 0, W, H); put(tint('rays', ray), 540, 800, 2600, 2600, calm ? 0 : time * 0.03); }
  const demo = [[{ c: 2, n: 1 }, { c: 2, n: 2 }, { c: 0, n: 3 }], [{ c: 1, n: 6 }, { c: 1, n: 5 }, { c: 1, n: 4 }, { c: 3, n: 4 }], [{ c: 0, n: 2 }, { c: 3, n: 3 }]];
  function drawTitle() {
    for (let l = 0; l < 3; l++) { const a = Math.sin(time * 1.3 + l * 2) * 0.05; let h = 0; const st = demo[l].map((b, i) => { const m = h + 34; h += 66; return { box: { c: b.c, n: b.n, kind: l === 1 && i === 3 ? 2 : 0 }, x: LX[l] + Math.sin(a) * m * (1 + m / 300) + (i % 2 ? 6 : -4), y: CRATE - m, r: a * (0.6 + m / 300) }; }); drawBike(l, LX[l], CRATE, 1, l, Math.sin(time * 0.7 + l * 2.1) > 0.75 ? 'cheer' : 'idle', st, 0); }
    put(IMG.logo, 540, 300 + Math.sin(time * 1.6) * 6, 960, 448, Math.sin(time * 0.8) * 0.008);
    txt('Stack them. Match them. Feed Mumbai by one.', 540, 1262, 44, C.ink, 'center', false, 1000);
    button('play', 'Play', 190, 1310, 700, 176, C.mari, 92, () => { Snd.play('click'); newRun(); });
    const got = save.stamps.filter(n => n > 0).length; button('album', 'Stamp book  ' + got + '/12', 110, 1530, 560, 130, C.cream, 50, () => { Snd.play('click'); go('album'); });
    button('tmute', '', 700, 1530, 270, 130, C.cream, 40, toggleMute); put(IMG[save.mute ? 'sound_off' : 'sound_on'], 835, 1588, 76, 76);
    button('how', 'How to play', 110, 1690, 860, 116, '#C9C7EE', 46, () => { Snd.play('click'); tutorial = true; tutAsk = false; });
    if (save.best) txt('Best score ' + num(save.best), 540, 1862, 42, C.cream, 'center', false);
  }
  function drawTutorial() {
    dim(0.78); buttons = []; slice(IMG.panel, 60, 180, 960, 1560, 48); txt('How to deliver lunch', 540, 280, 74, C.verm, 'center', true, 860);
    const rows = [['Flick a box up onto a bike.', 'Drag first if you want to aim.'], ['Match colours or number runs.', 'Every match in a row pays more.'], ['Keep the stack balanced.', 'Lean too far and it tips over.'], ['Tap a bike to send it.', 'Meet its order to earn a stamp.']];
    rows.forEach((r, i) => {
      const y = 460 + i * 290; ctx.fillStyle = [C.verm, C.teal, C.violet, C.mari][i]; ctx.beginPath(); ctx.roundRect(110, y - 118, 270, 236, 24); ctx.fill(); ctx.strokeStyle = C.ink; ctx.lineWidth = 6; ctx.stroke();
      if (i === 0) { const k = (time * 0.8) % 1; put(tint('chevron', C.paper), 245, y - 70 - 0 * k, 70, 50, 0, 0.5 + 0.5 * Math.sin(time * 5)); drawBox({ c: 1, n: 3, kind: 0 }, 245, y + 66 - Ease.out(k) * 70, 1.1, 0, k > 0.8 ? 1 - (k - 0.8) * 5 : 1); }
      if (i === 1) { drawBox({ c: 0, n: 2, kind: 0 }, 225, y + 66, 1); drawBox({ c: 0, n: 3, kind: 0 }, 225, y, 1); drawBox({ c: 1, n: 4, kind: 0 }, 225, y - 66, 1); [[y + 33, C.mari, '+2'], [y - 33, C.sky, '+2']].forEach(q => { put(tint('badge', C.ink), 318, q[0], 58, 58); put(tint('badge', q[1]), 318, q[0], 48, 48); txt(q[2], 317, q[0], 28, C.ink); }); }
      if (i === 2) { const a = Math.sin(time * 1.6) * 0.16; for (let j = 0; j < 3; j++) { const m = j * 60 + 34; drawBox({ c: [3, 2, 0][j], n: [5, 1, 6][j], kind: 0 }, 245 + Math.sin(a) * m * 1.4, y + 92 - m, 0.9, a); } }
      if (i === 3) { slice(tint('button', C.teal), 135, y - 10, 220, 92, 40); txt('Send 96', 245, y + 30, 42, C.paper); put(tint('badge', C.ink), 245, y - 62, 86, 86); put(tint('badge', C.verm), 245, y - 62, 72, 72); txt('x2', 245, y - 63, 38, C.paper); }
      wrap(r[0], 415, y - 34, 43, C.ink, 560, 46); wrap(r[1], 415, y + 48, 36, C.soft, 560, 40);
    });
    button('got', tutAsk ? "Let's go" : 'Got it', 290, 1570, 500, 134, C.mari, 60, () => { Snd.play('click'); tutorial = false; save.tut = true; store(); });
  }
  function drawChai() {
    drawSky(); put(IMG.chai, 180, 190, 180, 270, Math.sin(time * 1.4) * 0.03); txt('Chai break', 620, 140, 118, C.verm, 'center', true, 760); txt('Take one helper for the rest of the day', 620, 246, 42, C.ink, 'center', false, 760);
    run.offer.forEach((h, k) => { const y = 350 + k * 330, p = downOn === 'help' + k ? 6 : 0; slice(IMG.panel, 70, y + p, 940, 300, 48); put(tint('badge', C.ink), 230, y + 150 + p, 212, 212); put(tint('badge', [C.sky, '#F7AE93', '#C9C7EE'][k]), 230, y + 150 + p, 194, 194); put(IMG['help_' + h], 230, y + 150 + p, 158, 158); txt(TR.HELP[h].name, 370, y + 100 + p, 66, C.ink, 'left', true, 590); wrap(TR.HELP[h].text, 370, y + 190 + p, 42, C.soft, 580, 46); area('help' + k, 70, y, 940, 300, () => { Snd.play('order', 0.8); run.pick(k); beginTrain(); }); });
    const d = TR.TRAIN[run.train]; slice(IMG.board, 70, 1370, 940, 250, 34); txt('Next: train ' + (run.train + 1) + ' of ' + TR.TRAINS, 540, 1430, 50, C.mari); txt('Earn ' + num(d.goal) + ' in tips', 540, 1498, 44, C.cream, 'center', false); txt(d.note, 540, 1562, 38, C.dim, 'center', false, 860);
    txt('Score ' + num(run.score), 540, 1690, 46, C.ink); run.help.forEach((h, i) => { const x = 540 + (i - (run.help.length - 1) / 2) * 116; put(tint('badge', C.ink), x, 1795, 104, 104); put(tint('badge', C.cream), x, 1795, 92, 92); put(IMG['help_' + h], x, 1795, 76, 76); });
  }
  function drawAlbum() {
    drawSky('#8FD6CC', '#A6E0D7'); txt('Stamp book', 540, 96, 92, C.verm); txt('Meet a neighbourhood\'s order to earn its stamp', 540, 176, 38, C.ink, 'center', false, 960);
    const done = lineDone(save.stamps);
    TR.LINES.forEach((ln, l) => {
      const y = 224 + l * 492; slice(IMG.panel, 34, y, 1012, 476, 44); ctx.fillStyle = LINECOL[l]; ctx.beginPath(); ctx.roundRect(62, y + 26, 956, 74, 16); ctx.fill(); txt(ln.name, 88, y + 62, 44, C.paper, 'left', true, 330); txt(ln.perk, 994, y + 63, 30, C.paper, 'right', false, done[l] ? 520 : 570);
      if (done[l]) put(tint('tick', C.paper), 448, y + 62, 46, 46);
      for (let j = 0; j < 4; j++) { const i = l * 4 + j, x = 168 + j * 248, n = save.stamps[i], lv = TR.level(n), yy = y + 246; if (n) put(IMG['stamp_' + i], x, yy, 200, 240, ((i * 7) % 5 - 2) * 0.012); else { put(IMG.stamp_empty, x, yy, 200, 240); wrap(TR.STOPS[i].order, x, yy, 27, C.soft, 152, 31, 'center'); }
        if (lv > 1) put(IMG[lv === 3 ? 'star_gold' : 'star_silver'], x + 82, yy - 100, 70, 70); txt(TR.STOPS[i].name, x, y + 396, 34, C.ink, 'center', true, 220); txt(!n ? 'Not yet' : lv === 3 ? n + ' orders' : n + ' of ' + TR.LEVELS[lv] + ' for ' + (lv === 1 ? 'silver' : 'gold'), x, y + 436, 25, C.soft, 'center', false, 230); }
    });
    button('back', 'Back', 340, 1734, 400, 124, C.mari, 56, () => { Snd.play('click'); go('title'); });
  }
  function drawOver() {
    drawSky(over.won ? '#FFCB5C' : '#8FD6CC', over.won ? '#FFDB84' : '#A6E0D7'); slice(IMG.panel, 60, 120, 960, 1290, 48); txt(over.won ? 'Everyone is fed!' : 'The bell beat us', 540, 220, 88, C.verm, 'center', true, 860);
    txt(over.won ? 'Six trains, and nobody missed lunch' : 'Train ' + run.train + ' needed ' + num(run.goal - run.tips) + ' more in tips', 540, 312, 42, C.soft, 'center', false, 860);
    for (let i = 0; i < 3; i++) put(IMG['man_' + i + '_' + (over.won || (i === 1 && over.isBest) ? 'cheer' : 'idle')], 300 + i * 240, 600 + Math.sin(time * 2 + i) * 4, 238, 500);
    txt(num(over.shown), 540, 950, 150, C.ink); if (over.isBest) { ctx.save(); ctx.translate(840, 860); ctx.rotate(0.12); slice(tint('button', C.verm), -130, -44, 260, 90, 40); txt('New best!', 0, -4, 42, C.paper); ctx.restore(); }
    txt('Best ' + num(over.best), 540, 1050, 40, C.soft, 'center', false);
    [[run.fed, 'boxes sent'], [run.orders, 'orders met'], [num(run.best), 'best load']].forEach((s, i) => { const x = 230 + i * 310; txt(String(s[0]), x, 1160, 62, C.teal); txt(s[1], x, 1218, 34, C.soft, 'center', false); });
    if (over.lines.length) { const l = over.lines[0]; ctx.fillStyle = LINECOL[l]; ctx.beginPath(); ctx.roundRect(100, 1270, 880, 100, 20); ctx.fill(); txt(TR.LINES[l].name + ' complete: ' + TR.LINES[l].perk, 540, 1320, 34, C.paper, 'center', false, 840); }
    else { const got = save.stamps.filter(n => n > 0).length; txt(got + ' of 12 stamps in the book', 540, 1318, 40, C.ink, 'center', false); }
    button('again', over.won ? 'Play again' : 'Try again', 190, 1460, 700, 164, C.mari, 74, () => { Snd.play('click'); newRun(); });
    button('oalbum', 'Stamp book', 100, 1664, 430, 126, C.cream, 48, () => { Snd.play('click'); go('album'); }); button('menu', 'Menu', 550, 1664, 430, 126, C.cream, 48, () => { Snd.play('click'); go('title'); });
  }
  function drawPause() {
    dim(0.72); buttons = []; const n = run.help.length, h = 640 + n * 78, y = 960 - h / 2; slice(IMG.panel, 130, y, 820, h, 48); txt('Paused', 540, y + 96, 88, C.verm);
    run.help.forEach((k, i) => { put(IMG['help_' + k], 214, y + 196 + i * 78, 62, 62); txt(TR.HELP[k].text, 262, y + 196 + i * 78, 34, C.ink, 'left', false, 640); });
    const b = y + 170 + n * 78; button('cont', 'Continue', 220, b, 640, 136, C.mari, 60, () => { Snd.play('click'); paused = false; }); button('rest', 'Start over', 220, b + 152, 640, 122, C.cream, 48, () => { Snd.play('click'); newRun(); }); button('quit', 'Menu', 220, b + 290, 640, 122, C.cream, 48, () => { Snd.play('click'); paused = false; clearFx(); run = null; go('title'); });
  }
  function toggleMute() { save.mute = !save.mute; store(); Snd.apply(); Snd.play('click'); }

  // ------------------------------------------------------------------ frame
  function step(dt) {
    time += dt; fade = Math.max(0, fade - dt * 4); shake = Math.max(0, shake - dt * 2.4); flash = Math.max(0, flash - dt * 2); meterPop = Math.max(0, meterPop - dt * 4); handShake = Math.max(0, handShake - dt * 4);
    if (paused || (tutorial && screen === 'play')) return;
    if (screen === 'play' && run) {
      if (phase === 'play') {
        for (const l of run.tick(dt)) { if (lanes[l].enter < 1) { const L = lanes[l]; tween(0.45, k => { L.enter = k; }, Ease.lin); } }
        const s = Math.ceil(run.time); if (run.running && s <= 10 && s !== lastTick && s > 0) { lastTick = s; Snd.play('tick', 0.9, s <= 3 ? 1.25 : 1); if (!rush) { rush = true; Snd.rush(true); } }
        if (run.time <= 0) ring(false);
      }
      for (let l = 0; l < 3; l++) {                  // each stack is a springy pendulum that settles at its lean
        const L = lanes[l], b = run.bikes[l], k = lean(l), n = b.boxes.length; L.moodT -= dt; L.pop = Math.max(0, L.pop - dt * 6);
        const want = n ? k * 0.2 + (Math.abs(k) > 0.68 && !calm ? Math.sin(time * 9 + l) * 0.018 : Math.sin(time * 2 + l) * 0.004) : 0; L.v += ((want - L.a) * 90 - L.v * 9) * dt; L.a = clamp(L.a + L.v * dt, -0.32, 0.32);
        if (n && Math.abs(k) > 0.68 && b.state === 0) { L.creak -= dt; if (L.creak <= 0) { L.creak = 1.4; Snd.play('creak', 0.35); } } else L.creak = 0;
        L.lit = b.state === 0 && n > 0 && run.count(b).met;
      }
    }
    const done = []; flights.forEach(f => { f.t += dt; if (f.t >= f.dur) done.push(f); }); flights = flights.filter(f => f.t < f.dur); done.forEach(landed);
    riders.forEach(r => { r.t += dt; }); riders = riders.filter(r => r.t < 1.15); rings.forEach(r => { r.t += dt; }); rings = rings.filter(r => r.t < r.dur);
    tumble.forEach(p => { p.t += dt; p.vy += 2300 * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.r += p.vr * dt; if (p.y > GROUND - 30 && p.vy > 0) { p.y = GROUND - 30; p.vy *= -0.42; p.vx *= 0.7; p.vr *= 0.5; } }); tumble = tumble.filter(p => p.t < 1.4);
    for (const t of tweens) { t.t += dt; const k = Math.min(1, t.t / t.dur); t.fn(k >= 1 ? 1 : t.ease(k)); } tweens = tweens.filter(t => t.t < t.dur);
    const due = []; timers = timers.filter(t => { t.t -= dt; if (t.t <= 0) { due.push(t); return false; } return true; }); due.sort((a, b) => a.t - b.t).forEach(t => t.fn());
    parts.forEach(p => { p.t += dt; if (p.fly || p.t < 0) return; p.vy += 900 * dt; p.vx *= 1 - 1.4 * dt; p.x += p.vx * dt; p.y += p.vy * dt; }); parts = parts.filter(p => p.t < p.life); floats.forEach(f => { f.t += dt; }); floats = floats.filter(f => f.t < 1.05);
    if (banner) { banner.t += dt; if (banner.t > banner.hold) banner = null; } if (toast) { toast.t += dt; if (toast.t > 2.6) toast = null; } if (train) { train.t += dt; if (train.t > 1.35) train = null; }
  }
  function drawFx() {
    rings.forEach(r => { const k = r.t / r.dur; put(tint('ring', r.col), r.x, r.y, 40 + r.size * Ease.out(k), 40 + r.size * Ease.out(k), 0, 1 - k); });
    flights.forEach(f => { const k = f.t / f.dur, ty = stackTop(f.lane) - BH[f.box.kind] / 2, x = lerp(f.x0, LX[f.lane] + f.off * SPREAD, k), y = lerp(f.y0, ty, k) - Math.sin(k * Math.PI) * 130; drawBox(f.box, x, y, lerp(1.55, 1, k), (1 - k) * f.off * 0.8 + Math.sin(k * Math.PI) * 0.2); });
    parts.forEach(p => { if (p.t < 0) return; const k = p.t / p.life; if (p.fly) { const e = Ease.inn(k), gx = 60 + 980 * clamp(shownTips / run.goal, 0, 1); put(IMG.coin, lerp(p.x, gx, e), lerp(p.y, 292, e) - Math.sin(k * Math.PI) * 60, p.size, p.size); } else put(p.img === 'coin' ? IMG.coin : tint(p.img, p.col), p.x, p.y, p.size * (1 - k * 0.4), p.size * (1 - k * 0.4), p.r + p.t * 6, 1 - k * k); });
    floats.forEach(f => { if (f.t < 0) return; const k = f.t / 1.05, s = k < 0.14 ? Ease.back(k / 0.14) : 1; ctx.globalAlpha = k < 0.7 ? 1 : 1 - (k - 0.7) / 0.3; outlined(f.text, f.x, f.y - 80 * Ease.out(k), Math.max(1, f.size * s), f.col); ctx.globalAlpha = 1; });
  }
  function draw() {
    buttons = []; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.globalAlpha = 1; const sh = calm ? 0 : shake * 14; if (sh > 0) ctx.translate((Math.random() - 0.5) * sh * 2, (Math.random() - 0.5) * sh * 2);
    ctx.drawImage(IMG.bg_street, -8, -14, W + 16, H + 28);
    if (screen === 'title') drawTitle(); else if (screen === 'album') drawAlbum(); else if (screen === 'over') drawOver(); else if (screen === 'chai') drawChai();
    else if (run) {
      drawLanes(); drawWeather(); drawTags();
      if (train) { const k = train.t / 1.35, x = lerp(-1300, 1300, Ease.inout(k) * 0.6 + k * 0.4); ctx.drawImage(IMG.train, x, 1130, 1244, 314); }
      drawHud(); drawHand(); drawToast(); drawFx(); if (banner) drawBanner();
      if (flash > 0) { ctx.fillStyle = 'rgba(255,241,208,' + flash * 0.5 + ')'; ctx.fillRect(-20, -20, W + 40, H + 40); }
      if (paused) drawPause();
    }
    if (tutorial) drawTutorial();
    if (fade > 0) { ctx.fillStyle = 'rgba(35,35,91,' + fade + ')'; ctx.fillRect(-40, -40, W + 80, H + 80); }
  }
  let last = 0;
  function frame(now) { const dt = Math.min(0.05, (now - last) / 1000 || 0); last = now; step(dt); draw(); requestAnimationFrame(frame); }
  function fit() { const s = Math.min(window.innerWidth / W, window.innerHeight / H); canvas.style.width = Math.floor(W * s) + 'px'; canvas.style.height = Math.floor(H * s) + 'px'; }

  // ------------------------------------------------------------------ input
  const at = e => { const r = canvas.getBoundingClientRect(); return { x: (e.clientX - r.left) * W / r.width, y: (e.clientY - r.top) * H / r.height }; };
  const hit = p => { for (let i = buttons.length - 1; i >= 0; i--) { const b = buttons[i]; if (p.x >= b.x && p.x <= b.x + b.w && p.y >= b.y && p.y <= b.y + b.h) return b; } return null; };
  canvas.addEventListener('pointerdown', e => {
    e.preventDefault(); Snd.init(); const p = at(e); if (drag && drag.id !== e.pointerId) return; downOn = null; try { canvas.setPointerCapture(e.pointerId); } catch (x) { /* synthetic */ }
    if (canFlick() && p.y > 1424) { drag = { id: e.pointerId, x: p.x, y: p.y, dx: 0, dy: 0, moved: false }; return; }
    const b = hit(p); if (b) downOn = b.id;
  });
  canvas.addEventListener('pointermove', e => { if (!drag || drag.id !== e.pointerId) return; const p = at(e); drag.dx = p.x - drag.x; drag.dy = p.y - drag.y; if (Math.hypot(drag.dx, drag.dy) > 14) drag.moved = true; });
  canvas.addEventListener('pointerup', e => {
    if (drag) { if (drag.id !== e.pointerId) return; const p = at(e), d = drag; drag = null; if (canFlick()) release(p.x - d.x, p.y - d.y); return; }
    const b = hit(at(e)), d = downOn; downOn = null; if (b && b.id === d) b.fn();
  });
  canvas.addEventListener('pointercancel', () => { drag = null; downOn = null; });
  window.addEventListener('keydown', e => { if (!run || screen !== 'play') return; const l = ['1', '2', '3'].indexOf(e.key); if (l >= 0 && phase === 'play' && !paused && !tutorial) sendBike(l); if (e.key === 'Escape' && phase === 'play') paused = !paused; });
  window.addEventListener('resize', fit);
  document.addEventListener('visibilitychange', () => { if (document.hidden && screen === 'play' && phase === 'play') { paused = true; drag = null; } if (Snd.ctx) document.hidden ? Snd.ctx.suspend() : Snd.ctx.resume(); });

  fit();
  load(() => { fade = 1; requestAnimationFrame(frame); });
  window.__tr = { get run() { return run; }, get screen() { return screen; }, get phase() { return phase; }, get lanes() { return lanes; }, get flights() { return flights; }, get tutorial() { return tutorial; }, get save() { return save; }, get buttons() { return buttons.map(b => ({ id: b.id, x: b.x + b.w / 2, y: b.y + b.h / 2, h: b.h, top: b.y })); }, step, draw, startRun };
})();
