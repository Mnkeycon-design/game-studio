// Echo Supper - draws lines, dashes and arcs as one uGUI mesh, so the whole call (trail, wave front, aim line)
// costs a single draw call however many times it bounces. Points are frame pixels: x right, y down from the top left.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EchoSupper
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class EchoRibbon : MaskableGraphic
    {
        struct Seg { public Vector2 a, b; public float wa, wb; public Color32 ca, cb; }
        readonly List<Seg> segs = new List<Seg>();

        public void Clear() { if (segs.Count == 0) return; segs.Clear(); SetVerticesDirty(); }

        public void Line(Vector2 a, Vector2 b, float width, Color from, Color to)
        {
            segs.Add(new Seg { a = a, b = b, wa = width, wb = width, ca = from, cb = to });
            SetVerticesDirty();
        }
        public void Line(Vector2 a, Vector2 b, float width, Color c) => Line(a, b, width, c, c);

        /// <summary>A dashed line that crawls forward as offset grows.</summary>
        public void Dashes(Vector2 a, Vector2 b, float width, float dash, float gap, float offset, Color from, Color to)
        {
            float len = Vector2.Distance(a, b);
            if (len < 1f) return;
            Vector2 d = (b - a) / len;
            float step = dash + gap;
            for (float s = Mathf.Repeat(offset, step) - step; s < len; s += step)
            {
                float s0 = Mathf.Max(0f, s), s1 = Mathf.Min(len, s + dash);
                if (s1 <= s0) continue;
                Line(a + d * s0, a + d * s1, width, Color.Lerp(from, to, s0 / len), Color.Lerp(from, to, s1 / len));
            }
        }

        /// <summary>Part of a circle, centred on an angle (radians, y down).</summary>
        public void Arc(Vector2 centre, float radius, float angle, float halfSpan, float width, Color c)
        {
            const int n = 10;
            Vector2 last = Vector2.zero;
            for (int i = 0; i <= n; i++)
            {
                float a = angle - halfSpan + 2f * halfSpan * i / n;
                var p = centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                if (i > 0) Line(last, p, width, c);
                last = p;
            }
        }

        static Vector2 Local(Vector2 p) => new Vector2(p.x - 540f, 960f - p.y);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            foreach (var s in segs)
            {
                Vector2 a = Local(s.a), b = Local(s.b), d = b - a;
                float len = d.magnitude;
                d = len > 0.001f ? d / len : Vector2.right;
                var n = new Vector2(-d.y, d.x);
                int i = vh.currentVertCount;
                float ra = s.wa * 0.5f, rb = s.wb * 0.5f;
                // body
                Vert(vh, a + n * ra, s.ca); Vert(vh, a - n * ra, s.ca); Vert(vh, b - n * rb, s.cb); Vert(vh, b + n * rb, s.cb);
                vh.AddTriangle(i, i + 1, i + 2);
                vh.AddTriangle(i, i + 2, i + 3);
                // round ends, two triangles each: enough at these widths
                Vert(vh, a - d * ra + n * ra * 0.45f, s.ca); Vert(vh, a - d * ra - n * ra * 0.45f, s.ca);
                Vert(vh, b + d * rb - n * rb * 0.45f, s.cb); Vert(vh, b + d * rb + n * rb * 0.45f, s.cb);
                vh.AddTriangle(i, i + 4, i + 5); vh.AddTriangle(i, i + 5, i + 1);
                vh.AddTriangle(i + 2, i + 6, i + 7); vh.AddTriangle(i + 2, i + 7, i + 3);
            }
        }

        static void Vert(VertexHelper vh, Vector2 p, Color32 c) => vh.AddVert(p, c, Vector4.zero);
    }
}
