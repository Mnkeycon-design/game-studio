// Echo Supper - all the rules, with no Unity drawing code, so they can be read and tested on their own.
// WebPreview/logic.js is the same thing line for line: a run from one seed plays out identically in both.
// Field units: 7 wide, 9 tall, y down. The bat hangs at the top, moths climb from the floor.
using System;
using System.Collections.Generic;

namespace EchoSupper
{
    public enum MothType { Small, Plump, Gold }
    public enum Surface { None, Wall, Roof, Floor, Rock, End }
    public enum HitKind { Startle, Tail, Catch }

    public class Moth
    {
        public int id, c, r;
        public MothType type;
        public bool fuzzy, tail, alert;
    }

    public struct Cell { public int c, r; public Cell(int c, int r) { this.c = c; this.r = r; } }

    /// <summary>One straight piece of a call and the multiplier it carries (0 = the direct piece, which only startles).</summary>
    public class Leg { public double x0, y0, x1, y1, len; public int mult; public Surface hit; }

    /// <summary>A moth met by a call: on which leg, how far along it, and what it is worth.</summary>
    public class Hit { public int id, leg, mult; public double t, food; public HitKind kind; }

    public struct Climb { public int id, c, from, to; }

    public class CallResult
    {
        public List<Leg> legs = new List<Leg>();
        public List<Hit> hits = new List<Hit>();
        public List<int> notes = new List<int>();          // traits that changed the total
        public double food, times = 1;
        public int caught, total, bonus;
        public bool done;                                  // the belly is full
        public List<Climb> moves = new List<Climb>(), escaped = new List<Climb>();
        public List<Moth> added = new List<Moth>();
    }

    public class RunState
    {
        public const int W = 7, H = 9, Nights = 7, Top = 1;
        public const double BX = 3.5, BY = 0.5, Reach0 = 0.40, Rock = 0.42;
        static readonly int[] Food = { 2, 4, 8 };

        uint seed;
        public readonly int bat;
        public int night, score, food, goal, calls, callsMade, carry, eaten, bestCall;
        public bool over, won;
        public readonly List<Moth> moths = new List<Moth>();
        public readonly List<Cell> rocks = new List<Cell>();
        public readonly List<int> mine = new List<int>(), theirs = new List<int>(), deck = new List<int>();
        int nextId = 1;

        public RunState(uint seed, int bat)
        {
            this.seed = seed;
            this.bat = bat;
            for (int i = 0; i < GameData.Traits.Length; i++) deck.Add(i);
            for (int i = deck.Count - 1; i > 0; i--) { int j = Int(i + 1), t = deck[i]; deck[i] = deck[j]; deck[j] = t; }
            StartNight();
        }

