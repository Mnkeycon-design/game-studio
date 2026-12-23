// Tiffin Rush - the rules. Plain C# with a seeded random generator and no drawing, sound or Unity calls,
// so a day can be replayed and tested. WebPreview/logic.js is the same code in JavaScript.
using System;
using System.Collections.Generic;

namespace TiffinRush
{
    public enum BoxKind { Plain, Double, Golden }
    public enum BikeState { Ready, Away, Sorting }

    [Serializable]
    public class Box
    {
        public int colour, number;
        public BoxKind kind;
        /// <summary>Where it landed on the carrier: -1 far left, 1 far right.</summary>
        public double off;
        /// <summary>A double tiffin pulls the stack harder.</summary>
        public double Weight => kind == BoxKind.Double ? 1.7 : 1.0;
    }

    public class Bike
    {
        public BikeState state;
        public double timer, duration, lean;
        public int stop = -1;
        public readonly List<Box> boxes = new List<Box>();
    }

    /// <summary>Everything a load is worth right now.</summary>
    public class Count
    {
        public int coins, mult = 1, have, need, total;
        public double x = 1;
        public bool met;
        /// <summary>links[i] joins box i to the one below: 1 colour, 2 number, 3 both. adds[i] is the mult it gave.</summary>
        public readonly List<int> links = new List<int>(), adds = new List<int>();
    }
    public struct Landing { public bool fell, full; public int link, add; }
    /// <summary>stamp: 0 none, or 1 to 3 when the neighbourhood's stamp reached a new level.</summary>
    public class Delivery { public Count count; public int stop, stamp; }
    public struct Aim { public bool ok; public int lane; public double off; }

