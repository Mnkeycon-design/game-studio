// ===================================================================================
// Huddle Up - game rules (no drawing). The Unity C# (HuddleUp.Rules / GameData) mirrors this
// line for line, including the random numbers, so both versions play the same storm from a seed.
// ===================================================================================
const HU = (function () {
  const CELLS = 19, GUSTS = 12, STORM = 4, MAX_WARM = 6, TOASTY = 4;
  const EGG_NONE = 0, EGG_PLAIN = 1, EGG_SPECKLED = 2, EGG_GOLDEN = 3;

  // Cells: 0 is the middle, 1-6 the inner ring, 7-18 the outer ring. q, r are axial hex coordinates.
  const POS = [[0, 0]];
  const DIRS = [[1, 0], [0, 1], [-1, 1], [-1, 0], [0, -1], [1, -1]];   // E, SE, SW, W, NW, NE (r grows downwards)
  for (let ring = 1; ring <= 2; ring++) {
    let q = DIRS[4][0] * ring, r = DIRS[4][1] * ring;                  // start at the top-left corner, go clockwise
    for (let side = 0; side < 6; side++) for (let k = 0; k < ring; k++) {
      POS.push([q, r]);
      q += DIRS[side][0]; r += DIRS[side][1];
    }
  }
  function cellAt(q, r) { for (let i = 0; i < CELLS; i++) if (POS[i][0] === q && POS[i][1] === r) return i; return -1; }
  const RING = POS.map(p => Math.max(Math.abs(p[0]), Math.abs(p[1]), Math.abs(p[0] + p[1])));
  const NEIGH = POS.map(p => DIRS.map(d => cellAt(p[0] + d[0], p[1] + d[1])));     // -1 = open snow

  // Perks: pick 1 of 3 in the calm after gusts 4 and 8. Same order as the C# PerkId enum.
  const PERKS = [
    { id: 0,  name: 'Toasty Middle',   desc: 'x2 while the middle seven are all in the warm group.' },
    { id: 1,  name: 'Thick Feathers',  desc: 'Howling gusts chill the front row 1 less.' },
    { id: 2,  name: 'Lee Side',        desc: 'Outer penguins out of the wind warm +1 more.' },
    { id: 3,  name: 'Big Huddle',      desc: '+5 Mult when the warm group is 10 or more.' },
    { id: 4,  name: 'Golden Glow',     desc: 'x2 while a golden egg is in the warm group.' },
    { id: 5,  name: 'Speckled Song',   desc: '+2 Mult for each speckled egg in the warm group.' },
    { id: 6,  name: 'Storm Dancers',   desc: 'Howling gusts score x3.' },
    { id: 7,  name: 'Belly Slide',     desc: 'Penguins you push outwards warm +2.' },
    { id: 8,  name: 'Second Chance',   desc: 'The next 3 eggs that would freeze are saved.' },
    { id: 9,  name: 'Fish Supper',     desc: 'Everyone warms +2 right now.' },
    { id: 10, name: 'No One Cold',     desc: 'x2 while no penguin is at 0 warmth.' },
    { id: 11, name: 'Final Push',      desc: 'The last gust of each storm scores x3.' },
  ];

  // Chicks: speckled eggs hatch 0-8, golden eggs hatch 9-11.
  const CHICKS = [
    { name: 'Pebble',    w: 20 }, { name: 'Snowdrop', w: 20 }, { name: 'Cocoa',     w: 18 },
    { name: 'Puddle',    w: 12 }, { name: 'Freckles', w: 10 }, { name: 'Mittens',   w: 8 },
    { name: 'Tuft',      w: 6 },  { name: 'Swirl',    w: 4 },  { name: 'Blossom',   w: 2 },
    { name: 'Ember',     w: 50 }, { name: 'Aurora',   w: 35 }, { name: 'Starlight', w: 15 },
  ];

  /** Rules of each winter: eggs to save and how many of the 12 gusts howl. Harder every win, up to winter 8. */
  function winter(n) {
    const k = Math.min(n, 8);
    return { quota: [12, 12, 13, 13, 14, 14, 14, 15][k - 1], howls: [1, 2, 2, 3, 3, 4, 5, 5][k - 1] };
  }

  function next(s) {                     // mulberry32, identical in C#
    s.seed = (s.seed + 0x6D2B79F5) >>> 0;
    let t = s.seed;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return (t ^ (t >>> 14)) >>> 0;
  }
  function range(s, n) { return next(s) % n; }

  function has(s, id) { return s.perks.indexOf(id) >= 0; }

  function newRun(seed, winterNo) {
    const s = { seed: seed >>> 0, winter: winterNo || 1, warm: [], egg: [], id: [], gusts: [], turn: 0, score: 0, bestGust: 0,
                perks: [], chances: 0, over: false, won: false, lost: 0 };
    for (let i = 0; i < CELLS; i++) { s.id.push(i); s.egg.push(EGG_PLAIN); s.warm.push(3 + range(s, 3)); }
    // one golden and three speckled eggs always start on the cold outer ring
    const outer = []; for (let i = 7; i < CELLS; i++) outer.push(i);
    for (let k = 0; k < 4; k++) s.egg[outer.splice(range(s, outer.length), 1)[0]] = k === 0 ? EGG_GOLDEN : EGG_SPECKLED;
    // the wind: never the same side twice in a row; howling gusts from gust 3 on
    let last = -1;
    for (let g = 0; g < GUSTS; g++) {
      let d = range(s, last < 0 ? 6 : 5);
      if (last >= 0 && d >= last) d++;
      s.gusts.push({ from: d, howl: false }); last = d;
    }
    let howls = winter(s.winter).howls;
    while (howls > 0) { const g = 2 + range(s, GUSTS - 2); if (!s.gusts[g].howl) { s.gusts[g].howl = true; howls--; } }
    return s;
  }

  /** How much each cell will be chilled by a gust: the front penguin of every row takes the wind,
   *  and a howling gust also reaches the one behind. */
  function chill(s, gust) {
    const out = new Array(CELLS).fill(0);
    if (!gust) return out;
    for (let i = 0; i < CELLS; i++) {
      const front = NEIGH[i][gust.from];
      if (front < 0) out[i] = gust.howl ? (has(s, 1) ? 2 : 3) : 2;
      else if (gust.howl && NEIGH[front][gust.from] < 0) out[i] = 1;
    }
    return out;
  }

  /** The cells a tap moves, from the tapped cell to the middle. The tapped penguin goes to the middle
   *  and each of the others steps one place out. */
  function path(s, i) {
    if (i === 0) return [0];
    if (RING[i] === 1) return [i, 0];
    const inner = NEIGH[i].filter(n => n >= 1 && n <= 6).sort((a, b) => a - b);
    let pick = inner[0];
    if (inner.length > 1 && s.warm[inner[1]] > s.warm[pick]) pick = inner[1];      // the warmer one takes the cold spot
    return [i, pick, 0];
  }

  function shuffle(s, i) {
    const p = path(s, i);
    const w = s.warm[p[0]], e = s.egg[p[0]], d = s.id[p[0]];
    for (let k = 0; k < p.length - 1; k++) {
      s.warm[p[k]] = Math.min(MAX_WARM, s.warm[p[k + 1]] + (has(s, 7) ? 2 : 0)); s.egg[p[k]] = s.egg[p[k + 1]]; s.id[p[k]] = s.id[p[k + 1]];
    }
    s.warm[0] = w; s.egg[0] = e; s.id[0] = d;
    return p;
  }

  /** Biggest group of touching penguins with 4+ warmth. */
  function warmGroup(s) {
    const seen = new Array(CELLS).fill(false);
    let best = [];
    for (let i = 0; i < CELLS; i++) {
      if (seen[i] || s.warm[i] < TOASTY) continue;
      const group = [i]; seen[i] = true;
      for (let k = 0; k < group.length; k++) for (const n of NEIGH[group[k]])
        if (n >= 0 && !seen[n] && s.warm[n] >= TOASTY) { seen[n] = true; group.push(n); }
      if (group.length > best.length) best = group;
    }
    return best;
  }

  /** Warmth of the group x Mult (group size + perks) x perk multipliers. */
  function score(s, gustIndex) {
    const group = warmGroup(s), g = s.gusts[gustIndex];
    const res = { group, points: 0, mult: group.length, xmult: 1, total: 0, notes: [] };
    let speckled = 0, golden = false, coldest = MAX_WARM;
    for (const i of group) { res.points += s.warm[i]; if (s.egg[i] === EGG_SPECKLED) speckled++; if (s.egg[i] === EGG_GOLDEN) golden = true; }
    for (let i = 0; i < CELLS; i++) coldest = Math.min(coldest, s.warm[i]);
    if (group.length >= 10 && has(s, 3)) { res.mult += 5; res.notes.push(3); }
    if (speckled > 0 && has(s, 5)) { res.mult += 2 * speckled; res.notes.push(5); }
    if (has(s, 0)) {
      let inner = 0;
      for (const i of group) if (i < 7) inner++;
      if (inner === 7) { res.xmult *= 2; res.notes.push(0); }
    }
    if (golden && has(s, 4)) { res.xmult *= 2; res.notes.push(4); }
    if (g.howl && has(s, 6)) { res.xmult *= 3; res.notes.push(6); }
    if (coldest >= 1 && has(s, 10)) { res.xmult *= 2; res.notes.push(10); }
    if (gustIndex % STORM === STORM - 1 && has(s, 11)) { res.xmult *= 3; res.notes.push(11); }
    res.total = res.points * res.mult * res.xmult;
    return res;
  }

  function eggs(s) { let n = 0; for (let i = 0; i < CELLS; i++) if (s.egg[i] !== EGG_NONE) n++; return n; }

  /** One turn: shuffle, then the gust, then body heat, then the score. */
  function play(s, i) {
    if (s.over) return null;
    const out = { path: shuffle(s, i), afterMove: null, chill: null, afterWind: null, frozen: [], saved: [], afterHeat: null, score: null, calm: false };
    out.afterMove = s.warm.slice();
    out.chill = chill(s, s.gusts[s.turn]);
    for (let c = 0; c < CELLS; c++) {
      s.warm[c] = Math.max(0, s.warm[c] - out.chill[c]);
      if (s.warm[c] === 0 && s.egg[c] !== EGG_NONE) {
        if (s.chances > 0) { s.chances--; s.warm[c] = 2; out.saved.push(c); }
        else { s.egg[c] = EGG_NONE; s.lost++; out.frozen.push(c); }
      }
    }
    out.afterWind = s.warm.slice();
    for (let c = 0; c < CELLS; c++) {
      let h = c === 0 ? 2 : (out.chill[c] === 0 ? 1 : 0);
      if (RING[c] === 2 && out.chill[c] === 0 && has(s, 2)) h += 1;
      s.warm[c] = Math.min(MAX_WARM, s.warm[c] + h);
    }
    out.afterHeat = s.warm.slice();
    out.score = score(s, s.turn);
    s.score += out.score.total;
    s.bestGust = Math.max(s.bestGust, out.score.total);
    s.turn++;
    const quota = winter(s.winter).quota;
    if (eggs(s) < quota) { s.over = true; s.won = false; }
    else if (s.turn >= GUSTS) { s.over = true; s.won = true; }
    else out.calm = s.turn % STORM === 0;
    return out;
  }

  function copy(s) {
    return Object.assign({}, s, { warm: s.warm.slice(), egg: s.egg.slice(), id: s.id.slice(), perks: s.perks.slice() });
  }
  /** What would happen if the player tapped cell i (nothing changes). */
  function forecast(s, i) { const c = copy(s); const out = play(c, i); out.state = c; return out; }

  function offers(s) {
    const pool = []; for (const p of PERKS) if (!has(s, p.id)) pool.push(p.id);
    const out = [];
    while (out.length < 3) out.push(pool.splice(range(s, pool.length), 1)[0]);
    return out;
  }
  function pickPerk(s, id) {
    s.perks.push(id);
    if (id === 8) s.chances += 3;
    if (id === 9) for (let c = 0; c < CELLS; c++) s.warm[c] = Math.min(MAX_WARM, s.warm[c] + 2);
  }

  /** Hatches the saved speckled and golden eggs into chicks for the album. */
  function hatch(s) {
    const out = [];
    for (let pass = EGG_GOLDEN; pass >= EGG_SPECKLED; pass--) for (let i = 0; i < CELLS; i++) {
      if (s.egg[i] !== pass) continue;
      const from = pass === EGG_GOLDEN ? 9 : 0, to = pass === EGG_GOLDEN ? 12 : 9;
      let roll = range(s, 100), c = from;
      while (c < to - 1 && roll >= CHICKS[c].w) { roll -= CHICKS[c].w; c++; }
      out.push({ cell: i, chick: c });
    }
    return out;
  }
  /** Bonus at the end of a survived winter: 100 per egg, 300 per speckled, 1000 for the golden one. */
  function eggBonus(s) {
    const v = [0, 100, 300, 1000]; let n = 0;
    for (let i = 0; i < CELLS; i++) n += v[s.egg[i]];
    return n;
  }

  /** A good move for the idle hint and for tests: looks at this gust and the next one (both are shown). */
  function value(o, s) {
    const st = o.state, w = [0, 1, 3, 6], c2 = st.turn < GUSTS ? chill(st, st.gusts[st.turn]) : null;
    let v = 0;
    for (let i = 0; i < CELLS; i++) {
      if (st.egg[i] === EGG_NONE) continue;
      v += w[st.egg[i]] * 100;
      const left = st.warm[i] - (c2 ? c2[i] : 0);
      if (left <= 0) v -= w[st.egg[i]] * 45;
      v += Math.min(st.warm[i], 4) * 3 * (st.egg[i] === EGG_PLAIN ? 1 : 1.5);
    }
    return v + o.score.total * 0.02;
  }
  function bestMove(s) {
    let best = 0, bv = -1e9;
    for (let i = 0; i < CELLS; i++) { const o = forecast(s, i), v = value(o, s); if (v > bv) { bv = v; best = i; } }
    return best;
  }

  return { CELLS, GUSTS, STORM, MAX_WARM, TOASTY, POS, RING, NEIGH, DIRS, PERKS, CHICKS, EGG_NONE, EGG_PLAIN, EGG_SPECKLED, EGG_GOLDEN,
           winter, newRun, chill, path, shuffle, warmGroup, score, eggs, play, forecast, offers, pickPerk, hatch, eggBonus, bestMove, value, has, copy, range, next };
})();
if (typeof module !== 'undefined') module.exports = HU;
