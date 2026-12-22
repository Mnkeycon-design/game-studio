// ===================================================================================
// Echo Supper - the rules, with no drawing code. Rules.cs in the Unity project is the
// same thing line for line, so a run from one seed plays out identically in both.
// Field units: 7 wide, 9 tall, y down. The bat hangs at the top, moths climb from the floor.
// ===================================================================================
(function (root) {
  const W = 7, H = 9, NIGHTS = 7, BX = 3.5, BY = 0.5, REACH = 0.40, ROCK = 0.42, TOP = 1;
  const SMALL = 0, PLUMP = 1, GOLD = 2, FOOD = [2, 4, 8];
  const GOALS = [40, 80, 115, 145, 175, 210, 250];
  // Every card has two sides. You take one card for the bat; the moths get the other one.
  const T = { VOICE: 0, EARS: 1, FUR: 2, WINGS: 3, SIZE: 4, TAIL: 5, CRYSTAL: 6, SWEET: 7, EYES: 8, CHEEKS: 9, SWARM: 10, EARLY: 11 };
  const TRAITS = [
    { name: 'Loud Voice', bat: 'Your call bounces 1 more time', moth: 'They jam your call: 1 less bounce' },
    { name: 'Big Ears', bat: 'The aim line shows 2 more echoes', moth: 'A startled moth warns the ones beside it' },
    { name: 'Soft Fur', bat: 'A direct call no longer startles moths', moth: 'Fuzzy moths appear. Each one eats a bounce' },
    { name: 'Quick Wings', bat: '1 more call every night', moth: 'They climb 2 rows after every third call' },
    { name: 'Growth Spurt', bat: 'You catch moths from 30% further away', moth: 'Slim moths: your reach is 20% smaller' },
    { name: 'Long Tail', bat: 'A bounce off the floor counts twice', moth: 'Decoy tails: some moths need two catches' },
    { name: 'Crystal Friend', bat: 'A bounce off a crystal counts 3 times', moth: 'Moths beside a crystal are worth half' },
    { name: 'Sweet Tooth', bat: 'Golden moths are worth double', moth: 'Golden moths climb 2 rows at a time' },
    { name: 'Night Eyes', bat: 'Your last call each night scores double', moth: 'Your first call each night scores half' },
    { name: 'Full Cheeks', bat: 'Food over the goal carries to the next night', moth: 'Skinny moths: the goal is 10% higher' },
    { name: 'Swarm', bat: 'Catch 4 or more in one call: +50% food', moth: 'They spread out: fewer moths in new rows' },
    { name: 'Early Riser', bat: 'The first bounce counts twice', moth: 'They start each night one row higher' },
  ];
  const BATS = [
    { name: 'Pip', kind: 'Little brown bat', desc: '5 calls, 4 bounces', calls: 5, bounces: 4, reach: 1, sight: 2, goal: 1, unlock: 0, how: '' },
    { name: 'Nana', kind: 'Horseshoe bat', desc: '4 calls, but 5 bounces', calls: 4, bounces: 5, reach: 1, sight: 2, goal: 1, unlock: 3, how: 'Reach night 3' },
    { name: 'Gus', kind: 'Big brown bat', desc: 'Reaches 25% further, 3 bounces', calls: 5, bounces: 3, reach: 1.25, sight: 2, goal: 1, unlock: 5, how: 'Reach night 5' },
    { name: 'Dot', kind: 'Spotted bat', desc: 'Sees 2 more echoes, goals 20% higher', calls: 5, bounces: 4, reach: 1, sight: 4, goal: 1.2, unlock: 8, how: 'Finish all 7 nights' },
  ];

  // mulberry32, kept in the run as one unsigned 32-bit number
  function rnd(run) {
    run.seed = (run.seed + 0x6D2B79F5) >>> 0;
    let t = run.seed;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  }
  const int = (run, n) => Math.floor(rnd(run) * n);

  function newRun(seed, bat) {
    const run = { seed: seed >>> 0, bat, night: 0, score: 0, food: 0, goal: 0, calls: 0, callsMade: 0, carry: 0, moths: [], rocks: [], mine: [], theirs: [], deck: [], nextId: 1,
      eaten: 0, bestCall: 0, over: false, won: false };
    for (let i = 0; i < TRAITS.length; i++) run.deck.push(i);
    for (let i = run.deck.length - 1; i > 0; i--) { const j = int(run, i + 1), t = run.deck[i]; run.deck[i] = run.deck[j]; run.deck[j] = t; }
    startNight(run);
    return run;
  }
  const has = (run, t) => run.mine.indexOf(t) >= 0;
  const they = (run, t) => run.theirs.indexOf(t) >= 0;

  const maxBounces = run => Math.max(2, BATS[run.bat].bounces + (has(run, T.VOICE) ? 1 : 0) - (they(run, T.VOICE) ? 1 : 0));
  const reach = run => REACH * BATS[run.bat].reach * (has(run, T.SIZE) ? 1.3 : 1) * (they(run, T.SIZE) ? 0.8 : 1);
  const sight = run => BATS[run.bat].sight + (has(run, T.EARS) ? 2 : 0);
  const callsPerNight = run => BATS[run.bat].calls + (has(run, T.WINGS) ? 1 : 0);
  const goalFor = run => Math.ceil(GOALS[run.night - 1] * BATS[run.bat].goal * (they(run, T.CHEEKS) ? 1.1 : 1) - 1e-9);

  const rockAt = (run, c, r) => run.rocks.some(k => k.c === c && k.r === r);
  const mothAt = (run, c, r) => run.moths.find(m => m.c === c && m.r === r) || null;

  function startNight(run) {
    run.night++;
    run.callsMade = 0;
    run.calls = callsPerNight(run);
    run.goal = goalFor(run);
    run.food = Math.min(run.carry, Math.floor(run.goal / 2)); run.carry = 0;
    run.moths = []; run.rocks = [];
    const rocks = run.night < 2 ? 1 : run.night < 5 ? 2 : 3;
    while (run.rocks.length < rocks) {
      const c = int(run, W), r = 3 + int(run, 4);
      if (run.rocks.some(k => Math.abs(k.c - c) <= 1 && Math.abs(k.r - r) <= 1)) continue;
      run.rocks.push({ c, r });
    }
    for (let r = they(run, T.EARLY) ? 4 : 5; r < H; r++) addRow(run, r);
  }

  function addRow(run, r) {
    const added = [], thin = they(run, T.SWARM);
    let n = 2 + (rnd(run) < 0.6 ? 1 : 0) + (rnd(run) < 0.35 ? 1 : 0) - (thin ? 1 : 0);
    let tries = 0;
    while (n > 0 && tries++ < 40) {
      const c = int(run, W);
      if (rockAt(run, c, r) || mothAt(run, c, r)) continue;
      const k = rnd(run), type = k < 0.09 ? GOLD : k < 0.36 ? PLUMP : SMALL;
      const f = rnd(run), t = rnd(run);
      const m = { id: run.nextId++, c, r, type, fuzzy: they(run, T.FUR) && type !== GOLD && f < 0.3, tail: they(run, T.TAIL) && t < 0.3, alert: false };
      run.moths.push(m); added.push(m); n--;
    }
    return added;
  }

  // What one moth is worth before the echo multiplier.
  function foodOf(run, m) {
    let f = FOOD[m.type];
    if (m.type === GOLD && has(run, T.SWEET)) f *= 2;
    if (they(run, T.CRYSTAL) && run.rocks.some(k => Math.abs(k.c - m.c) + Math.abs(k.r - m.r) === 1)) f /= 2;
    return f;
  }

  // Follows a call from the bat in direction (dx, dy). Changes nothing: used for aiming and for the real call.
  // legs: the straight pieces, each with the multiplier it carries (0 = the direct piece, which only startles).
  // hits: what it meets, in order. kind: 'startle', 'tail' (decoy lost) or 'catch'.
  function trace(run, dx, dy) {
    const len = Math.sqrt(dx * dx + dy * dy);
    dx /= len; dy /= len;
    let x = BX, y = BY, left = maxBounces(run), mult = 0, bounces = 0;
    const R = reach(run), legs = [], hits = [], state = {};   // state per moth: 1 startled, 2 tail lost on this leg, 3 tail lost, 4 caught
    let food = 0, caught = 0;
    for (;;) {
      // nearest surface
      let D = 1e9, nx = 0, ny = 0, hit = '';
      if (dx < -1e-9) { const t = -x / dx; if (t < D) { D = t; nx = 1; ny = 0; hit = 'wall'; } }
      if (dx > 1e-9) { const t = (W - x) / dx; if (t < D) { D = t; nx = -1; ny = 0; hit = 'wall'; } }
      if (dy < -1e-9) { const t = -y / dy; if (t < D) { D = t; nx = 0; ny = 1; hit = 'roof'; } }
      if (dy > 1e-9) { const t = (H - y) / dy; if (t < D) { D = t; nx = 0; ny = -1; hit = 'floor'; } }
      for (const k of run.rocks) {
        const ox = k.c + 0.5 - x, oy = k.r + 0.5 - y, b = ox * dx + oy * dy, c = ox * ox + oy * oy - ROCK * ROCK, q = b * b - c;
        if (b <= 0 || q <= 0) continue;
        const t = b - Math.sqrt(q);
        if (t > 1e-6 && t < D) { D = t; nx = (x + dx * t - (k.c + 0.5)) / ROCK; ny = (y + dy * t - (k.r + 0.5)) / ROCK; hit = 'rock'; }
      }
      if (D < 0) D = 0;
      // moths along this piece, nearest first
      const near = [];
      for (const m of run.moths) {
        const ox = m.c + 0.5 - x, oy = m.r + 0.5 - y;
        let t = ox * dx + oy * dy;
        if (t < 0) t = 0; if (t > D) t = D;
        const ex = ox - dx * t, ey = oy - dy * t;
        if (ex * ex + ey * ey <= R * R) near.push({ m, t });
      }
      near.sort((a, b) => a.t - b.t || a.m.id - b.m.id);
      const leg = { x0: x, y0: y, x1: x + dx * D, y1: y + dy * D, len: D, mult, hit };
      legs.push(leg);
      for (const n of near) {
        const m = n.m, s = state[m.id] || 0;
        if (s === 4) continue;
        const h = { id: m.id, leg: legs.length - 1, t: n.t, kind: 'startle', food: 0, mult };
        if (bounces === 0) {
          if (has(run, T.FUR) || s === 1) continue;
          state[m.id] = 1;
        } else if (m.tail && s < 2) { state[m.id] = 2 + legs.length * 10; h.kind = 'tail'; }
        else {
          if (s >= 10 && Math.floor(s / 10) === legs.length) continue;      // the decoy went on this very piece
          state[m.id] = 4; h.kind = 'catch'; h.food = foodOf(run, m) * mult; food += h.food; caught++;
          if (m.fuzzy && left > 0) left--;
        }
        hits.push(h);
      }
      if (left <= 0) { leg.hit = 'end'; break; }
      left--; bounces++;
      let add = 1;
      if (hit === 'floor' && has(run, T.TAIL)) add = 2;
      if (hit === 'rock' && has(run, T.CRYSTAL)) add = 3;
      if (bounces === 1 && has(run, T.EARLY)) add++;
      mult += add;
      x = leg.x1; y = leg.y1;
      const dot = dx * nx + dy * ny;
      dx -= 2 * dot * nx; dy -= 2 * dot * ny;
      const l2 = Math.sqrt(dx * dx + dy * dy); dx /= l2; dy /= l2;
      x += nx * 1e-7; y += ny * 1e-7;
    }
    // call-wide multipliers
    const notes = [];
    let times = 1;
    if (caught >= 4 && has(run, T.SWARM)) { times *= 1.5; notes.push(T.SWARM); }
    if (run.calls === 1 && has(run, T.EYES)) { times *= 2; notes.push(T.EYES); }
    if (run.callsMade === 0 && they(run, T.EYES)) { times *= 0.5; notes.push(T.EYES); }
    return { legs, hits, food, times, caught, notes, total: Math.floor(food * times + 1e-9) };
  }

  // Makes the call: eats, then (if the night goes on) the moths climb and a new row arrives.
  // events tell the screen what to show: climb steps, escapes and arrivals.
  function call(run, dx, dy) {
    const res = trace(run, dx, dy);
    res.moves = []; res.escaped = []; res.added = []; res.done = false; res.bonus = 0;
    const warned = [];
    for (const h of res.hits) {
      const m = run.moths.find(q => q.id === h.id);
      if (h.kind === 'startle') { m.alert = true; warned.push(m); }
      else if (h.kind === 'tail') m.tail = false;
      else run.moths.splice(run.moths.indexOf(m), 1);
    }
    if (they(run, T.EARS)) for (const m of warned) for (const q of run.moths) if (q.r === m.r && Math.abs(q.c - m.c) === 1) q.alert = true;
    run.food += res.total; run.score += res.total; run.eaten += res.caught;
    if (res.total > run.bestCall) run.bestCall = res.total;
    run.calls--; run.callsMade++;
    if (run.food >= run.goal) {
      res.done = true;
      res.bonus = run.calls * 5 * run.night;
      run.score += res.bonus;
      if (has(run, T.CHEEKS)) run.carry = run.food - run.goal;
      if (run.night >= NIGHTS) { run.over = true; run.won = true; }
      return res;
    }
    if (run.calls <= 0) { run.over = true; return res; }
    climb(run, res);
    res.added = addRow(run, H - 1);
    return res;
  }

  function climb(run, res) {
    const step = they(run, T.WINGS) && run.callsMade % 3 === 0 ? 2 : 1;
    const order = run.moths.slice().sort((a, b) => a.r - b.r || a.c - b.c);
    for (const m of order) {
      let n = step + (m.alert ? 1 : 0) + (m.type === GOLD && they(run, T.SWEET) ? 1 : 0);
      const from = m.r;
      let r = m.r;
      while (n-- > 0) {
        let q = r - 1;
        while (q >= TOP && rockAt(run, m.c, q)) q--;               // climbs around a crystal
        if (q >= TOP && mothAt(run, m.c, q)) break;                // waits behind another moth
        r = q;
        if (r < TOP) break;
      }
      m.alert = false; m.r = r;
      if (r < TOP) { run.moths.splice(run.moths.indexOf(m), 1); res.escaped.push({ id: m.id, c: m.c, from }); }
      else res.moves.push({ id: m.id, c: m.c, from, to: r });
    }
  }

  // The two cards on offer after a night, and taking one of them.
  const offer = run => [run.deck[0], run.deck[1]];
  function pick(run, which) {
    const o = offer(run);
    run.deck.splice(0, 2);
    run.mine.push(o[which]); run.theirs.push(o[1 - which]);
    startNight(run);
  }

  root.ES = { W, H, NIGHTS, BX, BY, ROCK, TOP, T, TRAITS, BATS, GOALS, FOOD, SMALL, PLUMP, GOLD, newRun, trace, call, offer, pick, has, they, maxBounces, reach, sight, callsPerNight, foodOf, mothAt };
})(typeof window !== 'undefined' ? window : globalThis);
