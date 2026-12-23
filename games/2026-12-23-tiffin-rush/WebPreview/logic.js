// Tiffin Rush - the rules, with no drawing or sound. The C# version is Scripts/Rules.cs; both give the same results from the same seed.
(function (root) {
  'use strict';
  const MAX = 8, LANES = 3, COLOURS = 4, TRAINS = 6;

  // goal: tips to earn. away: seconds a bike is gone. limit: how forgiving the stacks are. heavy: chance of a double tiffin.
  const TRAIN = [
    { goal: 300, secs: 45, away: 2.6, limit: 1.00, heavy: 0.00, note: 'A quiet start' },
    { goal: 700, secs: 45, away: 2.6, limit: 1.00, heavy: 0.10, note: 'Double tiffins: heavier, worth twice as much' },
    { goal: 1300, secs: 45, away: 2.6, limit: 0.80, heavy: 0.10, note: 'Rain: stacks topple sooner' },
    { goal: 2100, secs: 48, away: 2.6, limit: 1.00, heavy: 0.20, note: 'More double tiffins' },
    { goal: 3100, secs: 48, away: 4.2, limit: 1.00, heavy: 0.12, note: 'Traffic: bikes take longer to come back' },
    { goal: 4400, secs: 50, away: 3.4, limit: 0.85, heavy: 0.18, note: 'Rain and traffic' },
  ];
  // Twelve neighbourhoods on Mumbai's three suburban railway lines. Each one asks for its load in its own way.
  const STOPS = [
    { name: 'Churchgate', line: 0, order: '5 or more boxes', x: 1.5, need: 5 },
    { name: 'Bandra', line: 0, order: '3 numbers in a run', x: 2, need: 3 },
    { name: 'Andheri', line: 0, order: '3 of a colour in a row', x: 2, need: 3 },
    { name: 'Borivali', line: 0, order: '7 or more boxes', x: 3, need: 7 },
    { name: 'Byculla', line: 1, order: '3 or more, all even', x: 3, need: 3 },
    { name: 'Matunga', line: 1, order: '4 or more, no colours touching', x: 2, need: 4 },
    { name: 'Ghatkopar', line: 1, order: 'A 6 on top', x: 1.5, need: 1 },
    { name: 'Thane', line: 1, order: '4 or more, standing straight', x: 2, need: 4 },
    { name: 'Sewri', line: 2, order: '3 or more red boxes', x: 2, need: 3 },
    { name: 'Wadala', line: 2, order: 'Exactly 4 boxes', x: 2, need: 4 },
    { name: 'Chembur', line: 2, order: 'Numbers add up to 20', x: 2, need: 20 },
    { name: 'Vashi', line: 2, order: 'A colour and number match', x: 2, need: 1 },
  ];
  const LINES = [
    { name: 'Western line', perk: '3 more seconds on every train' },
    { name: 'Central line', perk: 'Stacks are 10% steadier' },
    { name: 'Harbour line', perk: 'Bikes come back half a second sooner' },
  ];
  // Chai break: take one of three, for the rest of the run.
  const HELP = [
    { name: 'Three paints', text: 'No more violet boxes' },
    { name: 'No ones', text: 'Boxes are numbered 2 to 6' },
    { name: 'Wide carrier', text: 'Stacks are 25% steadier' },
    { name: 'Fast pedals', text: 'Bikes come back a third sooner' },
    { name: 'Colour sense', text: 'Every colour match adds 1 more mult' },
    { name: 'Good order', text: 'Every number match adds 1 more mult' },
    { name: 'Polished steel', text: 'Every box is worth 4 more' },
    { name: 'Golden lids', text: '1 box in 6 is golden and worth triple' },
    { name: 'Early start', text: '8 more seconds on every train' },
    { name: 'Kind notes', text: 'Every order pays x1 more' },
  ];
  const H = { PAINT: 0, NOONES: 1, WIDE: 2, FAST: 3, COLOUR: 4, NUMBER: 5, POLISH: 6, GOLD: 7, EARLY: 8, KIND: 9 };
  const LEVELS = [1, 4, 10];                       // deliveries for a plain, silver and gold stamp
  const level = n => (n >= LEVELS[2] ? 3 : n >= LEVELS[1] ? 2 : n >= LEVELS[0] ? 1 : 0);

  function Rng(seed) { this.s = seed >>> 0; }
  Rng.prototype.next = function () {               // mulberry32, 0 <= x < 1
    this.s = (this.s + 0x6D2B79F5) >>> 0;
    let t = this.s;
    t = Math.imul(t ^ (t >>> 15), t | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
  Rng.prototype.int = function (n) { return Math.floor(this.next() * n); };

  /** stamps: 12 delivery counts from earlier runs. Finished lines give a small lasting bonus. */
  function Run(seed, stamps) {
    this.rng = new Rng(seed);
    this.stamps = stamps ? stamps.slice() : new Array(12).fill(0);
    this.lines = [0, 1, 2].map(l => STOPS.every((s, i) => s.line !== l || this.stamps[i] > 0));
    this.train = 0; this.help = []; this.offer = null;
    this.score = 0; this.sent = 0; this.fed = 0; this.best = 0; this.spills = 0; this.orders = 0;
    this.bag = [];
    this.nextTrain();
  }
  const P = Run.prototype;
  P.has = function (h) { return this.help.indexOf(h) >= 0; };
  P.data = function () { return TRAIN[this.train - 1]; };

  P.nextTrain = function () {
    this.train++;
    const d = this.data();
    this.goal = d.goal; this.tips = 0; this.bonus = 0;
    this.secs = d.secs + (this.has(H.EARLY) ? 8 : 0) + (this.lines[0] ? 3 : 0);
    this.time = this.secs; this.running = false; this.over = false; this.won = false; this.cleared = false;
    this.bikes = [];
    for (let i = 0; i < LANES; i++) this.bikes.push({ state: 0, t: 0, dur: 0, stop: -1, boxes: [], lean: 0 });
    for (let i = 0; i < LANES; i++) this.bikes[i].stop = this.drawStop();
    this.queue = [];
    for (let i = 0; i < 3; i++) this.queue.push(this.makeBox());
  };
  P.drawStop = function () {
    for (;;) {
      if (!this.bag.length) {
        for (let i = 0; i < STOPS.length; i++) this.bag.push(i);
        for (let i = this.bag.length - 1; i > 0; i--) { const j = this.rng.int(i + 1), t = this.bag[i]; this.bag[i] = this.bag[j]; this.bag[j] = t; }
      }
      const s = this.bag.pop();
      if (!this.bikes.some(b => b.stop === s)) return s;
    }
  };
  /** kind: 0 plain, 1 double (heavy), 2 golden */
  P.makeBox = function () {
    const c = this.rng.int(this.has(H.PAINT) ? 3 : COLOURS);
    const n = this.has(H.NOONES) ? 2 + this.rng.int(5) : 1 + this.rng.int(6);
    const r = this.rng.next();
    let kind = 0;
    if (r < this.data().heavy) kind = 1; else if (this.has(H.GOLD) && r > 1 - 1 / 6) kind = 2;
    return { c, n, kind, off: 0 };
  };

  P.worth = function (b) { return (b.n + 4 + (this.has(H.POLISH) ? 4 : 0)) * (b.kind === 1 ? 2 : b.kind === 2 ? 3 : 1); };
  const weight = b => (b.kind === 1 ? 1.7 : 1);
  /** How far a stack of n may lean before it goes over. */
  P.limit = function (n) {
    let k = this.data().limit;
    if (this.has(H.WIDE)) k *= 1.25;
    if (this.lines[1]) k *= 1.1;
    return Math.max(0.28, 1.30 - 0.13 * n) * k;
  };

  /** Everything a load is worth right now. links[i] joins box i to the one below: 1 colour, 2 number, 3 both. */
  P.count = function (bike) {
    const bx = bike.boxes, r = { coins: 0, mult: 1, x: 1, met: false, have: 0, links: [], adds: [], total: 0 };
    let cs = 0, ns = 0, dir = 0, maxC = 0, maxN = 0, both = 0, even = true, touching = false, red = 0, sum = 0;
    for (let i = 0; i < bx.length; i++) {
      const b = bx[i];
      r.coins += this.worth(b);
      if (b.n % 2) even = false;
      if (b.c === 0) red++;
      sum += b.n;
      let link = 0, add = 0;
      if (i > 0) {
        const p = bx[i - 1];
        if (p.c === b.c) { cs++; link |= 1; add += cs + (this.has(H.COLOUR) ? 1 : 0); touching = true; } else cs = 0;
        const d = b.n - p.n;
        if (d === 1 || d === -1) { ns = d === dir ? ns + 1 : 1; dir = d; link |= 2; add += ns + (this.has(H.NUMBER) ? 1 : 0); } else { ns = 0; dir = 0; }
        if (link === 3) both++;
      }
      if (cs + 1 > maxC) maxC = cs + 1;
      if (ns + 1 > maxN) maxN = ns + 1;
      r.links.push(link); r.adds.push(add);
      r.mult += add;
    }
    const n = bx.length, s = STOPS[bike.stop];
    switch (bike.stop) {
      case 1: r.have = maxN; break;
      case 2: r.have = maxC; break;
      case 4: r.have = even ? n : 0; break;
      case 5: r.have = touching ? 0 : n; break;
      case 6: r.have = n > 0 && bx[n - 1].n === 6 ? 1 : 0; break;
      case 7: r.have = Math.abs(bike.lean) <= 0.16 ? n : 0; break;
      case 8: r.have = red; break;
      case 9: r.have = n <= 4 ? n : 0; break;
      case 10: r.have = sum; break;
      case 11: r.have = both; break;
      default: r.have = n;
    }
    r.met = n > 0 && r.have >= s.need;
    r.x = r.met ? s.x + (this.has(H.KIND) ? 1 : 0) : 1;
    r.total = Math.floor(r.coins * r.mult * r.x + 1e-9);
    return r;
  };

  /** Flicking takes the front box off the queue; it lands a moment later with land(). */
  P.take = function () {
    this.running = true;
    this.queue.push(this.makeBox());
    return this.queue.shift();
  };
  P.open = function (lane) { return this.bikes[lane].state === 0 && this.bikes[lane].boxes.length < MAX; };
  P.wouldFall = function (lane, box, off) {
    const b = this.bikes[lane];
    return Math.abs(b.lean + off * weight(box)) > this.limit(b.boxes.length + 1);
  };
  /** off: -1 far left of the carrier, 1 far right. Returns { fell, link, add, full }. */
  P.land = function (lane, box, off) {
    const b = this.bikes[lane];
    box.off = off;
    b.boxes.push(box);
    b.lean += off * weight(box);
    if (Math.abs(b.lean) > this.limit(b.boxes.length)) { this.spills++; return { fell: true, link: 0, add: 0, full: false }; }
    const c = this.count(b), i = b.boxes.length - 1;
    return { fell: false, link: c.links[i], add: c.adds[i], full: b.boxes.length >= MAX };
  };
  P.awayTime = function () {
    let t = this.data().away;
    if (this.has(H.FAST)) t *= 0.67;
    if (this.lines[2]) t -= 0.5;
    return t;
  };
  /** After a spill the bike is out while the load is sorted. */
  P.spill = function (lane) { const b = this.bikes[lane]; b.boxes = []; b.lean = 0; b.state = 2; b.t = b.dur = 2.6; };
  /** Sends a bike off. Returns what it earned, with stamp: 0 none, 1 to 3 when the stamp reached a new level. */
  P.send = function (lane) {
    const b = this.bikes[lane];
    if (b.state !== 0 || !b.boxes.length) return null;
    const r = this.count(b);
    r.stop = b.stop; r.boxes = b.boxes; r.stamp = 0;
    if (r.met) {
      const was = level(this.stamps[b.stop]);
      this.stamps[b.stop]++; this.orders++;
      if (level(this.stamps[b.stop]) > was) r.stamp = level(this.stamps[b.stop]);
    }
    this.tips += r.total; this.score += r.total; this.sent++; this.fed += b.boxes.length;
    if (r.total > this.best) this.best = r.total;
    b.boxes = []; b.lean = 0; b.state = 1; b.t = b.dur = this.awayTime();
    return r;
  };
  /** Moves the clock. Returns the lanes whose bikes came back. The clock waits for the first flick of each train. */
  P.tick = function (dt) {
    const back = [];
    if (!this.running) return back;
    this.time = Math.max(0, this.time - dt);
    for (let i = 0; i < LANES; i++) {
      const b = this.bikes[i];
      if (b.state === 0) continue;
      b.t -= dt;
      if (b.t <= 0) { const away = b.state === 1; b.t = 0; b.state = 0; if (away) b.stop = this.drawStop(); back.push(i); }
    }
    return back;
  };
  /** Closes the train: goal reached, or not. Seconds left become a bonus. */
  P.finish = function () {
    this.running = false;
    this.cleared = this.tips >= this.goal;
    if (!this.cleared) { this.over = true; return; }
    this.bonus = Math.floor(this.time) * 5 * this.train;
    this.score += this.bonus;
    if (this.train >= TRAINS) { this.over = true; this.won = true; }
  };
  P.deal = function () {
    const left = [];
    for (let i = 0; i < HELP.length; i++) if (!this.has(i)) left.push(i);
    this.offer = [];
    for (let i = 0; i < 3; i++) this.offer.push(left.splice(this.rng.int(left.length), 1)[0]);
    return this.offer;
  };
  P.pick = function (k) { this.help.push(this.offer[k]); this.offer = null; this.nextTrain(); };

  /** A flick is a direction. dx, dy: frame pixels from the box's rest to the finger (dy negative is up). Null if it isn't a flick. */
  const HOME_X = 578, REACH = 740, LANE_X = [218, 578, 938];
  function aim(dx, dy) {
    if (dy > -40) return null;
    const x = HOME_X + dx / -dy * REACH;
    let lane = 0;
    for (let i = 1; i < LANES; i++) if (Math.abs(x - LANE_X[i]) < Math.abs(x - LANE_X[lane])) lane = i;
    const d = Math.max(-1, Math.min(1, (x - LANE_X[lane]) / 180));
    return { lane, off: Math.sign(d) * Math.pow(Math.abs(d), 1.5) };      // gentle near the middle, honest at the edges
  }

  const TR = { MAX, LANES, TRAINS, TRAIN, STOPS, LINES, HELP, H, LEVELS, level, Rng, Run, aim, weight, HOME_X, REACH, LANE_X };
  if (typeof module !== 'undefined') module.exports = TR; else root.TR = TR;
})(typeof window !== 'undefined' ? window : this);
