// ===================================================================================
// Huddle Up - web version: drawing, input, sound and screens on one 1080 x 1920 canvas.
// The rules live in logic.js (HU). Positions match UIBuilder.cs in the Unity project.
// ===================================================================================
(function () {
  const W = 1080, H = 1920;
  const CX = 540, CY = 925, DX = 166, DY = 148;                 // huddle centre and cell spacing
  const PAL = { ink: '#16244a', soft: '#5a6f9c', white: '#ffffff', cream: '#fffaf0', coral: '#ff6f59', amber: '#ffa63d', gold: '#ffc93c', ice: '#3f9fd0',
    teal: '#1f9c9a', plum: '#7a5cc0', slate: '#8a97b4', points: '#ff8a3c', mult: '#3f7fd8' };
  const WARM_COL = ['#5fa9d6', '#7dbbe0', '#a9c9da', '#e9d3a0', '#ffc65c', '#ffa63d', '#ff7f3f'];
  const FONT = 'HUSans, "DejaVu Sans", Verdana, sans-serif';
  const canvas = document.getElementById('game'), ctx = canvas.getContext('2d');
  const calmMotion = !!(window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches);

  // ------------------------------------------------------------------ save data
  const store = (() => { try { return window.localStorage; } catch (e) { return null; } })();
  const Save = {
    get(k, d) { try { const v = store && store.getItem('hu_' + k); return v == null ? d : +v; } catch (e) { return d; } },
    set(k, v) { try { if (store) store.setItem('hu_' + k, String(v)); } catch (e) { /* private mode */ } },
    chick(i) { return this.get('chick_' + i, 0); },
    addChick(i) { const n = this.chick(i) + 1; this.set('chick_' + i, n); return n === 1; },
    found() { let n = 0; for (let i = 0; i < 12; i++) if (this.chick(i) > 0) n++; return n; },
  };

  // ------------------------------------------------------------------ assets
  const NAMES = ['bg_ice', 'logo', 'panel', 'panel_dark', 'button', 'card', 'glow', 'mat', 'mat_warm', 'select', 'badge', 'chill', 'snowflake', 'wind', 'wind_howl', 'path', 'path_out',
    'streak', 'particle', 'sparkle', 'heart', 'rays', 'pip', 'penguin_warm', 'penguin_ok', 'penguin_cold', 'egg_plain', 'egg_speckled', 'egg_golden', 'egg_frozen'];
  for (let i = 0; i < 12; i++) NAMES.push('perk_' + i, 'chick_' + i);
  const SOUNDS = ['shuffle', 'click', 'tick', 'wind', 'howl', 'chill', 'freeze', 'warm', 'score', 'big', 'perk', 'calm', 'hatch', 'chick', 'win', 'lose', 'music_loop'];
  const IMG = {}; let loaded = 0;
  function loadImages(done) {
    NAMES.forEach(n => { const im = new Image(); im.onload = im.onerror = () => { if (++loaded === NAMES.length) done(); }; im.src = 'assets/' + n + (n === 'bg_ice' ? '.jpg' : '.png'); IMG[n] = im; });
  }

  // ------------------------------------------------------------------ audio (WebAudio, starts on the first tap)
  const Snd = {
    ctx: null, buf: {}, music: null, mg: null, sg: null, muted: Save.get('mute', 0) === 1,
    init() {
      if (this.ctx) return;
      const AC = window.AudioContext || window.webkitAudioContext; if (!AC) return;
      this.ctx = new AC();
      this.sg = this.ctx.createGain(); this.sg.connect(this.ctx.destination);
      this.mg = this.ctx.createGain(); this.mg.connect(this.ctx.destination); this.apply();
      SOUNDS.forEach(n => fetch('assets/audio/' + n + '.mp3').then(r => r.arrayBuffer()).then(b => this.ctx.decodeAudioData(b)).then(b => {
        this.buf[n] = b;
        if (n === 'music_loop') { const s = this.ctx.createBufferSource(); s.buffer = b; s.loop = true; s.loopStart = 0.03; s.loopEnd = b.duration - 0.03; s.connect(this.mg); s.start(); this.music = s; }
      }).catch(() => {}));
    },
    play(n, vol, rate) {
      if (!this.ctx || !this.buf[n]) return;
      if (this.ctx.state === 'suspended') this.ctx.resume();
      const s = this.ctx.createBufferSource(), g = this.ctx.createGain();
      s.buffer = this.buf[n]; s.playbackRate.value = rate || 1 + (Math.random() - 0.5) * 0.06; g.gain.value = vol == null ? 1 : vol; s.connect(g); g.connect(this.sg); s.start();
    },
    apply() { if (this.sg) { this.sg.gain.value = this.muted ? 0 : 1; this.mg.gain.value = this.muted ? 0 : 0.3; } },
    toggle() { this.muted = !this.muted; Save.set('mute', this.muted ? 1 : 0); this.apply(); },
  };
  function haptic(ms) { if (!Snd.muted && navigator.vibrate) try { navigator.vibrate(ms); } catch (e) { /* not allowed */ } }

  // ------------------------------------------------------------------ tweens and timers
  const Ease = {
    out: t => 1 - Math.pow(1 - t, 3), io: t => t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2,
    back: t => 1 + 2.70158 * Math.pow(t - 1, 3) + 1.70158 * Math.pow(t - 1, 2), lin: t => t,
  };
  let tweens = [], timers = [];
  const tween = (dur, fn, ease) => tweens.push({ t: 0, dur, fn, ease: ease || Ease.out });
  const after = (t, fn) => timers.push({ t, fn });

  // ------------------------------------------------------------------ effects
  let parts = [], floats = [], shake = 0, gustFx = null, snow = [];
  for (let i = 0; i < 90; i++) snow.push({ x: Math.random() * W, y: Math.random() * H, z: 0.4 + Math.random() * 0.9, p: Math.random() * 7 });
  let windX = -40, windY = 60;
  function burst(x, y, n, col, img, speed) {
    for (let i = 0; i < n; i++) { const a = Math.random() * 6.283, v = (speed || 420) * (0.3 + Math.random() * 0.7);
      parts.push({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v - 80, t: 0, life: 0.45 + Math.random() * 0.45, size: 16 + Math.random() * 24, col, img: img || 'particle' }); }
  }
  function float(text, x, y, col, size, delay) { floats.push({ text, x, y, col, size: size || 52, t: -(delay || 0) }); }

  // ------------------------------------------------------------------ state
  let screen = 'loading';          // loading, title, play, perk, over, hatch, album
  let run = null, busy = false, press = -1, preview = null, tutorial = false, tip = null, banner = null, idle = 0, hint = -1, time = 0;
  let pen = [];                    // what is shown for each penguin (by id)
  let shown = { points: 0, mult: 0, xmult: 1, total: 0, label: '' }, dispScore = 0, groupPulse = 0, perkWiggle = [0, 0], eggPop = 0;
  let offers = [], over = null, hatching = null, albumBack = 'title', fade = 0;

  const centre = i => ({ x: CX + DX * (HU.POS[i][0] + HU.POS[i][1] / 2), y: CY + DY * HU.POS[i][1] });
  const CELL = []; for (let i = 0; i < HU.CELLS; i++) CELL.push(centre(i));
  const ORDER = [...CELL.keys()].sort((a, b) => CELL[a].y - CELL[b].y || CELL[a].x - CELL[b].x);
  const DIRV = [[1, 0], [0.5, 1], [-0.5, 1], [-1, 0], [-0.5, -1], [0.5, -1]].map(d => [d[0] * DX, d[1] * DY]);   // screen step for each wind side

  function syncPens() {
    pen = [];
    for (let c = 0; c < HU.CELLS; c++) pen[run.id[c]] = { cell: c, x: CELL[c].x, y: CELL[c].y, warm: run.warm[c], egg: run.egg[c], frozen: false, hop: 0, shake: 0, pop: 0 };
  }
  function setLabel(label) { shown = { points: 0, mult: 0, xmult: 1, total: 0, label }; }
  function go(next) { screen = next; fade = 1; }

  function startRun(seed) {
    tweens = []; timers = [];
    run = HU.newRun(seed == null ? (Math.random() * 4294967296) >>> 0 : seed, Save.get('winter', 1));
    busy = false; press = -1; preview = null; idle = 0; hint = -1; dispScore = 0; perkWiggle = [0, 0]; tip = null;
    syncPens();
    pen.forEach((p, i) => { p.pop = -1; after(0.02 * i, () => tween(0.4, k => { p.pop = k - 1; }, Ease.back)); });
    after(0.9, () => pen.forEach(p => { p.pop = 0; }));
    setLabel('Tap a penguin to bring it in');
    go('play');
    banner = { title: 'Winter ' + run.winter, sub: 'Save ' + HU.winter(run.winter).quota + ' of 19 eggs', t: 0 };
    Save.set('runs', Save.get('runs', 0) + 1);
    if (!Save.get('tut', 0)) tutorial = true;
  }

  // ------------------------------------------------------------------ one turn
  function commit(i) {
    busy = true; hint = -1; idle = 0; press = -1; preview = null;
    const turn = run.turn, gust = run.gusts[turn], out = HU.play(run, i);
    const p = out.path;
    Snd.play('shuffle'); haptic(10);
    // 1) the tapped penguin hops to the middle, the others step out
    p.forEach((cell, k) => {
      const to = k === 0 ? 0 : p[k - 1], w = pen.find(q => q.cell === cell);
      if (p.length === 1) { w.hop = 0; tween(0.3, t => { w.hop = Math.sin(t * Math.PI) * 14; }, Ease.lin); return; }
      w.next = to;
      const a = CELL[cell], b = CELL[to];
      tween(0.34, t => { w.x = a.x + (b.x - a.x) * t; w.y = a.y + (b.y - a.y) * t; w.hop = Math.sin(t * Math.PI) * (k === 0 ? 60 : 16); }, Ease.io);
    });
    after(0.36, () => { pen.forEach(q => { if (q.next != null) { q.cell = q.next; q.next = null; } }); byCell(c => out.afterMove[c]); });
    // 2) the gust
    after(0.42, () => {
      Snd.play(gust.howl ? 'howl' : 'wind', gust.howl ? 0.9 : 0.75);
      gustFx = { from: gust.from, howl: gust.howl, t: 0, dur: gust.howl ? 1.0 : 0.75 };
      if (gust.howl) { shake = 0.7; haptic(50); }
    });
    after(0.72, () => {
      let any = false;
      pen.forEach(q => { const n = out.chill[q.cell]; if (!n) return; any = true; q.shake = 1; q.warm = out.afterWind[q.cell]; float('-' + n, q.x, q.y - 104, '#d6f1ff', 50); burst(q.x, q.y - 112, 4, '#ffffff', 'particle', 240); });
      if (any) Snd.play('chill', 0.6);
      out.saved.forEach(c => { const q = at(c); float('Saved!', q.x, q.y - 130, PAL.coral, 44); burst(q.x, q.y, 8, '#ff8fa3', 'heart', 300); });
      out.frozen.forEach((c, k) => { const q = at(c); q.frozen = true; eggPop = 1;
        if (k === 0) { Snd.play('freeze'); haptic(40); shake = Math.max(shake, 0.4); }
        burst(q.x, q.y + 50, 12, '#a8daf2', 'particle', 360);
        after(0.75, () => { q.frozen = false; q.egg = 0; }); });
      if (out.frozen.length) shown.label = out.frozen.length === 1 ? 'An egg froze' : out.frozen.length + ' eggs froze';
    });
    // 3) body heat
    after(1.12, () => {
      Snd.play('warm', 0.45);
      pen.forEach(q => { if (out.afterHeat[q.cell] > q.warm) burst(q.x, q.y + 40, q.cell === 0 ? 7 : 2, '#ffc46a', 'particle', 170); q.warm = out.afterHeat[q.cell]; });
    });
    // 4) the warm group scores
    after(1.4, () => {
      const s = out.score;
      groupPulse = 1;
      const lab = out.frozen.length ? (out.frozen.length === 1 ? 'An egg froze' : out.frozen.length + ' eggs froze') : s.group.length ? 'Warm group of ' + s.group.length : 'No one is warm yet';
      shown = { points: s.points, mult: s.mult, xmult: s.xmult, total: 0, label: lab };
      s.notes.forEach(id => { const k = run.perks.indexOf(id); if (k >= 0) perkWiggle[k] = 1; });
      const big = s.total >= 1000;
      Snd.play(big ? 'big' : 'score', 0.8);
      tween(0.35, k => { shown.total = Math.round(s.total * k); });
      if (s.total) float('+' + s.total, CX, 480, big ? '#ffd257' : PAL.white, big ? 96 : 72);
      s.group.forEach(c => burst(CELL[c].x, CELL[c].y - 30, big ? 5 : 2, '#ffd98a', 'sparkle', 300));
      if (big) shake = Math.max(shake, 0.35);
      const from = dispScore; tween(0.5, k => { dispScore = Math.round(from + (run.score - from) * k); });
    });
    after(run.over ? 2.5 : 2.0, () => {
      byCell(c => run.warm[c]);
      if (run.over) return endRun();
      if (out.calm) { offers = HU.offers(run); Snd.play('calm', 0.8); go('perk'); return; }
      busy = false;
      const left = HU.GUSTS - run.turn, g = run.gusts[run.turn];
      setLabel(left === 1 ? 'Last gust, hold on!' : g.howl ? 'A howling gust is next' : 'Who comes in next?');
    });
  }
  const at = c => pen.find(q => q.cell === c);
  function byCell(fn) { pen.forEach(q => { q.warm = fn(q.cell); }); }

  function takePerk(id) {
    Snd.play('perk');
    HU.pickPerk(run, id);
    byCell(c => run.warm[c]);
    perkWiggle[run.perks.length - 1] = 1;
    busy = false; go('play');
    setLabel(run.turn === 4 ? 'The second storm rolls in' : 'The last storm rolls in');
    banner = { title: 'Storm ' + (run.turn / 4 + 1) + ' of 3', sub: HU.PERKS[id].name, t: 0 };
    if (id === 9) pen.forEach(q => burst(q.x, q.y, 3, '#ffc46a', 'sparkle', 260));
  }

  function endRun() {
    const bonus = run.won ? HU.eggBonus(run) : 0, best = Save.get('best', 0);
    run.score += bonus; dispScore = run.score;
    const isBest = run.score > best; if (isBest) Save.set('best', run.score);
    const special = run.won ? run.egg.filter(e => e >= 2).length : 0;
    over = { won: run.won, eggs: HU.eggs(run), quota: HU.winter(run.winter).quota, bonus, score: run.score, best: Math.max(best, run.score), isBest, special, bestGust: run.bestGust, winter: run.winter, turn: run.turn };
    if (run.won) {
      Save.set('winter', Math.max(Save.get('winter', 1), run.winter + 1));
      hatching = HU.hatch(run).map(h => ({ chick: h.chick, golden: h.chick >= 9, first: Save.addChick(h.chick), k: 0 }));
    } else hatching = null;
    Snd.play(run.won ? 'win' : 'lose'); haptic(80);
    if (run.won) for (let k = 0; k < 6; k++) after(k * 0.18, () => burst(180 + Math.random() * 720, 420 + Math.random() * 500, 22, ['#ffd257', '#ff8fa3', '#8fe0ff'][k % 3], 'sparkle', 700));
    busy = false; go('over');
  }

  function startHatch() {
    go('hatch');
    hatching.forEach((h, k) => {
      after(0.5 + k * 0.85, () => { h.wob = 1; Snd.play('hatch', 0.8); });
      after(1.0 + k * 0.85, () => { h.wob = 0; const q = hatchPos(k); burst(q.x, q.y, h.golden ? 40 : 18, h.golden ? '#ffd257' : '#a9e4d6', 'sparkle', h.golden ? 700 : 460); Snd.play('chick'); if (h.golden) Snd.play('big', 0.6); haptic(20); tween(0.4, t => { h.k = t; }, Ease.back); });
    });
  }
  function hatchPos(k) { const n = hatching.length; return n === 1 ? { x: 540, y: 880 } : n === 2 ? { x: 300 + k * 480, y: 880 } : k === 0 && n === 3 ? { x: 540, y: 660 } : n === 3 ? { x: 60 + k * 240 + (k - 1) * 240, y: 1100 } : { x: 300 + (k % 2) * 480, y: 660 + (k >> 1) * 440 }; }

  // ------------------------------------------------------------------ input
  let buttons = [], pressedBtn = null;
  function toLogical(e) { const r = canvas.getBoundingClientRect(); return { x: (e.clientX - r.left) * (r.width ? W / r.width : 1), y: (e.clientY - r.top) * (r.height ? H / r.height : 1) }; }
  function hitButton(p) { for (let i = buttons.length - 1; i >= 0; i--) { const b = buttons[i]; if (p.x >= b.x && p.x <= b.x + b.w && p.y >= b.y && p.y <= b.y + b.h) return b; } return null; }
  function cellAt(p) { let best = -1, bd = 98; for (let i = 0; i < HU.CELLS; i++) { const d = Math.hypot(p.x - CELL[i].x, (p.y - CELL[i].y + 14) * 0.95); if (d < bd) { bd = d; best = i; } } return best; }
  function setPress(i) {
    if (i === press) return;
    press = i; preview = i >= 0 ? HU.forecast(run, i) : null;
    if (i >= 0) { Snd.play('tick', 0.5); haptic(6); }
  }
  const canPlay = () => screen === 'play' && !busy && !tutorial && !tip;
  canvas.addEventListener('pointerdown', e => {
    e.preventDefault(); Snd.init(); try { canvas.setPointerCapture(e.pointerId); } catch (x) { /* synthetic event */ }
    const p = toLogical(e), b = hitButton(p); idle = 0;
    if (b) { pressedBtn = b; return; }
    if (canPlay()) setPress(cellAt(p));
  });
  canvas.addEventListener('pointermove', e => { e.preventDefault(); if (press >= 0 || (e.buttons && canPlay() && !pressedBtn)) setPress(cellAt(toLogical(e))); });
  canvas.addEventListener('pointerup', e => {
    e.preventDefault(); const p = toLogical(e);
    if (pressedBtn) { const b = hitButton(p); if (b && b.id === pressedBtn.id) { Snd.play('click', 0.8); b.on(); } pressedBtn = null; return; }
    if (tip) { tip = null; return; }
    if (press >= 0) { const i = press; if (canPlay() && cellAt(p) === i) commit(i); else { press = -1; preview = null; } }
  });
  canvas.addEventListener('pointercancel', () => { press = -1; preview = null; pressedBtn = null; });
  canvas.addEventListener('contextmenu', e => e.preventDefault());
  window.addEventListener('keydown', e => { if (e.key === 'm') Snd.toggle(); });

  // ------------------------------------------------------------------ drawing helpers
  const img = (n, x, y, w, h) => { const i = IMG[n]; if (i && i.width) ctx.drawImage(i, x, y, w, h == null ? w * i.height / i.width : h); };
  const imgC = (n, x, y, w, h) => { const i = IMG[n]; if (!i || !i.width) return; const hh = h == null ? w * i.height / i.width : h; ctx.drawImage(i, x - w / 2, y - hh / 2, w, hh); };
  function imgR(n, x, y, w, rot, h) { ctx.save(); ctx.translate(x, y); ctx.rotate(rot); imgC(n, 0, 0, w, h); ctx.restore(); }
  function nine(n, x, y, w, h, src) {
    const im = src || IMG[n], b = 48, s = im.width; if (!s) return;
    const d = Math.min(b, w / 2, h / 2), X = [x, x + d, x + w - d], Y = [y, y + d, y + h - d], SW = [b, s - 2 * b, b], DW = [d, w - 2 * d, d], DH = [d, h - 2 * d, d], SX = [0, b, s - b];
    for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) if (DW[i] > 0 && DH[j] > 0) ctx.drawImage(im, SX[i], SX[j], SW[i], SW[j], X[i], Y[j], DW[i] + (i < 2 ? 0.6 : 0), DH[j] + (j < 2 ? 0.6 : 0));
  }
  const tinted = {};
  function tint(n, col) {                                        // the button sprite multiplied by a colour, like uGUI does
    const key = n + col; if (tinted[key]) return tinted[key];
    const im = IMG[n]; if (!im || !im.width) return im;
    const c = document.createElement('canvas'); c.width = im.width; c.height = im.height; const x = c.getContext('2d');
    x.drawImage(im, 0, 0); x.globalCompositeOperation = 'multiply'; x.fillStyle = col; x.fillRect(0, 0, c.width, c.height); x.globalCompositeOperation = 'destination-in'; x.drawImage(im, 0, 0);
    return (tinted[key] = c);
  }
  function text(s, x, y, size, col, align, outline, maxW) {
    ctx.font = size + 'px ' + FONT; ctx.textAlign = align || 'center'; ctx.textBaseline = 'middle';
    if (maxW) { const w = ctx.measureText(s).width; if (w > maxW) ctx.font = Math.floor(size * maxW / w) + 'px ' + FONT; }
    if (outline) { ctx.lineJoin = 'round'; ctx.lineWidth = Math.max(5, size / 6); ctx.strokeStyle = outline; ctx.strokeText(s, x, y); }
    ctx.fillStyle = col; ctx.fillText(s, x, y);
  }
  function wrap(s, x, y, maxW, size, col, lh, align) {
    ctx.font = size + 'px ' + FONT; const lines = []; let line = '';
    for (const w of s.split(' ')) { const t = line ? line + ' ' + w : w; if (ctx.measureText(t).width > maxW && line) { lines.push(line); line = w; } else line = t; }
    lines.push(line); lines.forEach((l, i) => text(l, x, y + i * (lh || size * 1.32), size, col, align)); return lines.length;
  }
  function button(id, x, y, w, h, label, col, on, size) {
    const dn = pressedBtn && pressedBtn.id === id; ctx.save(); if (dn) { ctx.translate(x + w / 2, y + h / 2); ctx.scale(0.96, 0.96); ctx.translate(-x - w / 2, -y - h / 2); }
    nine('button', x, y, w, h, tint('button', col));
    if (label) text(label, x + w / 2, y + h / 2 - 6, size || 48, PAL.white, 'center', 'rgba(22,36,74,0.55)', w - 50);
    ctx.restore(); buttons.push({ id, x, y, w, h, on });
  }
  function scrim(a) { ctx.fillStyle = `rgba(22,36,74,${a})`; ctx.fillRect(-60, -60, W + 120, H + 120); buttons.length = 0; }

  // ------------------------------------------------------------------ the huddle
  function windFrom(d) { const v = DIRV[d], len = Math.hypot(v[0], v[1]), far = d === 0 || d === 3 ? 474 : d < 3 ? 500 : 520; return { x: CX + v[0] / len * far, y: CY - 14 + v[1] / len * far, rot: Math.atan2(-v[1], -v[0]) }; }

  function drawPenguin(q, st) {
    const bob = calmMotion ? 0 : Math.sin(time * 2.2 + q.cell * 1.3) * 2.2, cold = q.warm <= 1, warm = q.warm >= HU.TOASTY;
    let x = q.x, y = q.y - q.hop;
    if (q.shake > 0) x += Math.sin(time * 70) * 7 * q.shake; else if (cold && !calmMotion) x += Math.sin(time * 34 + q.cell) * 1.6;
    const s = 1 + (q.pop || 0), sq = 1 + bob * 0.004;
    ctx.save(); ctx.translate(x, y + 86); ctx.scale(Math.max(0.01, s), Math.max(0.01, s) * sq);
    img(warm ? 'penguin_warm' : cold ? 'penguin_cold' : 'penguin_ok', -84, -196, 168);
    const e = q.frozen ? 'egg_frozen' : [null, 'egg_plain', 'egg_speckled', 'egg_golden'][q.egg];
    if (e) img(e, -29, -62, 58);
    // warmth, worn on the chest so the row in front never hides it
    imgC('badge', 0, -88, 52); ctx.beginPath(); ctx.arc(0, -88.7, 18.5, 0, 7); ctx.fillStyle = WARM_COL[q.warm]; ctx.fill();
    text(String(q.warm), 0, -87, 29, PAL.ink);
    ctx.restore();
  }

  function drawHuddle() {
    const g = run.gusts[Math.min(run.turn, HU.GUSTS - 1)];
    const group = HU.warmGroup({ warm: cellWarm() });
    const pulse = 1 + groupPulse * 0.25 + Math.sin(time * 3) * 0.03;
    ctx.globalAlpha = 1;
    for (const c of ORDER) imgC('mat', CELL[c].x, CELL[c].y + 74, 176);
    if (group.length > 1) for (const c of group) { imgC('glow', CELL[c].x, CELL[c].y + 10, 300 * pulse, 290 * pulse); imgC('mat_warm', CELL[c].x, CELL[c].y + 74, 176); }
    ctx.globalAlpha = 1;
    // the coming gust: arrow and chill marks
    const st = preview, chill = busy || screen !== 'play' ? null : HU.chill(run, g);
    const list = pen.slice().sort((a, b) => a.y - b.y || a.x - b.x);
    for (const q of list) {
      if (press >= 0 && q.cell === press) imgC('select', q.x, q.y + 4, 196 + Math.sin(time * 9) * 5);
      if (hint === q.cell && press < 0) { ctx.globalAlpha = 0.5 + 0.5 * Math.sin(time * 5); imgC('select', q.x, q.y + 4, 196); ctx.globalAlpha = 1; }
      drawPenguin(q);
    }
    if (chill) for (const c of ORDER) if (chill[c]) {
      const who = st ? st.afterMove[c] : run.warm[c], has = st ? st.state.egg[c] !== 0 || st.frozen.indexOf(c) >= 0 : run.egg[c] !== 0, risk = has && who - chill[c] <= 0;
      const x = CELL[c].x, y = CELL[c].y - 118 + (risk ? Math.sin(time * 9) * 4 : 0);
      ctx.drawImage(risk ? tint('badge', '#ff8d7c') : IMG.chill, x - 31, y - 31, 62, 62); text('-' + chill[c], x - 2, y + 1, 30, risk ? PAL.ink : PAL.white);
    }
    if (press > 0) {
      const p = HU.path(run, press), off = 27;
      const arrow = (a, b, col, w) => { const A = CELL[a], B = CELL[b], dx = B.x - A.x, dy = B.y - A.y, l = Math.hypot(dx, dy), nx = -dy / l * off, ny = dx / l * off;
        ctx.save(); ctx.translate((A.x + B.x) / 2 + nx, (A.y + B.y) / 2 - 20 + ny); ctx.rotate(Math.atan2(dy, dx)); ctx.drawImage(IMG[col], -l * w / 2, -32, l * w, 64); ctx.restore(); };
      for (let k = p.length - 1; k > 0; k--) arrow(p[k], p[k - 1], 'path_out', 0.72);
      arrow(p[0], 0, 'path', p.length > 2 ? 0.66 : 0.86);
    }
    if (screen === 'play' && (!busy || (gustFx && gustFx.t < 0.3))) {
      const a = windFrom(g.from), push = Math.sin(time * 5) * 9; ctx.save();
      ctx.translate(a.x + Math.cos(a.rot) * push, a.y + Math.sin(a.rot) * push); ctx.rotate(a.rot); imgC(g.howl ? 'wind_howl' : 'wind', 0, 0, g.howl ? 144 : 126); ctx.restore();
    }
  }
  function cellWarm() { const w = new Array(HU.CELLS).fill(0); pen.forEach(q => { w[q.cell] = q.warm; }); return w; }

  function drawHud() {
    nine('panel', 24, 24, 1032, 156);
    text('Winter ' + run.winter, 62, 74, 46, PAL.ink, 'left', null, 300);
    for (let g = 0; g < HU.GUSTS; g++) {
      const x = 78 + g * 31 + Math.floor(g / 4) * 16, done = g < run.turn, cur = g === run.turn;
      const s = cur ? 38 + Math.sin(time * 6) * 3 : 29;
      ctx.drawImage(tint('pip', done ? '#a9bbd6' : run.gusts[g].howl ? '#a583ec' : '#7fcdf0'), x - s / 2, 132 - s / 2, s, s);
    }
    const n = HU.eggs(run), q = HU.winter(run.winter).quota, tight = n - q <= 1, es = 1 + eggPop * 0.3;
    imgC('egg_plain', 534, 100, 66 * es);
    text(String(n), 580, 82, 60, tight ? PAL.coral : PAL.ink, 'left'); text('save ' + q, 580, 136, 27, PAL.soft, 'left');
    text('Score', 900, 62, 27, PAL.soft, 'right'); text(dispScore.toLocaleString('en-US'), 900, 112, 52, PAL.ink, 'right', null, 220);
    button('mute', 932, 52, 96, 96, '', Snd.muted ? '#a9b4cc' : PAL.teal, () => Snd.toggle());
    text('\u266a', 980, 94, 50, PAL.white); if (Snd.muted) { ctx.strokeStyle = PAL.coral; ctx.lineWidth = 9; ctx.lineCap = 'round'; ctx.beginPath(); ctx.moveTo(956, 122); ctx.lineTo(1004, 68); ctx.stroke(); }
  }

  function drawScore() {
    const s = preview ? { points: preview.score.points, mult: preview.score.mult, xmult: preview.score.xmult, total: preview.score.total } : shown;
    let label = shown.label;
    if (preview) { const f = preview.frozen.length; label = (press === 0 ? 'Hold still: ' : '') + (f ? (f === 1 ? '1 egg would freeze' : f + ' eggs would freeze') : 'No egg freezes') + ', warm group ' + preview.score.group.length; }
    nine('panel_dark', 60, 192, 960, 170);
    text(label, 540, 230, 34, preview && preview.frozen.length ? '#ffb3a6' : '#ffe2a8', 'center', null, 880);
    nine('button', 96, 262, 230, 82, tint('button', PAL.points)); text(String(s.points), 211, 298, 46, PAL.white);
    text('x', 350, 300, 40, PAL.white);
    nine('button', 374, 262, 200, 82, tint('button', PAL.mult)); text(String(s.mult), 474, 298, 46, PAL.white);
    if (s.xmult > 1) { text('x', 598, 300, 40, PAL.white); nine('button', 620, 262, 120, 82, tint('button', PAL.plum)); text(String(s.xmult), 680, 298, 46, PAL.white); }
    text('=', s.xmult > 1 ? 768 : 610, 300, 42, PAL.white); text(s.total.toLocaleString('en-US'), s.xmult > 1 ? 890 : 810, 300, 60, preview ? '#cfe3ff' : PAL.gold, 'center', null, 230);
  }

  function drawBottom() {
    nine('panel', 40, 1530, 1000, 260);
    const nx = run.gusts[run.turn + (busy ? 0 : 1)];
    text('Next gust', 190, 1572, 30, PAL.soft);
    ctx.beginPath(); ctx.arc(190, 1672, 74, 0, 7); ctx.fillStyle = '#dcedfb'; ctx.fill();
    if (nx) { const v = DIRV[nx.from]; imgR(nx.howl ? 'wind_howl' : 'wind', 190, 1672, 112, Math.atan2(-v[1], -v[0])); text(nx.howl ? 'howling' : 'normal', 190, 1760, 26, nx.howl ? PAL.plum : PAL.soft); }
    else text(run.turn >= 11 ? 'None' : '', 190, 1672, 34, PAL.soft);
    text('Perks', 480, 1572, 30, PAL.soft);
    for (let k = 0; k < 2; k++) {
      const x = 405 + k * 150, id = run.perks[k];
      if (id == null) { ctx.beginPath(); ctx.arc(x, 1672, 62, 0, 7); ctx.fillStyle = '#e4eefa'; ctx.fill(); ctx.setLineDash([12, 10]); ctx.lineWidth = 4; ctx.strokeStyle = '#a9c4e2'; ctx.stroke(); ctx.setLineDash([]); text('gust ' + (k + 1) * 4, x, 1672, 24, PAL.soft); }
      else { imgR('perk_' + id, x, 1672, 134, Math.sin(perkWiggle[k] * 20) * 0.25 * perkWiggle[k]); buttons.push({ id: 'slot' + k, x: x - 67, y: 1605, w: 134, h: 134, on: () => { tip = id; } }); }
    }
    text('Each gust', 825, 1572, 30, PAL.soft);
    const howl = run.gusts[Math.min(run.turn - (busy && run.turn > 0 ? 1 : 0), 11)].howl, front = howl ? (HU.has(run, 1) ? 2 : 3) : 2;
    const rows = [['In the wind', '-' + front, PAL.ice], ['Out of the wind', '+1', '#e08a1e'], ['In the middle', '+2', '#ff6a2e']]; if (howl) rows.splice(1, 0, ['Second row', '-1', PAL.ice]);
    const lh = howl ? 42 : 54; rows.forEach((r, i) => { const y = 1624 + i * lh; text(r[0], 660, y, 28, PAL.ink, 'left'); text(r[1], 1004, y, 34, r[2], 'right'); });
  }

  function drawPlay() {
    drawHuddle(); drawFx(); drawHud(); drawScore(); drawBottom();
    text(busy ? '' : press >= 0 ? 'Let go to choose, slide to change' : 'Hold a penguin to see what happens', 540, 1462, 32, PAL.soft);
    if (banner) { const a = Math.min(1, banner.t / 0.2) * Math.min(1, Math.max(0, (1.7 - banner.t) / 0.3)), y = 925 + (1 - Math.min(1, banner.t / 0.25)) * 40; ctx.globalAlpha = a; nine('panel_dark', 170, y - 120, 740, 240); text(banner.title, 540, y - 38, 84, PAL.white); text(banner.sub, 540, y + 48, 42, '#ffe2a8', 'center', null, 660); ctx.globalAlpha = 1; }
    if (tutorial) drawTutorial();
    if (tip != null) { scrim(0.45); nine('card', 150, 1080, 780, 330); imgC('perk_' + tip, 270, 1235, 170); text(HU.PERKS[tip].name, 380, 1170, 44, PAL.ink, 'left', null, 500); wrap(HU.PERKS[tip].desc, 380, 1236, 490, 32, PAL.soft, 44, 'left'); buttons.push({ id: 'tipclose', x: 0, y: 0, w: W, h: H, on: () => { tip = null; } }); }
  }

  function drawTutorial() {
    scrim(0.55); nine('panel', 80, 420, 920, 1080);
    text('Keep the eggs warm', 540, 500, 62, PAL.ink, 'center', null, 820);
    const rows = [
      [() => imgC('wind', 210, 640, 150), 'The arrow shows where the next gust hits. The front penguins lose warmth.'],
      [() => { imgC('penguin_cold', 210, 830, 128); imgC('path', 210, 930, 96); }, 'Tap a penguin to bring it into the warm middle. The others in line step out.'],
      [() => { imgC('glow', 210, 1050, 210); imgC('penguin_warm', 170, 1050, 100); imgC('penguin_warm', 250, 1056, 100); }, 'Touching penguins with 4+ warmth score: warmth x group size.'],
      [() => { imgC('egg_speckled', 175, 1225, 74); imgC('egg_golden', 250, 1225, 74); }, 'At 0 warmth an egg freezes. Survive 12 gusts to hatch the special eggs.'],
    ];
    const ys = [600, 800, 1000, 1180]; rows.forEach((r, i) => { r[0](); wrap(r[1], 330, ys[i], 610, 33, PAL.ink, 46, 'left'); });
    button('tut', 310, 1350, 460, 120, 'Got it', PAL.coral, () => { tutorial = false; Save.set('tut', 1); }, 52);
  }

  function drawPerk() {
    drawHuddle(); drawHud(); scrim(0.62);
    text('The wind drops', 540, 330, 78, PAL.white); text('Pick a perk for the next storm', 540, 420, 40, '#ffe2a8');
    offers.forEach((id, k) => {
      const y = 500 + k * 330, dn = pressedBtn && pressedBtn.id === 'perk' + k; ctx.save(); if (dn) { ctx.translate(540, y + 150); ctx.scale(0.97, 0.97); ctx.translate(-540, -y - 150); }
      nine('card', 90, y, 900, 300); imgC('perk_' + id, 245, y + 146, 210); text(HU.PERKS[id].name, 390, y + 88, 52, PAL.ink, 'left', null, 540); wrap(HU.PERKS[id].desc, 390, y + 156, 550, 36, PAL.soft, 48, 'left'); ctx.restore();
      buttons.push({ id: 'perk' + k, x: 90, y, w: 900, h: 300, on: () => takePerk(id) });
    });
    text(HU.eggs(run) + ' eggs warm, ' + (HU.GUSTS - run.turn) + ' gusts to go', 540, 1545, 38, PAL.white);
  }

  function drawOver() {
    drawHuddle(); scrim(0.6); const o = over;
    nine('panel', 90, 300, 900, 1120);
    text(o.won ? 'Winter ' + o.winter + ' survived!' : 'Too many eggs froze', 540, 400, 66, o.won ? PAL.teal : PAL.coral, 'center', null, 800);
    if (o.won) { imgC('glow', 540, 640, 520, 460); imgC('penguin_warm', 360, 640, 210); imgC('penguin_warm', 720, 640, 210); imgC('penguin_warm', 540, 650, 270); imgC(o.special ? 'egg_golden' : 'egg_plain', 540, 770, 88); }
    else { imgC('penguin_cold', 540, 630, 250); imgC('egg_frozen', 540, 745, 86); }
    text(o.won ? 'You saved ' + o.eggs + ' of 19 eggs' : o.eggs + ' left, and winter ' + o.winter + ' needs ' + o.quota, 540, 880, 42, PAL.ink, 'center', null, 800);
    text(o.won ? 'Egg bonus +' + o.bonus.toLocaleString('en-US') : 'You lasted ' + o.turn + ' of 12 gusts', 540, 942, 34, PAL.soft);
    text(o.score.toLocaleString('en-US'), 540, 1040, 104, PAL.ink); if (o.isBest) { ctx.save(); ctx.translate(850, 985); ctx.rotate(0.16); nine('button', -100, -36, 200, 76, tint('button', PAL.amber)); text('New best!', 0, -2, 30, PAL.white); ctx.restore(); }
    text('Best ' + o.best.toLocaleString('en-US') + '   Best gust ' + o.bestGust.toLocaleString('en-US'), 540, 1130, 32, PAL.soft, 'center', null, 800);
    if (o.won && o.special) button('hatch', 210, 1200, 660, 150, 'Hatch ' + o.special + (o.special === 1 ? ' egg' : ' eggs'), PAL.coral, startHatch, 58);
    else button('retry', 210, 1200, 660, 150, o.won ? 'Next winter' : 'Try again', PAL.coral, () => startRun(), 58);
    button('menu', 340, 1470, 400, 110, 'Menu', PAL.ice, () => go('title'), 42);
  }

  function drawHatch() {
    drawHuddle(); scrim(0.84); text(hatching.length === 1 ? 'Your egg is hatching' : 'Your eggs are hatching', 540, 340, 62, PAL.white);
    hatching.forEach((h, k) => {
      const p = hatchPos(k);
      if (h.golden) imgR('rays', p.x, p.y, 500, time * 0.4);
      if (h.k > 0) { const s = 300 * h.k; imgC('chick_' + h.chick, p.x, p.y + 10, s); text(HU.CHICKS[h.chick].name, p.x, p.y + 185, 44, PAL.white); if (h.first) { nine('button', p.x + 40, p.y - 170, 150, 70, tint('button', PAL.coral)); text('NEW', p.x + 115, p.y - 139, 32, PAL.white); } }
      else imgR(h.golden ? 'egg_golden' : 'egg_speckled', p.x, p.y + 20, 170, h.wob ? Math.sin(time * 40) * 0.16 : Math.sin(time * 3 + k) * 0.04);
    });
    if (hatching.every(h => h.k > 0)) { text('Album ' + Save.found() + ' of 12', 540, 1380, 40, '#ffe2a8'); button('next', 210, 1430, 660, 150, 'Next winter', PAL.coral, () => startRun(), 58); button('album', 340, 1610, 400, 110, 'Album', PAL.ice, () => { albumBack = 'hatch'; go('album'); }, 42); }
  }

  function drawTitle() {
    imgC('logo', 540, 330 + Math.sin(time * 1.6) * 8, 900);
    text('Shuffle the penguins, save the eggs', 540, 590, 40, PAL.ink, 'center', null, 960);
    ctx.globalAlpha = 0.9; imgC('glow', 540, 1000, 900, 640); ctx.globalAlpha = 1;
    const b = i => calmMotion ? 0 : Math.sin(time * 2.4 + i) * 6;
    [[300, 900, 210, 'ok'], [780, 900, 210, 'ok'], [540, 880, 220, 'warm'], [200, 1040, 240, 'cold'], [880, 1040, 240, 'ok'], [400, 1050, 260, 'warm'], [690, 1050, 260, 'warm'], [540, 1130, 300, 'warm']].forEach((p, i) => imgC('penguin_' + p[3], p[0], p[1] + b(i), p[2]));
    imgC('egg_golden', 540, 1272 + b(7), 100); imgC('egg_speckled', 400, 1172 + b(5), 78); imgC('egg_plain', 690, 1172 + b(6), 78);
    button('play', 210, 1390, 660, 170, 'Play winter ' + Save.get('winter', 1), PAL.coral, () => startRun(), 62);
    button('album', 210, 1590, 420, 120, 'Album ' + Save.found() + '/12', PAL.ice, () => { albumBack = 'title'; go('album'); }, 42);
    button('mute', 650, 1590, 220, 120, Snd.muted ? '\u266a off' : '\u266a on', Snd.muted ? '#a9b4cc' : PAL.teal, () => Snd.toggle(), 42);
    text('Best score ' + Save.get('best', 0).toLocaleString('en-US'), 540, 1765, 38, PAL.ink);
  }

  function drawAlbum() {
    scrim(0.72); text('Chick album', 540, 130, 76, PAL.white); text(Save.found() + ' of 12 hatched', 540, 210, 38, '#ffe2a8');
    for (let i = 0; i < 12; i++) {
      const x = 50 + (i % 3) * 332, y = 270 + Math.floor(i / 3) * 345, n = Save.chick(i), rare = i >= 9;
      nine(rare ? 'card' : 'panel', x, y, 316, 326);
      if (n) imgC('chick_' + i, x + 158, y + 130, 210); else { ctx.globalAlpha = 0.28; ctx.drawImage(tint('chick_' + i, '#16244a'), x + 53, y + 25, 210, 210); ctx.globalAlpha = 1; }
      text(n ? HU.CHICKS[i].name : '???', x + 158, y + 250, 34, n ? PAL.ink : PAL.slate); text(n ? 'x' + n : rare ? 'golden egg' : 'speckled egg', x + 158, y + 288, 24, PAL.soft);
    }
    button('close', 340, 1690, 400, 120, 'Back', PAL.coral, () => go(albumBack), 48);
  }

  // ------------------------------------------------------------------ snow, gust streaks, particles
  function drawSnow() {
    ctx.fillStyle = '#ffffff';
    for (const s of snow) { ctx.globalAlpha = 0.35 + s.z * 0.45; ctx.beginPath(); ctx.arc(s.x, s.y, 2.5 + s.z * 3.6, 0, 7); ctx.fill(); }
    ctx.globalAlpha = 1;
  }
  function drawFx() {
    if (gustFx) {
      const v = DIRV[gustFx.from], len = Math.hypot(v[0], v[1]), dx = -v[0] / len, dy = -v[1] / len, k = gustFx.t / gustFx.dur, rot = Math.atan2(dy, dx), n = gustFx.howl ? 34 : 20;
      ctx.globalAlpha = Math.sin(Math.min(1, k) * Math.PI) * 0.9;
      for (let i = 0; i < n; i++) { const side = ((i * 97) % n / n - 0.5) * 1150, d = -950 + ((i * 53 % 17) / 17) * 700 + k * 1500; imgR('streak', CX + dx * d - dy * side, CY + dy * d + dx * side, (gustFx.howl ? 330 : 240) + (i % 3) * 70, rot, 20); }
      ctx.globalAlpha = 1;
    }
    for (const p of parts) if (p.t > 0) { const k = p.t / p.life; ctx.globalAlpha = 1 - k; const im = p.img === 'heart' ? IMG.heart : tint(p.img, p.col), s = p.size * (1 - k * 0.5); if (im && im.width) ctx.drawImage(im, p.x - s / 2, p.y - s / 2, s, s); }
    ctx.globalAlpha = 1;
    for (const f of floats) if (f.t > 0) { const k = f.t / 0.95; ctx.globalAlpha = k < 0.7 ? 1 : 1 - (k - 0.7) / 0.3; const s = Math.min(1, f.t / 0.14); text(f.text, f.x, f.y - 70 * Ease.out(k), Math.max(1, f.size * (s < 1 ? s : 1)), f.col, 'center', PAL.ink); }
    ctx.globalAlpha = 1;
  }

  // ------------------------------------------------------------------ main loop
  function update(dt) {
    time += dt;
    const tw = tweens; tweens = []; const keep = [];
    for (const t of tw) { t.t += dt; const k = Math.min(1, t.t / t.dur); t.fn(t.ease(k)); if (k < 1) keep.push(t); }
    tweens = keep.concat(tweens);
    const cur = timers; timers = []; const due = [];
    for (const t of cur) { t.t -= dt; (t.t <= 0 ? due : timers).push(t); }
    due.sort((a, b) => a.t - b.t).forEach(t => t.fn());
    for (const p of parts) { p.t += dt; p.vy += 700 * dt; p.x += p.vx * dt; p.y += p.vy * dt; } parts = parts.filter(p => p.t < p.life);
    floats.forEach(f => { f.t += dt; }); floats = floats.filter(f => f.t < 0.95);
    if (gustFx) { gustFx.t += dt; if (gustFx.t > gustFx.dur) gustFx = null; }
    if (banner) { banner.t += dt; if (banner.t > 1.7) banner = null; }
    shake = Math.max(0, shake - dt * 2.4); groupPulse = Math.max(0, groupPulse - dt * 1.8); eggPop = Math.max(0, eggPop - dt * 3); fade = Math.max(0, fade - dt * 5);
    perkWiggle = perkWiggle.map(w => Math.max(0, w - dt * 1.6)); pen.forEach(q => { q.shake = Math.max(0, q.shake - dt * 2.6); });
    // snow drifts with the coming wind and rushes with a gust
    const g = run && screen === 'play' ? run.gusts[Math.min(run.turn, 11)] : null; let tx = -40, ty = 70;
    if (gustFx) { const v = DIRV[gustFx.from], m = gustFx.howl ? 9 : 6; tx = -v[0] * m; ty = -v[1] * m; } else if (g) { const v = DIRV[g.from]; tx = -v[0] * 0.9; ty = -v[1] * 0.6 + 40; }
    windX += (tx - windX) * Math.min(1, dt * 6); windY += (ty - windY) * Math.min(1, dt * 6);
    for (const s of snow) { s.x += (windX * s.z + Math.sin(time + s.p) * 14) * dt; s.y += windY * s.z * dt; s.x = (s.x + W) % W; s.y = (s.y + H) % H; }
    if (canPlay() && press < 0) { idle += dt; if (idle > 6 && hint < 0) hint = HU.bestMove(run); } else { idle = 0; hint = -1; }
  }
  function render() {
    buttons = []; ctx.setTransform(1, 0, 0, 1, 0, 0); ctx.globalAlpha = 1;
    if (IMG.bg_ice && IMG.bg_ice.width) ctx.drawImage(IMG.bg_ice, 0, 0, W, H); else { ctx.fillStyle = '#c3dcf4'; ctx.fillRect(0, 0, W, H); }
    ctx.save(); if (shake > 0 && !calmMotion) ctx.translate((Math.random() - 0.5) * 34 * shake, (Math.random() - 0.5) * 34 * shake);
    drawSnow();
    if (screen === 'loading') { text('Huddle Up', 540, 860, 96, PAL.ink); ctx.fillStyle = '#fff'; ctx.fillRect(240, 960, 600, 26); ctx.fillStyle = PAL.coral; ctx.fillRect(240, 960, 600 * loaded / NAMES.length, 26); }
    else ({ title: drawTitle, play: drawPlay, perk: drawPerk, over: drawOver, hatch: drawHatch, album: drawAlbum })[screen]();
    if (screen !== 'play') drawFx();
    ctx.restore();
    if (fade > 0) { ctx.globalAlpha = fade * 0.8; ctx.fillStyle = '#eaf4ff'; ctx.fillRect(0, 0, W, H); ctx.globalAlpha = 1; }
  }
  let last = 0, paused = false;
  function frame(now) { if (!paused) { const dt = Math.min(0.05, last ? (now - last) / 1000 : 0.016); last = now; update(dt); render(); } requestAnimationFrame(frame); }
  function fit() { const s = Math.min(innerWidth / W, innerHeight / H); canvas.style.width = Math.floor(W * s) + 'px'; canvas.style.height = Math.floor(H * s) + 'px'; }
  window.addEventListener('resize', fit); fit();

  // Keep a run in progress when a new version of the page is published (the page reloads itself).
  const hot = window.claude && window.claude.hot; let pending = null, ready = false;
  if (hot && hot.snapshot) hot.snapshot(() => run && !run.over && (screen === 'play' || screen === 'perk') ? { v: 1, run, screen: run.turn % 4 === 0 && run.turn > 0 && run.perks.length < run.turn / 4 ? 'perk' : 'play', offers } : { v: 1 });
  function restore(d) {
    if (!d || d.v !== 1 || !d.run) return;
    run = d.run; offers = d.offers && d.offers.length ? d.offers : []; dispScore = run.score; busy = false; syncPens(); setLabel('Who comes in next?');
    if (d.screen === 'perk' && !offers.length) offers = HU.offers(run);
    screen = d.screen;
  }
  if (hot && hot.ready) hot.ready(d => { if (ready) restore(d); else pending = d; });
  const boot = () => { loadImages(() => { ready = true; go('title'); if (pending) restore(pending); }); requestAnimationFrame(frame); };
  (window.FontFace && document.fonts ? new FontFace('HUSans', 'url(assets/fonts/DejaVuSans-Bold.ttf)').load().then(f => document.fonts.add(f)).catch(() => {}) : Promise.resolve()).then(boot);

  // Test hooks (used by the automated play test; harmless in the game)
  window.__hu = { get screen() { return screen; }, get run() { return run; }, get busy() { return busy; }, get buttons() { return buttons; }, get tutorial() { return tutorial; }, get over() { return over; }, get pen() { return pen; },
    CELL, startRun, step(dt, n) { for (let i = 0; i < (n || 1); i++) update(dt); render(); }, pause(v) { paused = v; last = 0; } };
})();
