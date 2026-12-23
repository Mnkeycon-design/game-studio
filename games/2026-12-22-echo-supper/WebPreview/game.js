// ===================================================================================
// Echo Supper - web version: drawing, input, sound and screens on one 1080 x 1920 canvas.
// The rules live in logic.js (ES). Positions match UIBuilder.cs in the Unity project.
// ===================================================================================
(function () {
  const W = 1080, H = 1920, FX = 50, FY = 330, U = 140, FW = 980, FH = 1260;       // the cave: 7 x 9 cells of 140 px
  const PAL = { ink: '#241029', wine: '#3b1538', plum: '#6a2450', clay: '#b5475a', apricot: '#f59b62', cream: '#fff1d6', mint: '#7cf2c8', gold: '#ffcb45', lilac: '#b79bff', soft: '#8a5a6e', dim: '#c9a0a8' };
  const canvas = document.getElementById('game'), ctx = canvas.getContext('2d');
  const calm = !!(window.matchMedia && matchMedia('(prefers-reduced-motion: reduce)').matches);
  const px = x => FX + x * U, py = y => FY + y * U;

  // ------------------------------------------------------------------ save data
  const store = (() => { try { return window.localStorage; } catch (e) { return null; } })();
  const Save = {
    get(k, d) { try { const v = store && store.getItem('es_' + k); return v == null ? d : +v; } catch (e) { return d; } },
    set(k, v) { try { if (store) store.setItem('es_' + k, String(v)); } catch (e) { /* private mode */ } },
  };
  const unlocked = i => Save.get('reach', 0) >= ES.BATS[i].unlock;                    // reach: best night, 8 = finished

  // ------------------------------------------------------------------ assets
  const NAMES = ['bg_cave', 'logo', 'panel', 'panel_dark', 'button', 'card', 'ring', 'badge', 'badge_ring', 'glow', 'particle', 'scale', 'sparkle', 'rays', 'call_pip', 'arrow', 'alert', 'sound_on', 'sound_off', 'lock',
    'head_bat_0', 'head_bat_1', 'head_bat_2', 'head_bat_3', 'head_moth', 'crystal', 'moth_fuzz', 'moth_tail'];
  for (let i = 0; i < 3; i++) NAMES.push('moth_' + i, 'moth_' + i + '_alert');
  for (let i = 0; i < 4; i++) for (const m of ['idle', 'call', 'happy', 'sad']) NAMES.push('bat_' + i + '_' + m);
  for (let i = 0; i < 7; i++) NAMES.push('moon_' + i);
  for (let i = 0; i < 12; i++) NAMES.push('trait_' + i);
  const SOUNDS = ['call', 'munch_1', 'munch_2', 'gold', 'startle', 'climb', 'tail', 'crystal', 'escape', 'click', 'tick', 'card', 'moth_card', 'full', 'win', 'lose', 'unlock', 'music_loop'];
  for (let i = 1; i <= 8; i++) SOUNDS.push('echo_' + i);
  const IMG = {};
  function load(done) {
    let left = NAMES.length + 1; const one = () => { if (--left === 0) done(); };
    NAMES.forEach(n => { const im = new Image(); im.onload = im.onerror = one; im.src = 'assets/' + n + (n === 'bg_cave' ? '.jpg' : '.png'); IMG[n] = im; });
    Promise.all([700, 800].map(w => new FontFace('Baloo ES', 'url(assets/fonts/Baloo2-' + w + '.ttf)', { weight: String(w) }).load().then(f => document.fonts.add(f)).catch(() => {}))).then(one);
  }

  // ------------------------------------------------------------------ audio (WebAudio, starts on the first tap)
  const Snd = {
    ctx: null, buf: {}, mg: null, sg: null, muted: Save.get('mute', 0) === 1,
    init() {
      if (this.ctx) { if (this.ctx.state === 'suspended') this.ctx.resume(); return; }
      const AC = window.AudioContext || window.webkitAudioContext; if (!AC) return;
      this.ctx = new AC();
      this.sg = this.ctx.createGain(); this.sg.connect(this.ctx.destination);
      this.mg = this.ctx.createGain(); this.mg.connect(this.ctx.destination); this.apply();
      SOUNDS.forEach(n => fetch('assets/audio/' + n + '.mp3').then(r => r.arrayBuffer()).then(b => this.ctx.decodeAudioData(b)).then(b => {
        this.buf[n] = b;
        if (n === 'music_loop') { const s = this.ctx.createBufferSource(); s.buffer = b; s.loop = true; s.loopStart = 0.035; s.loopEnd = 0.035 + 64 * 60 / 104; s.connect(this.mg); s.start(0, 0.035); }
      }).catch(() => {}));
    },
    play(n, vol, rate) {
      if (!this.ctx || !this.buf[n]) return;
      const s = this.ctx.createBufferSource(), g = this.ctx.createGain();
      s.buffer = this.buf[n]; s.playbackRate.value = rate || 1; g.gain.value = vol == null ? 1 : vol; s.connect(g); g.connect(this.sg); s.start();
    },
    duck() { if (!this.mg || this.muted) return; const g = this.mg.gain, t = this.ctx.currentTime; g.cancelScheduledValues(t); g.setTargetAtTime(0.13, t, 0.05); g.setTargetAtTime(0.34, t + 1.1, 0.4); },
    apply() { if (this.sg) { this.sg.gain.value = this.muted ? 0 : 1; this.mg.gain.cancelScheduledValues(0); this.mg.gain.value = this.muted ? 0 : 0.34; } },
    toggle() { this.muted = !this.muted; Save.set('mute', this.muted ? 1 : 0); this.apply(); },
  };
  const haptic = ms => { if (!Snd.muted && navigator.vibrate) try { navigator.vibrate(ms); } catch (e) { /* not allowed */ } };

  // ------------------------------------------------------------------ tweens and timers
  const Ease = { out: t => 1 - Math.pow(1 - t, 3), io: t => t < 0.5 ? 4 * t * t * t : 1 - Math.pow(-2 * t + 2, 3) / 2, back: t => 1 + 2.70158 * Math.pow(t - 1, 3) + 1.70158 * Math.pow(t - 1, 2), lin: t => t };
  let tweens = [], timers = [];
  const tween = (dur, fn, ease) => tweens.push({ t: 0, dur, fn, ease: ease || Ease.out });
  const after = (t, fn) => timers.push({ t, fn });

  // ------------------------------------------------------------------ effects
  let parts = [], floats = [], rings = [], shake = 0, flash = 0, stop = 0;
  const dust = []; for (let i = 0; i < 26; i++) dust.push({ x: 60 + Math.random() * 960, y: 360 + Math.random() * 1200, p: Math.random() * 7, z: 0.4 + Math.random() });
  function burst(x, y, n, col, img, speed) {
    for (let i = 0; i < n; i++) { const a = Math.random() * 6.283, v = (speed || 380) * (0.3 + Math.random() * 0.7);
      parts.push({ x, y, vx: Math.cos(a) * v, vy: Math.sin(a) * v - 60, t: 0, life: 0.5 + Math.random() * 0.5, size: 14 + Math.random() * 20, col, img: img || 'scale', r: Math.random() * 6 }); }
  }
  const float = (text, x, y, col, size, delay) => floats.push({ text, x, y, col, size: size || 52, t: -(delay || 0) });
  const ringAt = (x, y, col, size, dur, field) => rings.push({ x, y, col, size: size || 260, t: 0, dur: dur || 0.6, field: field !== false });

  // ------------------------------------------------------------------ state
  let screen = 'loading', time = 0, fade = 0;                       // loading, title, play, draft, over
  let run = null, busy = false, aim = null, preview = null, tutorial = false, paused = false, tip = null, banner = null;
  let show = new Map();                                             // what is drawn for each moth, by id
  let fx = null, mood = 'idle', moodT = 0, batPop = 0, shownFood = 0, shownScore = 0, meterPop = 0, callPop = 0, tally = null;
  let batSel = Math.min(3, Save.get('bat', 0)), offer = null, chosen = -1, over = null, buttons = [], helper = '';
  if (!unlocked(batSel)) batSel = 0;
  const setMood = (m, t) => { mood = m; moodT = t; };
  function go(s) { screen = s; fade = 1; }

  function addShow(m, from) {
    show.set(m.id, { id: m.id, type: m.type, fuzzy: m.fuzzy, tail: m.tail, x: px(m.c + 0.5), y: py(m.r + 0.5) + (from || 0), alert: false, size: 1, gone: 0, spin: 0, ph: (m.id * 1.7) % 6.28 });
  }
  function syncShow() { show = new Map(); run.moths.forEach((m, i) => { addShow(m); const s = show.get(m.id); s.size = 0; after(0.03 * i, () => tween(0.4, k => { s.size = k; }, Ease.back)); }); }

  function startRun(seed) {
    tweens = []; timers = []; parts = []; floats = []; rings = [];
    run = ES.newRun(seed == null ? (Math.random() * 4294967296) >>> 0 : seed, batSel);
    busy = false; aim = null; preview = null; fx = null; tip = null; paused = false; shownFood = 0; shownScore = 0; tally = null; setMood('idle', 0);
    Save.set('bat', batSel); Save.set('runs', Save.get('runs', 0) + 1);
    beginNight(); go('play');
    if (!Save.get('tut', 0)) tutorial = true;
  }
  function beginNight() {
    syncShow(); shownFood = run.food; busy = false;
    if (Save.get('reach', 0) < run.night) Save.set('reach', run.night);
    banner = { title: 'Night ' + run.night, sub: 'Eat ' + run.goal + ' in ' + run.calls + ' calls', t: 0 };
    helper = 'Drag to aim, let go to call';
  }

  // ------------------------------------------------------------------ the call, played back piece by piece
  function sendCall(dx, dy) {
    busy = true; aim = null; preview = null; helper = '';
    const before = new Map(run.moths.map(m => [m.id, m]));
    const res = ES.call(run, dx, dy);
    const speed = 17; let t = 0;                                    // field cells per second
    fx = { legs: res.legs, t: 0, times: [], end: 0, fade: 0 };
    Snd.play('call', 0.8); setMood('call', 0.5); batPop = 1; haptic(12); callPop = 1; ringAt(px(ES.BX), py(ES.BY) + 60, PAL.cream, 180, 0.45);
    res.legs.forEach((l, i) => {
      const t0 = t; fx.times.push(t0);
      for (const h of res.hits) if (h.leg === i) after(t0 + h.t / speed, () => onHit(h, before.get(h.id)));
      t += l.len / speed;
      if (l.hit !== 'end') after(t, () => onBounce(l, i + 1, res.legs[i + 1].mult));
    });
    fx.end = t;
    after(t + 0.25, () => finishCall(res));
  }
  function onBounce(l, n, mult) {
    const x = px(l.x1), y = py(l.y1);
    Snd.play('echo_' + Math.min(8, n), 0.85); if (l.hit === 'rock') Snd.play('crystal', 0.5);
    ringAt(x, y, l.hit === 'rock' ? PAL.lilac : PAL.mint, 300 + n * 60, 0.7); ringAt(x, y, PAL.cream, 160, 0.4);
    float('x' + mult, Math.max(110, Math.min(970, x)), Math.max(470, Math.min(1520, y)), PAL.mint, 54 + Math.min(6, mult) * 8);
    burst(x, y, 6, l.hit === 'rock' ? PAL.lilac : PAL.apricot, 'particle', 260); shake = Math.max(shake, 0.12 + n * 0.05); haptic(6);
  }
  function onHit(h, m) {
    const s = show.get(h.id); if (!s) return;
    if (h.kind === 'startle') { s.alert = true; Snd.play('startle', 0.5, 0.95 + Math.random() * 0.12); s.spin = 1; return; }
    if (h.kind === 'tail') { s.tail = false; Snd.play('tail', 0.7); float('tail!', s.x, s.y - 50, PAL.lilac, 40); burst(s.x, s.y + 40, 6, PAL.lilac); return; }
    show.delete(h.id);
    stop = calm ? 0 : 0.035;
    const gold = m.type === ES.GOLD;
    Snd.play(Math.random() < 0.5 ? 'munch_1' : 'munch_2', 0.7, 0.95 + Math.random() * 0.15); if (gold) Snd.play('gold', 0.7);
    haptic(gold ? 25 : 10);
    burst(s.x, s.y, gold ? 16 : 9, gold ? PAL.gold : m.type ? PAL.apricot : PAL.cream);
    if (gold) burst(s.x, s.y, 5, '#fff', 'sparkle', 260);
    float('+' + (h.food % 1 ? h.food.toFixed(1) : h.food), s.x, s.y - 30, gold ? PAL.gold : PAL.cream, 46 + Math.min(30, h.food));
    // the moth is pulled along the echo into the bat's mouth
    const fly = { type: m.type, x: s.x, y: s.y, size: 1, rot: 0 }, x0 = s.x, y0 = s.y, side = s.x < 540 ? 1 : -1;
    flying.push(fly);
    tween(0.42, k => { const e = k * k; fly.x = x0 + (540 - x0) * e + side * Math.sin(k * 3.14) * 60; fly.y = y0 + (py(ES.BY) + 66 - y0) * e; fly.size = 1 - 0.75 * e; fly.rot = side * k * 5; if (k >= 1) { flying = flying.filter(f => f !== fly); setMood('happy', 0.5); batPop = 0.7; } }, Ease.lin);
  }
  let flying = [];

  function finishCall(res) {
    fx.fade = 0.001;
    const show2 = () => {
      // the tally: food, then any call-wide multiplier
      if (res.total > 0) {
        tally = { base: res.food, times: res.times, total: res.total, t: 0, n: res.caught };
        if (res.times !== 1) after(0.35, () => Snd.play(res.times > 1 ? 'card' : 'moth_card', 0.6));
      } else { float(res.hits.some(h => h.kind === 'startle') ? 'They heard you!' : 'Missed', 540, 900, PAL.cream, 60); setMood('sad', 0.8); }
      const from = shownFood, to = run.food, s0 = shownScore, s1 = run.score - res.bonus, wait = res.total ? 0.35 : 0;
      after(wait, () => {
        let last = 0; meterPop = 1;
        tween(0.5, k => { shownFood = from + (to - from) * k; shownScore = s0 + (s1 - s0) * k; if (k - last > 0.12) { last = k; Snd.play('tick', 0.5, 0.8 + 0.5 * k); } }, Ease.out);
      });
      after(wait + 0.55, () => { if (res.done) nightDone(res); else if (run.over) endRun(); else climbUp(res); });
    };
    after(0.12, show2);
  }
  function climbUp(res) {
    if (res.moves.length) Snd.play('climb', 0.6);
    const jump = new Map(res.moves.map(m => [m.id, m]));
    show.forEach(s => {
      const mv = jump.get(s.id), m = run.moths.find(q => q.id === s.id);
      if (m) { s.tail = m.tail; }
      if (mv) { const y0 = s.y, y1 = py(mv.to + 0.5); s.alert = false; after(Math.random() * 0.08, () => tween(0.36, k => { s.y = y0 + (y1 - y0) * k; }, Ease.back)); }
      const ex = res.escaped.find(q => q.id === s.id);
      if (ex) { const x0 = s.x, y0 = s.y; Snd.play('escape', 0.5); s.alert = false;
        tween(0.7, k => { s.x = x0 + (540 - x0) * k * 0.5; s.y = y0 - 230 * k; s.size = 1 - k; if (k >= 1) show.delete(s.id); }, Ease.io); float('got away', x0, y0 - 20, PAL.dim, 34); }
    });
    res.added.forEach(m => { addShow(m, 170); const s = show.get(m.id), y1 = py(m.r + 0.5); s.size = 0.3; tween(0.45, k => { s.y = y1 + 170 * (1 - k); s.size = 0.3 + 0.7 * k; }, Ease.back); });
    after(0.45, () => { busy = false; helper = run.calls === 1 ? 'Last call tonight' : ''; });
  }
  function nightDone(res) {
    Snd.play('full'); Snd.duck(); setMood('happy', 3); batPop = 1; flash = 0.5; haptic(40); shake = Math.max(shake, 0.3);
    burst(540, 470, 26, PAL.gold, 'sparkle', 620); ringAt(540, 470, PAL.gold, 900, 0.9);
    show.forEach(s => { const x0 = s.x, y0 = s.y, d = s.x < 540 ? -1 : 1; tween(0.8, k => { s.x = x0 + d * 700 * k; s.y = y0 - 200 * k; }, Ease.io); });
    banner = { title: run.won ? 'Full moon!' : 'Belly full!', sub: res.bonus ? '+' + res.bonus + ' for ' + run.calls + (run.calls > 1 ? ' spare calls' : ' spare call') : 'Just in time', t: 0 };
    const s0 = shownScore; if (res.bonus) after(0.5, () => tween(0.6, k => { shownScore = s0 + (run.score - s0) * k; }));
    after(1.75, () => { if (run.won) endRun(); else { offer = ES.offer(run); chosen = -1; go('draft'); Snd.play('card', 0.6); } });
  }
  function takeCard() {
    if (chosen < 0) return;
    Snd.play('card'); after(0.12, () => Snd.play('moth_card', 0.7)); haptic(20);
    ES.pick(run, chosen); beginNight(); go('play');
  }
  function endRun() {
    const old = Save.get('best', 0), reach = Save.get('reach', 0), had = ES.BATS.map((b, i) => unlocked(i));
    if (run.won && reach < 8) Save.set('reach', 8);
    const isBest = run.score > old; if (isBest) Save.set('best', run.score);
    ES.BATS.forEach((b, i) => { if (!had[i] && unlocked(i)) joined.push(i); });
    over = { won: run.won, isBest: isBest && old > 0, best: Math.max(old, run.score), joined, shown: 0 };
    joined = []; busy = false; Snd.play(run.won ? 'win' : 'lose'); Snd.duck(); go('over');
    tween(0.9, k => { over.shown = run.score * k; });
    if (over.joined.length) after(1.1, () => Snd.play('unlock'));
  }
  let joined = [];                                                 // bats unlocked during this run
  const oldBegin = beginNight;
  beginNight = function () { const had = ES.BATS.map((b, i) => unlocked(i)); oldBegin(); ES.BATS.forEach((b, i) => { if (!had[i] && unlocked(i)) joined.push(i); }); };

  // ------------------------------------------------------------------ drawing helpers
  function txt(s, x, y, size, col, align, weight, maxW) {
    ctx.font = (weight || 800) + ' ' + size + 'px "Baloo ES", "Baloo 2", Verdana, sans-serif'; ctx.textAlign = align || 'center'; ctx.textBaseline = 'alphabetic'; ctx.fillStyle = col;
    ctx.fillText(s, x, y + size * 0.31, maxW);
  }
  function outlined(s, x, y, size, col, align, width) {
    ctx.font = '800 ' + size + 'px "Baloo ES", "Baloo 2", Verdana, sans-serif'; ctx.textAlign = align || 'center'; ctx.lineJoin = 'round';
    ctx.strokeStyle = PAL.ink; ctx.lineWidth = width || Math.max(8, size * 0.22); ctx.strokeText(s, x, y + size * 0.31); ctx.fillStyle = col; ctx.fillText(s, x, y + size * 0.31);
  }
  function wrap(s, x, y, size, col, maxW, lh, weight, align) {
    ctx.font = (weight || 700) + ' ' + size + 'px "Baloo ES", "Baloo 2", Verdana, sans-serif'; const words = s.split(' '), lines = ['']; 
    for (const w of words) { const t = lines[lines.length - 1] ? lines[lines.length - 1] + ' ' + w : w; if (ctx.measureText(t).width > maxW && lines[lines.length - 1]) lines.push(w); else lines[lines.length - 1] = t; }
    lines.forEach((l, i) => txt(l, x, y + i * (lh || size * 1.15), size, col, align || 'left', weight || 700)); return lines.length;
  }
  function im(n, cx, cy, w, h, a, rot) { const i = IMG[n]; if (!i || !i.width) return; h = h || w * i.height / i.width; if (a != null) ctx.globalAlpha = Math.max(0, Math.min(1, a));
    if (rot) { ctx.save(); ctx.translate(cx, cy); ctx.rotate(rot); ctx.drawImage(i, -w / 2, -h / 2, w, h); ctx.restore(); } else ctx.drawImage(i, cx - w / 2, cy - h / 2, w, h); ctx.globalAlpha = 1; }
  const tints = {};
  function tint(n, col) { const k = n + col; if (tints[k]) return tints[k]; const i = IMG[n], c = document.createElement('canvas'); c.width = i.width || 1; c.height = i.height || 1; const g = c.getContext('2d');
    if (i.width) { g.drawImage(i, 0, 0); g.globalCompositeOperation = 'multiply'; g.fillStyle = col; g.fillRect(0, 0, c.width, c.height); g.globalCompositeOperation = 'destination-in'; g.drawImage(i, 0, 0); } return tints[k] = c; }
  function timg(n, col, cx, cy, w, h, a, rot) { const c = tint(n, col); ctx.save(); if (a != null) ctx.globalAlpha = Math.max(0, Math.min(1, a)); ctx.translate(cx, cy); if (rot) ctx.rotate(rot); ctx.drawImage(c, -w / 2, -(h || w) / 2, w, h || w); ctx.restore(); }
  function slice(src, x, y, w, h, b) { b = b || 48; const s = src.width, d = Math.min(b, w / 2, h / 2), xs = [0, b, s - b, s], ys = [0, b, src.height - b, src.height], xd = [x, x + d, x + w - d, x + w], yd = [y, y + d, y + h - d, y + h];
    for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) { const dw = xd[i + 1] - xd[i], dh = yd[j + 1] - yd[j]; if (dw > 0 && dh > 0) ctx.drawImage(src, xs[i], ys[j], xs[i + 1] - xs[i], ys[j + 1] - ys[j], xd[i], yd[j], dw + 0.5, dh + 0.5); } }
  let downOn = null;
  function button(id, label, x, y, w, h, col, size, fn, textCol) {
    const p = downOn === id ? 6 : 0; slice(tint('button', col), x, y + p, w, h - p);
    if (label) txt(label, x + w / 2, y + h / 2 - 5 + p, size, textCol || PAL.ink, 'center', 800, w - 50);
    buttons.push({ id, x, y, w, h, fn });
  }
  const area = (id, x, y, w, h, fn) => buttons.push({ id, x, y, w, h, fn });

  // ------------------------------------------------------------------ the cave
  function drawMoth(s, still) {
    const t = time * (s.alert ? 26 : 9) + s.ph, flap = still ? 1 : 0.86 + 0.14 * Math.sin(t), bob = still ? 0 : Math.sin(time * 2.1 + s.ph) * 5, k = s.size * [0.62, 0.70, 0.72][s.type];
    ctx.save(); ctx.translate(s.x, s.y + bob); ctx.rotate((s.rot || 0) + Math.sin(time * 1.4 + s.ph) * 0.07 + (s.alert ? Math.sin(time * 40) * 0.06 : 0));
    ctx.fillStyle = 'rgba(29,10,32,.28)'; ctx.beginPath(); ctx.ellipse(6, 20, 54 * k * 1.4, 34 * k * 1.4, 0, 0, 7); ctx.fill();
    ctx.scale(k * flap, k);
    if (s.tail) ctx.drawImage(IMG.moth_tail, -120, -100, 240, 260);
    ctx.drawImage(IMG['moth_' + s.type + (s.alert ? '_alert' : '')], -120, -100, 240, 200);
    if (s.fuzzy) ctx.drawImage(IMG.moth_fuzz, -120, -100, 240, 200);
    ctx.restore();
    if (s.alert) im('alert', s.x + 50, s.y - 52 + Math.sin(time * 12) * 4, 32, 40);
  }
  function drawBat() {
    const full = run ? Math.min(1, shownFood / Math.max(1, run.goal)) : 0, breathe = Math.sin(time * 2.4) * 0.012, sx = 1 + full * 0.16 + batPop * 0.10, sy = 1 + breathe - batPop * 0.06;
    let lean = Math.sin(time * 0.9) * 0.025; if (aim) lean = Math.max(-0.22, Math.min(0.22, -aim.dx / Math.max(1, Math.abs(aim.dy) + Math.abs(aim.dx)) * 0.3));
    const m = aim ? 'idle' : mood, w = 172, h = 183;
    ctx.save(); ctx.translate(540, FY - 8); ctx.rotate(lean); ctx.scale(sx, sy); ctx.drawImage(IMG['bat_' + (run ? run.bat : batSel) + '_' + m], -w / 2, 0, w, h); ctx.restore();
  }
  function rounded(x, y, w, h, r) { ctx.beginPath(); ctx.moveTo(x + r, y); ctx.arcTo(x + w, y, x + w, y + h, r); ctx.arcTo(x + w, y + h, x, y + h, r); ctx.arcTo(x, y + h, x, y, r); ctx.arcTo(x, y, x + w, y, r); ctx.closePath(); }

  function drawAim() {
    const p = preview, vis = ES.sight(run); let caught = 0, food = 0, scared = 0;
    ctx.lineCap = 'round';
    p.legs.forEach((l, i) => {
      if (i > vis + 1) return; const stub = i === vis + 1, k = stub ? Math.min(1, 0.9 / Math.max(0.01, l.len)) : 1;
      const x0 = px(l.x0), y0 = py(l.y0) + (i === 0 ? 56 : 0), x1 = px(l.x0 + (l.x1 - l.x0) * k), y1 = py(l.y0 + (l.y1 - l.y0) * k);
      ctx.setLineDash(i === 0 ? [4, 26] : [22, 20]); ctx.lineDashOffset = -time * 90; ctx.lineWidth = i === 0 ? 10 : 12;
      if (stub) { const g = ctx.createLinearGradient(x0, y0, x1, y1); g.addColorStop(0, 'rgba(124,242,200,.7)'); g.addColorStop(1, 'rgba(124,242,200,0)'); ctx.strokeStyle = g; } else ctx.strokeStyle = i === 0 ? 'rgba(255,241,214,.75)' : PAL.mint;
      ctx.beginPath(); ctx.moveTo(x0, y0); ctx.lineTo(x1, y1); ctx.stroke(); ctx.setLineDash([]);
    });
    // the multiplier at each bounce, on top of the lines and kept inside the cave
    p.legs.forEach((l, i) => { if (i > vis || i >= p.legs.length - 1) return; const x = Math.max(FX + 42, Math.min(FX + FW - 42, px(l.x1))), y = Math.max(FY + 42, Math.min(FY + FH - 42, py(l.y1)));
      ctx.fillStyle = PAL.ink; ctx.beginPath(); ctx.arc(x, y, 34, 0, 7); ctx.fill(); ctx.lineWidth = 5; ctx.strokeStyle = PAL.mint; ctx.stroke(); txt('x' + p.legs[i + 1].mult, x, y, 36, PAL.mint); });
    p.hits.forEach(h => { const s = show.get(h.id); if (!s) return; if (h.kind === 'startle') { scared++; im('alert', s.x + 46, s.y - 48, 38, 48); return; } if (h.leg > vis) return;
      timg('ring', h.kind === 'tail' ? PAL.lilac : PAL.mint, s.x, s.y, 132 + Math.sin(time * 8) * 6); if (h.kind === 'catch') { caught++; food += h.food; outlined('+' + h.food, s.x, s.y + (s.y > 1480 ? -74 : 58), 34, PAL.mint, 'center', 9); } });
    helper = caught ? 'You can hear ' + caught + (caught > 1 ? ' moths' : ' moth') + ', worth ' + food : scared ? 'Straight at them? They\'ll hear it' : 'Bounce it off a wall first';
  }
  function drawCall() {
    const sp = 17, head = fx.t; ctx.lineCap = 'round'; const al = fx.fade ? Math.max(0, 1 - fx.fade / 0.5) : 1;
    fx.legs.forEach((l, i) => {
      const t0 = fx.times[i]; if (head < t0) return; const k = Math.min(1, (head - t0) * sp / Math.max(0.001, l.len));
      const x0 = px(l.x0), y0 = py(l.y0), x1 = px(l.x0 + (l.x1 - l.x0) * k), y1 = py(l.y0 + (l.y1 - l.y0) * k), col = i === 0 ? '255,241,214' : '124,242,200';
      const wd = i === 0 ? 10 : 14 + Math.min(6, l.mult) * 3;
      ctx.strokeStyle = 'rgba(' + col + ',' + 0.22 * al + ')'; ctx.lineWidth = wd * 2.4; ctx.beginPath(); ctx.moveTo(x0, y0); ctx.lineTo(x1, y1); ctx.stroke();
      ctx.strokeStyle = 'rgba(' + col + ',' + 0.9 * al + ')'; ctx.lineWidth = wd * 0.6; ctx.beginPath(); ctx.moveTo(x0, y0); ctx.lineTo(x1, y1); ctx.stroke();
      if (k < 1 && !fx.fade) { // the wave front: three arcs facing the way it travels
        const a = Math.atan2(l.y1 - l.y0, l.x1 - l.x0); ctx.strokeStyle = 'rgb(' + col + ')';
        for (let q = 0; q < 3; q++) { ctx.globalAlpha = 1 - q * 0.3; ctx.lineWidth = 11 - q * 3; ctx.beginPath(); ctx.arc(x1 - Math.cos(a) * (40 + q * 26), y1 - Math.sin(a) * (40 + q * 26), 52, a - 0.75, a + 0.75); ctx.stroke(); } ctx.globalAlpha = 1; }
    });
  }

  function drawField() {
    im('glow', 540, 480, 620 + Math.sin(time * 0.8) * 20, 560, 0.28);
    im('moon_' + (run ? run.night - 1 : 6), 540, 520, 250, 250);
    ctx.save(); rounded(FX, FY, FW, FH, 26); ctx.clip();
    for (const d of dust) { d.y -= (0.12 + d.z * 0.16); d.x += Math.sin(time * 0.5 + d.p) * 0.25; if (d.y < FY) d.y = FY + FH; ctx.globalAlpha = 0.14 + 0.16 * Math.sin(time + d.p); ctx.fillStyle = PAL.cream; ctx.beginPath(); ctx.arc(d.x, d.y, 2 + d.z * 3, 0, 7); ctx.fill(); } ctx.globalAlpha = 1;
    rings.forEach(r => { if (!r.field) return; const k = r.t / r.dur; timg('ring', r.col, r.x, r.y, 40 + r.size * Ease.out(k), 0, (1 - k) * 0.9); });
    ctx.restore();
    run.rocks.forEach(k => { const x = px(k.c + 0.5), y = py(k.r + 0.5); ctx.fillStyle = 'rgba(29,10,32,.35)'; ctx.beginPath(); ctx.ellipse(x + 6, y + 14, 62, 58, 0, 0, 7); ctx.fill(); im('crystal', x, y, 146, 146); });
    if (fx) drawCall();
    show.forEach(s => drawMoth(s));
    if (aim && preview) drawAim();
    drawBat();
    flying.forEach(f => drawMoth({ type: f.type, x: f.x, y: f.y, size: f.size, rot: f.rot, ph: 0 }, true));
  }

  function drawHud() {
    outlined('Night ' + run.night, 50, 72, 62, PAL.cream, 'left', 10); txt('of ' + ES.NIGHTS, 50 + ctx.measureText('Night ' + run.night).width + 18, 80, 36, PAL.dim, 'left', 700);
    txt(Math.round(shownScore).toLocaleString('en-US'), 790, 72, 56, PAL.gold, 'right'); 
    iconBtn('pause', null, 868, 72, () => { if (!busy) { paused = true; Snd.play('click'); } }); iconBtn('mute', Snd.muted ? 'sound_off' : 'sound_on', 980, 72, () => { Snd.toggle(); Snd.play('click'); });
    // the belly meter
    const x = 50, y = 146, w = 980, h = 80, k = Math.min(1, shownFood / run.goal), pop = meterPop * 6;
    ctx.fillStyle = '#16081a'; rounded(x, y - pop, w, h + pop * 2, 40); ctx.fill();
    if (k > 0.005) { ctx.save(); rounded(x + 8, y + 8 - pop, w - 16, h - 16 + pop * 2, 32); ctx.clip(); const g = ctx.createLinearGradient(x, 0, x + w, 0); g.addColorStop(0, PAL.clay); g.addColorStop(0.7, PAL.apricot); g.addColorStop(1, PAL.gold); ctx.fillStyle = g; ctx.fillRect(x + 8, y, (w - 16) * k, h + 20); ctx.fillStyle = 'rgba(255,255,255,.22)'; ctx.fillRect(x + 8, y + 14, (w - 16) * k, 13); ctx.restore(); }
    im('head_bat_' + run.bat, x + 52, y + h / 2 - 4, 112, 112);
    outlined(Math.floor(shownFood + 0.01) + ' / ' + run.goal, 560, y + h / 2, 50, PAL.cream, 'center', 11);
    txt('food', x + w - 34, y + h / 2, 32, PAL.cream, 'right', 700);
    // calls left
    const n = Math.max(run.calls + run.callsMade, 1); txt('Calls', 50, 276, 36, PAL.dim, 'left', 700);
    for (let i = 0; i < n; i++) { const on = i < run.calls, s = on && i === run.calls - 1 ? 1 + 0.08 * Math.sin(time * 4) : 1; timg('call_pip', on ? PAL.mint : PAL.plum, 180 + i * 68, 276, 56 * s, 56 * s, on ? 1 : 0.55); }
    if (callPop > 0) ringAtHud(180 + run.calls * 68, 276);
    const b = ES.maxBounces(run); txt(b + ' bounces', 1030, 276, 36, PAL.dim, 'right', 700);
  }
  function ringAtHud(x, y) { timg('ring', PAL.mint, x, y, 60 + (1 - callPop) * 90, 0, callPop); }
  function iconBtn(id, img, x, y, fn) { const p = downOn === id ? 4 : 0; timg('badge', PAL.plum, x, y + p, 92); if (img) im(img, x, y + p, 54, 54); else { ctx.fillStyle = '#fff'; ctx.fillRect(x - 15, y - 17 + p, 11, 34); ctx.fillRect(x + 4, y - 17 + p, 11, 34); } area(id, x - 50, y - 50, 100, 100, fn); }

  function drawBottom() {
    if (helper) txt(helper, 540, 1642, 38, aim ? PAL.mint : PAL.cream, 'center', 700, 960);
    [[50, run.mine, 'head_bat_' + run.bat, ES.BATS[run.bat].name, PAL.mint, 0], [550, run.theirs, 'head_moth', 'Moths', PAL.gold, 1]].forEach(([x, list, head, name, col, side]) => {
      slice(IMG.panel_dark, x, 1692, 480, 190); im(head, x + 54, 1734, 74, 74); txt(name, x + 98, 1734, 38, col, 'left');
      for (let i = 0; i < 6; i++) { const cx = x + 56 + i * 73.5, cy = 1820; if (i < list.length) { timg('badge', '#542347', cx, cy, 70); im('trait_' + list[i], cx, cy, 56, 56); timg('badge_ring', col, cx, cy, 72); const id = list[i]; area('trait' + side + i, cx - 36, cy - 50, 72, 100, () => { tip = { id, side }; Snd.play('click'); }); } else timg('badge', '#4a1f43', cx, cy, 26); }
    });
  }

  // ------------------------------------------------------------------ screens
  function dim(a) { ctx.fillStyle = 'rgba(28,10,32,' + a + ')'; ctx.fillRect(0, 0, W, H); }
  function drawTitle() {
    dim(0.12); im('logo', 540, 300, 900, 468);
    outlined('Bounce your call. Catch your supper.', 540, 566, 46, PAL.cream, 'center', 12);
    const b = ES.BATS[batSel], ok = unlocked(batSel);
    im('rays', 540, 850, 900, 900, 0.16, time * 0.06); im('glow', 540, 850, 700, 700, 0.35);
    ctx.save(); ctx.translate(540, 650); ctx.rotate(Math.sin(time * 1.1) * 0.05); const w = 440, h = 467.5; ctx.drawImage(ok ? IMG['bat_' + batSel + '_' + (time % 5 > 4.2 ? 'call' : time % 5 > 3.4 ? 'happy' : 'idle')] : tint('bat_' + batSel + '_idle', '#2b1431'), -w / 2, 0, w, h); ctx.restore();
    if (!ok) im('lock', 540, 1010, 90, 90);
    [[0, 610, 760], [1, 210, 1050], [2, 890, 700], [0, 880, 1090]].forEach((m, i) => { if (i) drawMoth({ type: m[0], x: m[1] + Math.sin(time * 0.7 + i * 2) * 30, y: m[2] + Math.cos(time * 0.9 + i) * 24, size: 1.25, ph: i, rot: 0 }); });
    const turn = d => () => { batSel = (batSel + d + 4) % 4; Snd.play('tick', 0.9); };
    timg('badge', PAL.plum, 110, 890, 116); im('arrow', 104, 890, 66, 66); area('prev', 40, 820, 140, 140, turn(-1));
    timg('badge', PAL.plum, 970, 890, 116); im('arrow', 976, 890, 66, 66, 1, Math.PI); area('next', 900, 820, 140, 140, turn(1));
    slice(IMG.panel, 190, 1160, 700, 190); txt(ok ? b.name : '???', 540, 1212, 62, PAL.ink); txt(ok ? b.kind + ': ' + b.desc : b.how + ' to meet this bat', 540, 1284, 34, PAL.soft, 'center', 700, 640);
    button('play', ok ? 'Play' : 'Locked', 210, 1400, 660, 170, ok ? PAL.apricot : PAL.soft, 80, () => { if (ok) { Snd.play('click'); startRun(); } else Snd.play('tail', 0.5); });
    button('how', 'How to play', 210, 1600, 420, 116, PAL.cream, 42, () => { tutorial = true; Snd.play('click'); });
    button('sound', '', 660, 1600, 210, 116, PAL.cream, 42, () => { Snd.toggle(); Snd.play('click'); }); ctx.drawImage(tint(Snd.muted ? 'sound_off' : 'sound_on', PAL.ink), 765 - 34, 1650 - 34, 68, 68);
    const best = Save.get('best', 0); if (best) txt('Best score ' + best.toLocaleString('en-US'), 540, 1778, 44, PAL.cream, 'center', 700);
  }
  function drawTutorial() {
    dim(0.72); buttons = []; slice(IMG.panel, 70, 330, 940, 1230); txt('How to catch supper', 540, 412, 66, PAL.ink);
    // a small worked example: direct call startles, the echo catches
    ctx.save(); rounded(120, 480, 840, 440, 26); ctx.fillStyle = '#5b204a'; ctx.fill(); ctx.lineWidth = 8; ctx.strokeStyle = '#c65a66'; ctx.stroke();
    const P = [[540, 560], [956, 760], [240, 916 - 0]], q = [[540, 560], [956, 720], [420, 916], [180, 828]]; const cyc = (time % 3.2) / 2.2;
    ctx.lineCap = 'round'; for (let i = 0; i < 3; i++) { const k = Math.max(0, Math.min(1, cyc * 3 - i)); if (k <= 0) continue; ctx.setLineDash(i ? [] : [4, 24]); ctx.lineWidth = i ? 12 : 10; ctx.strokeStyle = i ? PAL.mint : PAL.cream; ctx.beginPath(); ctx.moveTo(q[i][0], q[i][1]); ctx.lineTo(q[i][0] + (q[i + 1][0] - q[i][0]) * k, q[i][1] + (q[i + 1][1] - q[i][1]) * k); ctx.stroke(); } ctx.setLineDash([]);
    ctx.drawImage(IMG.bat_0_call, 480, 484, 120, 127.5); ctx.restore();
    drawMoth({ type: 0, x: 752, y: 640, size: 1, ph: 1, alert: cyc > 0.17 }); if (cyc < 0.5) drawMoth({ type: 1, x: 690, y: 816, size: 1, ph: 2 }); else outlined('+4', 690, 816, 60, PAL.mint);
    if (cyc > 0.33) { ctx.fillStyle = PAL.ink; ctx.beginPath(); ctx.arc(930, 720, 34, 0, 7); ctx.fill(); txt('x1', 930, 720, 36, PAL.mint); } if (cyc > 0.67) { ctx.fillStyle = PAL.ink; ctx.beginPath(); ctx.arc(420, 890, 34, 0, 7); ctx.fill(); txt('x2', 420, 890, 36, PAL.mint); }
    [['Drag to aim, let go to call.', PAL.apricot], ['A direct call only startles moths. It has to bounce first.', PAL.clay], ['Each bounce is worth more: x1, x2, x3.', PAL.mint], ['Fill the belly before your calls run out.', PAL.gold]].forEach(([s, c], i) => {
      const y = 988 + i * 104; timg('badge', c, 160, y, 62); txt(String(i + 1), 160, y, 38, PAL.ink); wrap(s, 220, y - (s.length > 46 ? 21 : 0), 39, PAL.ink, 730, 43); });
    button('got', 'Got it', 310, 1400, 460, 122, PAL.apricot, 56, () => { tutorial = false; Save.set('tut', 1); Snd.play('click'); });
  }
  function drawDraft() {
    dim(0.91); outlined('Night ' + run.night + ' done', 540, 150, 84, PAL.cream); txt('Take one card. The moths get the other.', 540, 246, 46, PAL.gold, 'center', 700);
    offer.forEach((id, k) => {
      const y = 330 + k * 600, sel = chosen === k, other = chosen >= 0 && !sel, t = ES.TRAITS[id];
      if (sel) { ctx.save(); ctx.shadowColor = PAL.mint; ctx.shadowBlur = 40; ctx.fillStyle = PAL.mint; rounded(76, y - 10, 928, 566, 50); ctx.fill(); ctx.restore(); }
      if (other) { ctx.fillStyle = PAL.gold; rounded(80, y - 4, 920, 552, 48); ctx.fill(); }
      slice(IMG.card, 88, y, 904, 548); timg('badge', '#6a2f5c', 210, y + 118, 190); im('trait_' + id, 210, y + 118, 150, 150); txt(t.name, 330, y + 118, 74, PAL.cream, 'left', 800, 620);
      [['head_bat_' + run.bat, 'You', t.bat, PAL.mint, !other], ['head_moth', 'Moths', t.moth, PAL.gold, !sel]].forEach(([head, who, s, col, lit], r) => {
        const ry = y + 222 + r * 152; ctx.globalAlpha = lit ? 1 : 0.28; ctx.fillStyle = lit && chosen >= 0 ? 'rgba(255,241,214,.16)' : 'rgba(22,8,26,.45)'; rounded(120, ry, 840, 138, 30); ctx.fill(); ctx.drawImage(IMG[head], 134, ry + 14, 110, 110);
        txt(who, 262, ry + 34, 34, col, 'left'); wrap(s, 262, ry + 72, 36, PAL.cream, 680, 38); ctx.globalAlpha = 1; });
      area('card' + k, 88, y, 904, 548, () => { chosen = k; Snd.play(k ? 'echo_2' : 'echo_1', 0.6); haptic(8); });
    });
    if (chosen < 0) txt('Tap a card to compare', 540, 1640, 42, PAL.dim, 'center', 700);
    else button('take', 'Take ' + ES.TRAITS[offer[chosen]].name, 160, 1570, 760, 158, PAL.mint, 60, takeCard);
    txt('Next goal: ' + nextGoal(), 540, 1800, 40, PAL.cream, 'center', 700);
  }
  function nextGoal() { const t = { bat: run.bat, night: run.night + 1, theirs: run.theirs.concat(chosen >= 0 ? [offer[1 - chosen]] : []) }; return Math.ceil(ES.GOALS[t.night - 1] * ES.BATS[t.bat].goal * (t.theirs.indexOf(ES.T.CHEEKS) >= 0 ? 1.1 : 1) - 1e-9) + ' food'; }
  function drawOver() {
    dim(0.86); slice(IMG.panel, 90, 270, 900, 1130);
    timg('badge', over.won ? PAL.apricot : PAL.dim, 540, 640, 400); ctx.drawImage(IMG['bat_' + run.bat + '_' + (over.won ? 'happy' : 'sad')], 540 - 160, 460 + Math.sin(time * 2) * 5, 320, 340);
    txt(over.won ? 'Seven full bellies!' : 'Still hungry', 540, 372, 78, PAL.ink); 
    txt(over.won ? 'You fed ' + ES.BATS[run.bat].name + ' all the way to full moon' : 'Night ' + run.night + ' needed ' + Math.max(1, Math.ceil(run.goal - run.food)) + ' more food', 540, 884, 42, PAL.soft, 'center', 700, 820);
    txt(Math.round(over.shown).toLocaleString('en-US'), 540, 990, 132, PAL.ink); if (over.isBest) { ctx.save(); ctx.translate(850, 940); ctx.rotate(-0.14); slice(tint('button', PAL.gold), -120, -42, 240, 84, 44); txt('New best!', 0, -4, 40, PAL.ink); ctx.restore(); }
    txt('Best ' + over.best.toLocaleString('en-US'), 540, 1092, 38, PAL.soft, 'center', 700);
    txt(run.eaten + ' moths eaten, best call ' + run.bestCall, 540, 1146, 38, PAL.soft, 'center', 700);
    button('again', over.won ? 'Play again' : 'Try again', 210, 1204, 660, 150, PAL.apricot, 64, () => { Snd.play('click'); startRun(); });
    if (over.joined.length) { const j = over.joined, last = ES.BATS[j[j.length - 1]], names = j.map(i => ES.BATS[i].name); slice(IMG.card, 150, 1440, 780, 170); ctx.drawImage(IMG['bat_' + j[j.length - 1] + '_happy'], 180, 1448, 140, 149);
      txt(names.length > 1 ? names.slice(0, -1).join(', ') + ' and ' + names[names.length - 1] + ' join you!' : names[0] + ' joins you!', 350, 1494, 50, PAL.gold, 'left', 800, 550); txt(names.length > 1 ? 'Pick a bat on the menu' : last.desc, 350, 1552, 34, PAL.cream, 'left', 700, 550); }
    button('menu', 'Menu', 340, 1660, 400, 120, PAL.cream, 48, () => { Snd.play('click'); run = null; go('title'); });
  }
  function drawPause() { dim(0.72); buttons = []; slice(IMG.panel, 170, 560, 740, 760); txt('Paused', 540, 660, 80, PAL.ink);
    button('cont', 'Continue', 250, 760, 580, 140, PAL.apricot, 58, () => { paused = false; Snd.play('click'); }); button('rest', 'Start over', 250, 930, 580, 130, '#ffd9b0', 50, () => { Snd.play('click'); startRun(); }); button('quit', 'Menu', 250, 1090, 580, 130, '#ffd9b0', 50, () => { paused = false; Snd.play('click'); run = null; tweens = []; timers = []; flying = []; go('title'); }); }
  function drawTip() { dim(0.45); buttons = []; area('tip', 0, 0, W, H, () => { tip = null; }); const t = ES.TRAITS[tip.id]; slice(IMG.panel, 110, 1330, 860, 320); im('trait_' + tip.id, 230, 1478, 170, 170); timg('badge_ring', tip.side ? PAL.clay : '#38b98f', 230, 1478, 214); txt(t.name, 365, 1410, 56, PAL.ink, 'left'); wrap(tip.side ? t.moth : t.bat, 365, 1482, 40, PAL.soft, 570, 46); }
  function drawBanner() { const b = banner, a = b.t < 0.25 ? Ease.back(b.t / 0.25) : b.t > 1.35 ? 1 - (b.t - 1.35) / 0.25 : 1; if (a <= 0) return; ctx.save(); ctx.translate(540, 940); ctx.scale(a, a); slice(IMG.panel_dark, -390, -140, 780, 280); outlined(b.title, 0, -42, 104, PAL.cream); txt(b.sub, 0, 62, 48, PAL.gold, 'center', 700, 720); ctx.restore(); }
  function drawTally() { const t = tally, a = t.t < 0.2 ? Ease.back(t.t / 0.2) : t.t > 1.0 ? 1 - (t.t - 1.0) / 0.2 : 1; if (a <= 0) return; ctx.save(); ctx.translate(540, 1000); ctx.scale(a, a); const big = t.total >= 60;
    const s = t.times !== 1 && t.t < 0.45 ? (t.base % 1 ? t.base.toFixed(1) : t.base) + ' x' + t.times : '+' + t.total; outlined(s, 0, 0, Math.min(190, 110 + t.total * 0.7), t.times < 1 ? PAL.dim : big ? PAL.gold : PAL.cream, 'center', 30); if (t.n >= 3) outlined(t.n + ' in one call', 0, 110, 50, PAL.mint, 'center', 12); ctx.restore(); }

  // ------------------------------------------------------------------ frame
  function step(dt) {
    time += dt; fade = Math.max(0, fade - dt * 5); shake = Math.max(0, shake - dt * 2.2); flash = Math.max(0, flash - dt * 2.5); batPop = Math.max(0, batPop - dt * 5); meterPop = Math.max(0, meterPop - dt * 4); callPop = Math.max(0, callPop - dt * 3);
    if (moodT > 0) { moodT -= dt; if (moodT <= 0) mood = 'idle'; }
    if (stop > 0) { stop -= dt; return; }
    if (paused) return;
    if (fx) { fx.t += dt; if (fx.fade) { fx.fade += dt; if (fx.fade > 0.5) fx = null; } }
    for (const t of tweens) { t.t += dt; const k = Math.min(1, t.t / t.dur); t.fn(k >= 1 ? 1 : t.ease(k)); } tweens = tweens.filter(t => t.t < t.dur);
    const due = []; timers = timers.filter(t => { t.t -= dt; if (t.t <= 0) { due.push(t); return false; } return true; }); due.sort((a, b) => a.t - b.t).forEach(t => t.fn());
    parts.forEach(p => { p.t += dt; p.vy += 520 * dt; p.vx *= 1 - 1.4 * dt; p.x += p.vx * dt; p.y += p.vy * dt; }); parts = parts.filter(p => p.t < p.life);
    floats.forEach(f => { f.t += dt; }); floats = floats.filter(f => f.t < 0.95); rings.forEach(r => { r.t += dt; }); rings = rings.filter(r => r.t < r.dur);
    if (banner) { banner.t += dt; if (banner.t > 1.6) banner = null; } if (tally) { tally.t += dt; if (tally.t > 1.2) tally = null; }
  }
  function draw() {
    buttons = []; ctx.setTransform(1, 0, 0, 1, 0, 0); const sh = calm ? 0 : shake * 16; if (sh > 0) ctx.translate((Math.random() - 0.5) * sh * 2, (Math.random() - 0.5) * sh * 2);
    ctx.fillStyle = PAL.ink; ctx.fillRect(-40, -40, W + 80, H + 80); ctx.drawImage(IMG.bg_cave, 0, 0, W, H);
    if (screen === 'title') drawTitle();
    else if (run) {
      drawField(); drawHud(); drawBottom();
      parts.forEach(p => { const k = p.t / p.life; timg(p.img, p.col, p.x, p.y, p.size * (1 - k * 0.5), 0, 1 - k, p.r + p.t * 5); });
      floats.forEach(f => { if (f.t < 0) return; const k = f.t / 0.95, s = Math.min(1, k / 0.15); ctx.globalAlpha = k < 0.7 ? 1 : 1 - (k - 0.7) / 0.3; outlined(f.text, f.x, f.y - 70 * Ease.out(k), f.size * s + 1, f.col); ctx.globalAlpha = 1; });
      if (tally) drawTally(); if (banner && screen === 'play') drawBanner();
      if (flash > 0) { ctx.fillStyle = 'rgba(255,203,69,' + flash * 0.5 + ')'; ctx.fillRect(0, 0, W, H); }
      if (screen !== 'play') buttons = [];
      if (screen === 'draft') drawDraft(); if (screen === 'over') drawOver();
      if (paused) drawPause(); if (tip) drawTip();
    }
    if (tutorial) drawTutorial();
    if (fade > 0) { ctx.fillStyle = 'rgba(36,16,41,' + fade + ')'; ctx.fillRect(0, 0, W, H); }
  }
  let last = 0;
  function frame(now) { const dt = Math.min(0.05, (now - last) / 1000 || 0); last = now; step(dt); draw(); requestAnimationFrame(frame); }
  function fit() { const s = Math.min(window.innerWidth / W, window.innerHeight / H); canvas.style.width = Math.floor(W * s) + 'px'; canvas.style.height = Math.floor(H * s) + 'px'; }

  // ------------------------------------------------------------------ input
  const at = e => { const r = canvas.getBoundingClientRect(); return { x: (e.clientX - r.left) * W / r.width, y: (e.clientY - r.top) * H / r.height }; };
  const hit = p => { for (let i = buttons.length - 1; i >= 0; i--) { const b = buttons[i]; if (p.x >= b.x && p.x <= b.x + b.w && p.y >= b.y && p.y <= b.y + b.h) return b; } return null; };
  const canAim = () => screen === 'play' && run && !run.over && !busy && !tutorial && !paused && !tip;
  function setAim(p) {
    if (p.y < FY - 10) { aim = null; preview = null; helper = 'Let go up here to cancel'; return; }
    let dx = (p.x - px(ES.BX)) / U, dy = (p.y - py(ES.BY)) / U; dy = Math.max(dy, 0.12 * Math.abs(dx), 0.05);
    aim = { dx, dy }; preview = ES.trace(run, dx, dy);
  }
  let aiming = false;
  canvas.addEventListener('pointerdown', e => {
    e.preventDefault(); Snd.init(); const p = at(e), b = hit(p); downOn = null; aiming = false;
    if (b) { downOn = b.id; try { canvas.setPointerCapture(e.pointerId); } catch (x) { /* synthetic */ } return; }
    if (canAim() && p.y > FY && p.y < 1690) { aiming = true; banner = null; try { canvas.setPointerCapture(e.pointerId); } catch (x) { /* synthetic */ } setAim(p); }
  });
  canvas.addEventListener('pointermove', e => { if (aiming) setAim(at(e)); });
  canvas.addEventListener('pointerup', e => {
    if (aiming) { aiming = false; const a = aim; aim = null; preview = null; if (a && canAim()) sendCall(a.dx, a.dy); else helper = 'Drag to aim, let go to call'; return; }
    const b = hit(at(e)); const d = downOn; downOn = null; if (b && b.id === d) b.fn();
  });
  canvas.addEventListener('pointercancel', () => { aiming = false; aim = null; preview = null; downOn = null; });
  window.addEventListener('resize', fit);
  document.addEventListener('visibilitychange', () => { if (Snd.ctx) document.hidden ? Snd.ctx.suspend() : Snd.ctx.resume(); });

  fit();
  load(() => { screen = 'title'; fade = 1; requestAnimationFrame(frame); });
  window.__es = { get run() { return run; }, get screen() { return screen; }, get busy() { return busy; }, get buttons() { return buttons.map(b => ({ id: b.id, x: b.x + b.w / 2, y: b.y + b.h / 2 })); }, get tutorial() { return tutorial; }, get floats() { return floats.filter(f => f.t > 0.05).length; }, skip(sec) { for (let i = 0; i < sec * 60; i++) step(1 / 60); } };
})();