    /// <summary>mulberry32: the same numbers in C# and JavaScript.</summary>
    public class Rng
    {
        uint s;
        public Rng(uint seed) { s = seed; }
        public double Next()
        {
            unchecked
            {
                s += 0x6D2B79F5u;
                uint t = s;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
        public int Int(int n) => (int)Math.Floor(Next() * n);
    }

    /// <summary>One day: up to six trains, three bikes and a queue of lunchboxes.</summary>
    public class RunState
    {
        public const int Max = 8, Lanes = 3, Colours = 4;

        readonly Rng rng;
        readonly List<int> bag = new List<int>();
        public readonly int[] stamps;                  // deliveries that met each neighbourhood's order, all days together
        public readonly bool[] lines = new bool[3];    // railway lines finished before today: small lasting bonuses
        public readonly List<int> help = new List<int>();
        public readonly List<Box> queue = new List<Box>();
        public Bike[] bikes;
        public int[] offer;

        public int train, goal, tips, bonus, score, sent, fed, best, spills, orders;
        public double seconds, time;
        public bool running, over, won, cleared;

        public RunState(uint seed, int[] savedStamps = null)
        {
            rng = new Rng(seed);
            stamps = new int[GameData.Stops.Length];
            if (savedStamps != null) Array.Copy(savedStamps, stamps, Math.Min(stamps.Length, savedStamps.Length));
            for (int l = 0; l < 3; l++) lines[l] = GameData.LineDone(stamps, l);
            NextTrain();
        }

        public bool Has(Help h) => help.Contains((int)h);
        public TrainData Data => GameData.Trains[train - 1];

        void NextTrain()
        {
            train++;
            var d = Data;
            goal = d.goal; tips = 0; bonus = 0;
            seconds = d.seconds + (Has(Help.EarlyStart) ? 8 : 0) + (lines[0] ? 3 : 0);
            time = seconds; running = false; over = false; won = false; cleared = false;
            bikes = new Bike[Lanes];
            for (int i = 0; i < Lanes; i++) bikes[i] = new Bike();
            for (int i = 0; i < Lanes; i++) bikes[i].stop = DrawStop();
            queue.Clear();
            for (int i = 0; i < 3; i++) queue.Add(MakeBox());
        }

        /// <summary>The next neighbourhood from a shuffled bag, never one that another bike is loading for.</summary>
        int DrawStop()
        {
            for (;;)
            {
                if (bag.Count == 0)
                {
                    for (int i = 0; i < GameData.Stops.Length; i++) bag.Add(i);
                    for (int i = bag.Count - 1; i > 0; i--) { int j = rng.Int(i + 1), t = bag[i]; bag[i] = bag[j]; bag[j] = t; }
                }
                int s = bag[bag.Count - 1];
                bag.RemoveAt(bag.Count - 1);
                bool taken = false;
                foreach (var b in bikes) taken |= b.stop == s;
                if (!taken) return s;
            }
        }

        Box MakeBox()
        {
            int c = rng.Int(Has(Help.ThreePaints) ? 3 : Colours);
            int n = Has(Help.NoOnes) ? 2 + rng.Int(5) : 1 + rng.Int(6);
            double r = rng.Next();
            var kind = BoxKind.Plain;
            if (r < Data.heavy) kind = BoxKind.Double; else if (Has(Help.GoldenLids) && r > 1 - 1.0 / 6) kind = BoxKind.Golden;
            return new Box { colour = c, number = n, kind = kind };
        }

        public int Worth(Box b) => (b.number + 4 + (Has(Help.PolishedSteel) ? 4 : 0)) * (b.kind == BoxKind.Double ? 2 : b.kind == BoxKind.Golden ? 3 : 1);

        /// <summary>How far a stack of n boxes may lean before it goes over.</summary>
        public double Limit(int n)
        {
            double k = Data.limit;
            if (Has(Help.WideCarrier)) k *= 1.25;
            if (lines[1]) k *= 1.1;
            return Math.Max(0.28, 1.30 - 0.13 * n) * k;
        }

        public Count CountUp(Bike bike)
        {
            var bx = bike.boxes;
            var r = new Count();
            int cs = 0, ns = 0, dir = 0, maxC = 0, maxN = 0, both = 0, red = 0, sum = 0;
            bool even = true, touching = false;
            for (int i = 0; i < bx.Count; i++)
            {
                var b = bx[i];
                r.coins += Worth(b);
                if (b.number % 2 != 0) even = false;
                if (b.colour == 0) red++;
                sum += b.number;
                int link = 0, add = 0;
                if (i > 0)
                {
                    var p = bx[i - 1];
                    if (p.colour == b.colour) { cs++; link |= 1; add += cs + (Has(Help.ColourSense) ? 1 : 0); touching = true; } else cs = 0;
                    int d = b.number - p.number;
                    if (d == 1 || d == -1) { ns = d == dir ? ns + 1 : 1; dir = d; link |= 2; add += ns + (Has(Help.GoodOrder) ? 1 : 0); } else { ns = 0; dir = 0; }
                    if (link == 3) both++;
                }
                maxC = Math.Max(maxC, cs + 1);
                maxN = Math.Max(maxN, ns + 1);
                r.links.Add(link); r.adds.Add(add);
                r.mult += add;
            }
            int n = bx.Count;
            var s = GameData.Stops[bike.stop];
            switch (s.rule)
            {
                case Order.NumberRun: r.have = maxN; break;
                case Order.ColourRow: r.have = maxC; break;
                case Order.AllEven: r.have = even ? n : 0; break;
                case Order.NoColoursTouching: r.have = touching ? 0 : n; break;
                case Order.SixOnTop: r.have = n > 0 && bx[n - 1].number == 6 ? 1 : 0; break;
                case Order.Straight: r.have = Math.Abs(bike.lean) <= 0.16 ? n : 0; break;
                case Order.RedBoxes: r.have = red; break;
                case Order.Exactly: r.have = n <= s.need ? n : 0; break;
                case Order.AddUp: r.have = sum; break;
                case Order.DoubleMatch: r.have = both; break;
                default: r.have = n; break;
            }
            r.need = s.need;
            r.met = n > 0 && r.have >= s.need;
            r.x = r.met ? s.pays + (Has(Help.KindNotes) ? 1 : 0) : 1;
            r.total = (int)Math.Floor(r.coins * r.mult * r.x + 1e-9);
            return r;
        }

        /// <summary>A flick takes the front box off the queue; Land() puts it on the bike a moment later.</summary>
        public Box Take()
        {
            running = true;
            queue.Add(MakeBox());
            var b = queue[0];
            queue.RemoveAt(0);
            return b;
        }
        public bool Open(int lane) => bikes[lane].state == BikeState.Ready && bikes[lane].boxes.Count < Max;
        public bool WouldFall(int lane, Box box, double off) => Math.Abs(bikes[lane].lean + off * box.Weight) > Limit(bikes[lane].boxes.Count + 1);

        public Landing Land(int lane, Box box, double off)
        {
            var b = bikes[lane];
            box.off = off;
            b.boxes.Add(box);
            b.lean += off * box.Weight;
            if (Math.Abs(b.lean) > Limit(b.boxes.Count)) { spills++; return new Landing { fell = true }; }
            var c = CountUp(b);
            int i = b.boxes.Count - 1;
            return new Landing { link = c.links[i], add = c.adds[i], full = b.boxes.Count >= Max };
        }

        public double AwayTime()
        {
            double t = Data.away;
            if (Has(Help.FastPedals)) t *= 0.67;
            if (lines[2]) t -= 0.5;
            return t;
        }

        /// <summary>After a spill the bike waits while the load is sorted.</summary>
        public void Spill(int lane) { var b = bikes[lane]; b.boxes.Clear(); b.lean = 0; b.state = BikeState.Sorting; b.timer = b.duration = 2.6; }

        public Delivery Send(int lane)
        {
            var b = bikes[lane];
            if (b.state != BikeState.Ready || b.boxes.Count == 0) return null;
            var c = CountUp(b);
            var d = new Delivery { count = c, stop = b.stop };
            if (c.met)
            {
                int was = GameData.StampLevel(stamps[b.stop]);
                stamps[b.stop]++; orders++;
                if (GameData.StampLevel(stamps[b.stop]) > was) d.stamp = GameData.StampLevel(stamps[b.stop]);
            }
            tips += c.total; score += c.total; sent++; fed += b.boxes.Count;
            best = Math.Max(best, c.total);
            b.boxes.Clear(); b.lean = 0; b.state = BikeState.Away; b.timer = b.duration = AwayTime();
            return d;
        }

        /// <summary>Moves the clock, which waits for the first flick of each train. back gets the lanes whose bikes returned.</summary>
        public void Tick(double dt, List<int> back)
        {
            back.Clear();
            if (!running) return;
            time = Math.Max(0, time - dt);
            for (int i = 0; i < Lanes; i++)
            {
                var b = bikes[i];
                if (b.state == BikeState.Ready) continue;
                b.timer -= dt;
                if (b.timer > 0) continue;
                bool away = b.state == BikeState.Away;
                b.timer = 0; b.state = BikeState.Ready;
                if (away) b.stop = DrawStop();
                back.Add(i);
            }
        }

        /// <summary>Closes the train. Seconds left over become a bonus.</summary>
        public void Finish()
        {
            running = false;
            cleared = tips >= goal;
            if (!cleared) { over = true; return; }
            bonus = (int)Math.Floor(time) * 5 * train;
            score += bonus;
            if (train >= GameData.Trains.Length) { over = true; won = true; }
        }

        public int[] Deal()
        {
            var left = new List<int>();
            for (int i = 0; i < GameData.Helps.Length; i++) if (!help.Contains(i)) left.Add(i);
            offer = new int[3];
            for (int i = 0; i < 3; i++) { int k = rng.Int(left.Count); offer[i] = left[k]; left.RemoveAt(k); }
            return offer;
        }
        public void Pick(int k) { help.Add(offer[k]); offer = null; NextTrain(); }

        /// <summary>A flick is a direction: dx, dy in frame pixels from where the finger went down (dy negative is up).</summary>
        public static Aim AimAt(double dx, double dy)
        {
            if (dy > -40) return default(Aim);
            double x = GameData.HomeX + dx / -dy * GameData.Reach;
            int lane = 0;
            for (int i = 1; i < Lanes; i++) if (Math.Abs(x - GameData.LaneX[i]) < Math.Abs(x - GameData.LaneX[lane])) lane = i;
            double d = Math.Max(-1, Math.Min(1, (x - GameData.LaneX[lane]) / 180.0));
            return new Aim { ok = true, lane = lane, off = Math.Sign(d) * Math.Pow(Math.Abs(d), 1.5) };   // gentle near the middle, honest at the edges
        }
    }
}