        // ------------------------------------------------------------------ random numbers (mulberry32)
        double Rnd()
        {
            unchecked
            {
                seed += 0x6D2B79F5u;
                uint t = seed;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
        int Int(int n) => (int)Math.Floor(Rnd() * n);

        // ------------------------------------------------------------------ what the traits change
        public bool Has(Trait t) => mine.Contains((int)t);
        public bool They(Trait t) => theirs.Contains((int)t);
        BatInfo Bat => GameData.Bats[bat];

        public int MaxBounces => Math.Max(2, Bat.bounces + (Has(Trait.Voice) ? 1 : 0) - (They(Trait.Voice) ? 1 : 0));
        public double Reach => Reach0 * Bat.reach * (Has(Trait.Size) ? 1.3 : 1) * (They(Trait.Size) ? 0.8 : 1);
        /// <summary>How many echoes the aim line shows.</summary>
        public int Sight => Bat.sight + (Has(Trait.Ears) ? 2 : 0);
        public int CallsPerNight => Bat.calls + (Has(Trait.Wings) ? 1 : 0);
        public static int GoalFor(int night, int bat, bool skinnyMoths) => (int)Math.Ceiling(GameData.Goals[night - 1] * GameData.Bats[bat].goal * (skinnyMoths ? 1.1 : 1) - 1e-9);

        public bool RockAt(int c, int r) { foreach (var k in rocks) if (k.c == c && k.r == r) return true; return false; }
        public Moth MothAt(int c, int r) { foreach (var m in moths) if (m.c == c && m.r == r) return m; return null; }
        public Moth Find(int id) { foreach (var m in moths) if (m.id == id) return m; return null; }

        // ------------------------------------------------------------------ a night
        void StartNight()
        {
            night++;
            callsMade = 0;
            calls = CallsPerNight;
            goal = GoalFor(night, bat, They(Trait.Cheeks));
            food = Math.Min(carry, goal / 2);
            carry = 0;
            moths.Clear();
            rocks.Clear();
            int want = night < 2 ? 1 : night < 5 ? 2 : 3;
            while (rocks.Count < want)
            {
                int c = Int(W), r = 3 + Int(4);
                bool close = false;
                foreach (var k in rocks) if (Math.Abs(k.c - c) <= 1 && Math.Abs(k.r - r) <= 1) close = true;
                if (!close) rocks.Add(new Cell(c, r));
            }
            for (int r = They(Trait.Early) ? 4 : 5; r < H; r++) AddRow(r);
        }

        List<Moth> AddRow(int r)
        {
            var added = new List<Moth>();
            int n = 2;
            if (Rnd() < 0.6) n++;
            if (Rnd() < 0.35) n++;
            if (They(Trait.Swarm)) n--;
            int tries = 0;
            while (n > 0 && tries++ < 40)
            {
                int c = Int(W);
                if (RockAt(c, r) || MothAt(c, r) != null) continue;
                double k = Rnd();
                var type = k < 0.09 ? MothType.Gold : k < 0.36 ? MothType.Plump : MothType.Small;
                double f = Rnd(), t = Rnd();
                var m = new Moth { id = nextId++, c = c, r = r, type = type, fuzzy = They(Trait.Fur) && type != MothType.Gold && f < 0.3, tail = They(Trait.Tail) && t < 0.3 };
                moths.Add(m);
                added.Add(m);
                n--;
            }
            return added;
        }

        /// <summary>What one moth is worth before the echo multiplier.</summary>
        public double FoodOf(Moth m)
        {
            double f = Food[(int)m.type];
            if (m.type == MothType.Gold && Has(Trait.Sweet)) f *= 2;
            if (They(Trait.Crystal))
                foreach (var k in rocks) if (Math.Abs(k.c - m.c) + Math.Abs(k.r - m.r) == 1) { f /= 2; break; }
            return f;
        }

        // ------------------------------------------------------------------ following a call
        struct Near { public Moth m; public double t; }
        readonly List<Near> near = new List<Near>();

        /// <summary>Follows a call from the bat in direction (dx, dy). Changes nothing: used for aiming and for the real call.</summary>
        public CallResult Trace(double dx, double dy)
        {
            var res = new CallResult();
            double len = Math.Sqrt(dx * dx + dy * dy);
            dx /= len; dy /= len;
            double x = BX, y = BY, R = Reach;
            int left = MaxBounces, mult = 0, bounces = 0;
            var state = new Dictionary<int, int>();        // per moth: 1 startled, 10 x piece + 2 decoy lost on that piece, 4 caught
            for (;;)
            {
                // the nearest surface
                double D = 1e9, nx = 0, ny = 0;
                var hit = Surface.None;
                if (dx < -1e-9) { double t = -x / dx; if (t < D) { D = t; nx = 1; ny = 0; hit = Surface.Wall; } }
                if (dx > 1e-9) { double t = (W - x) / dx; if (t < D) { D = t; nx = -1; ny = 0; hit = Surface.Wall; } }
                if (dy < -1e-9) { double t = -y / dy; if (t < D) { D = t; nx = 0; ny = 1; hit = Surface.Roof; } }
                if (dy > 1e-9) { double t = (H - y) / dy; if (t < D) { D = t; nx = 0; ny = -1; hit = Surface.Floor; } }
                foreach (var k in rocks)
                {
                    double ox = k.c + 0.5 - x, oy = k.r + 0.5 - y, b = ox * dx + oy * dy, c = ox * ox + oy * oy - Rock * Rock, q = b * b - c;
                    if (b <= 0 || q <= 0) continue;
                    double t = b - Math.Sqrt(q);
                    if (t > 1e-6 && t < D) { D = t; nx = (x + dx * t - (k.c + 0.5)) / Rock; ny = (y + dy * t - (k.r + 0.5)) / Rock; hit = Surface.Rock; }
                }
                if (D < 0) D = 0;
                // moths along this piece, nearest first
                near.Clear();
                foreach (var m in moths)
                {
                    double ox = m.c + 0.5 - x, oy = m.r + 0.5 - y, t = ox * dx + oy * dy;
                    if (t < 0) t = 0;
                    if (t > D) t = D;
                    double ex = ox - dx * t, ey = oy - dy * t;
                    if (ex * ex + ey * ey <= R * R) near.Add(new Near { m = m, t = t });
                }
                near.Sort((a, b) => a.t != b.t ? a.t.CompareTo(b.t) : a.m.id.CompareTo(b.m.id));
                var leg = new Leg { x0 = x, y0 = y, x1 = x + dx * D, y1 = y + dy * D, len = D, mult = mult, hit = hit };
                res.legs.Add(leg);
                foreach (var n in near)
                {
                    var m = n.m;
                    state.TryGetValue(m.id, out int s);
                    if (s == 4) continue;
                    var h = new Hit { id = m.id, leg = res.legs.Count - 1, t = n.t, kind = HitKind.Startle, mult = mult };
                    if (bounces == 0)
                    {
                        if (Has(Trait.Fur) || s == 1) continue;
                        state[m.id] = 1;
                    }
                    else if (m.tail && s < 2) { state[m.id] = 2 + res.legs.Count * 10; h.kind = HitKind.Tail; }
                    else
                    {
                        if (s >= 10 && s / 10 == res.legs.Count) continue;   // the decoy went on this very piece
                        state[m.id] = 4;
                        h.kind = HitKind.Catch;
                        h.food = FoodOf(m) * mult;
                        res.food += h.food;
                        res.caught++;
                        if (m.fuzzy && left > 0) left--;
                    }
                    res.hits.Add(h);
                }
                if (left <= 0) { leg.hit = Surface.End; break; }
                left--; bounces++;
                int add = 1;
                if (hit == Surface.Floor && Has(Trait.Tail)) add = 2;
                if (hit == Surface.Rock && Has(Trait.Crystal)) add = 3;
                if (bounces == 1 && Has(Trait.Early)) add++;
                mult += add;
                x = leg.x1; y = leg.y1;
                double dot = dx * nx + dy * ny;
                dx -= 2 * dot * nx; dy -= 2 * dot * ny;
                double l2 = Math.Sqrt(dx * dx + dy * dy);
                dx /= l2; dy /= l2;
                x += nx * 1e-7; y += ny * 1e-7;
            }
            // multipliers for the whole call
            if (res.caught >= 4 && Has(Trait.Swarm)) { res.times *= 1.5; res.notes.Add((int)Trait.Swarm); }
            if (calls == 1 && Has(Trait.Eyes)) { res.times *= 2; res.notes.Add((int)Trait.Eyes); }
            if (callsMade == 0 && They(Trait.Eyes)) { res.times *= 0.5; res.notes.Add((int)Trait.Eyes); }
            res.total = (int)Math.Floor(res.food * res.times + 1e-9);
            return res;
        }

        // ------------------------------------------------------------------ making the call
        /// <summary>Eats what the call catches; if the night goes on, the moths climb and a new row arrives.</summary>
        public CallResult Call(double dx, double dy)
        {
            var res = Trace(dx, dy);
            var warned = new List<Moth>();
            foreach (var h in res.hits)
            {
                var m = Find(h.id);
                if (h.kind == HitKind.Startle) { m.alert = true; warned.Add(m); }
                else if (h.kind == HitKind.Tail) m.tail = false;
                else moths.Remove(m);
            }
            if (They(Trait.Ears))
                foreach (var m in warned) foreach (var q in moths) if (q.r == m.r && Math.Abs(q.c - m.c) == 1) q.alert = true;
            food += res.total; score += res.total; eaten += res.caught;
            if (res.total > bestCall) bestCall = res.total;
            calls--; callsMade++;
            if (food >= goal)
            {
                res.done = true;
                res.bonus = calls * 5 * night;
                score += res.bonus;
                if (Has(Trait.Cheeks)) carry = food - goal;
                if (night >= Nights) { over = true; won = true; }
                return res;
            }
            if (calls <= 0) { over = true; return res; }
            ClimbUp(res);
            res.added = AddRow(H - 1);
            return res;
        }

        void ClimbUp(CallResult res)
        {
            int step = They(Trait.Wings) && callsMade % 3 == 0 ? 2 : 1;
            var order = new List<Moth>(moths);
            order.Sort((a, b) => a.r != b.r ? a.r - b.r : a.c - b.c);
            foreach (var m in order)
            {
                int n = step + (m.alert ? 1 : 0) + (m.type == MothType.Gold && They(Trait.Sweet) ? 1 : 0), from = m.r, r = m.r;
                while (n-- > 0)
                {
                    int q = r - 1;
                    while (q >= Top && RockAt(m.c, q)) q--;                  // climbs around a crystal
                    if (q >= Top && MothAt(m.c, q) != null) break;           // waits behind another moth
                    r = q;
                    if (r < Top) break;
                }
                m.alert = false;
                m.r = r;
                var move = new Climb { id = m.id, c = m.c, from = from, to = r };
                if (r < Top) { moths.Remove(m); res.escaped.Add(move); }
                else res.moves.Add(move);
            }
        }

        // ------------------------------------------------------------------ the two cards after a night
        public int[] Offer() => new[] { deck[0], deck[1] };

        /// <summary>Takes card 0 or 1 for the bat. The moths get the other one, and the next night starts.</summary>
        public void Pick(int which)
        {
            var o = Offer();
            deck.RemoveRange(0, 2);
            mine.Add(o[which]);
            theirs.Add(o[1 - which]);
            StartNight();
        }
    }
}
