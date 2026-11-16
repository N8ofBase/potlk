using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightKeeper.Game.Map.Prototype
{
    /// <summary>
    /// Paints SVG-style shapes (polygons, circles, ellipses, rects, strokes) into one vertex-colored mesh, in call
    /// order, like an SVG painter. Coordinates are SVG pixels (y down); <see cref="PxPerUnit"/> maps them to world units.
    /// Fills use fan triangulation, so polygons must be convex (all the prototype's shapes are).
    /// </summary>
    public sealed class SvgPainter
    {
        public float PxPerUnit = 30f;
        readonly List<Vector3> verts = new List<Vector3>();
        readonly List<Color> cols = new List<Color>();
        readonly List<int> tris = new List<int>();

        Vector3 W(Vector2 p) => new Vector3(p.x / PxPerUnit, -p.y / PxPerUnit, 0);

        public static Color Hex(string hex, float opacity = 1f)
        {
            if (!ColorUtility.TryParseHtmlString(hex, out var c)) throw new ArgumentException("bad color " + hex);
            c.a *= opacity;
            return c;
        }

        public void Polygon(IReadOnlyList<Vector2> pts, Color fill)
        {
            int b = verts.Count;
            foreach (var p in pts) { verts.Add(W(p)); cols.Add(fill); }
            for (int i = 1; i < pts.Count - 1; i++) { tris.Add(b); tris.Add(b + i); tris.Add(b + i + 1); }
        }

        /// <summary>Polyline or closed outline as quads, with small square joins (fine at these widths).</summary>
        public void Stroke(IReadOnlyList<Vector2> pts, bool closed, float width, Color color)
        {
            int n = pts.Count, segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++) Segment(pts[i], pts[(i + 1) % n], width, color, true);
        }

        public void Segment(Vector2 a, Vector2 b, float width, Color color, bool extendEnds = false)
        {
            var d = (b - a).normalized; var nrm = new Vector2(-d.y, d.x) * (width / 2);
            if (extendEnds) { a -= d * (width / 2); b += d * (width / 2); }
            Polygon(new[] { a + nrm, b + nrm, b - nrm, a - nrm }, color);
        }

        public static Vector2[] EllipsePts(float cx, float cy, float rx, float ry, int n = 28)
        {
            var p = new Vector2[n];
            for (int i = 0; i < n; i++) { float t = Mathf.PI * 2 * i / n; p[i] = new Vector2(cx + rx * Mathf.Cos(t), cy + ry * Mathf.Sin(t)); }
            return p;
        }

        public void Ellipse(float cx, float cy, float rx, float ry, Color? fill, Color? stroke = null, float strokeW = 1)
        {
            var p = EllipsePts(cx, cy, rx, ry);
            if (fill.HasValue) Polygon(p, fill.Value);
            if (stroke.HasValue) Stroke(p, true, strokeW, stroke.Value);
        }

        public void Circle(float cx, float cy, float r, Color? fill, Color? stroke = null, float strokeW = 1) => Ellipse(cx, cy, r, r, fill, stroke, strokeW);

        public void Rect(float x, float y, float w, float h, Color fill, Color? stroke = null, float strokeW = 1)
        {
            var p = new[] { new Vector2(x, y), new Vector2(x + w, y), new Vector2(x + w, y + h), new Vector2(x, y + h) };
            Polygon(p, fill);
            if (stroke.HasValue) Stroke(p, true, strokeW, stroke.Value);
        }

        public void Shape(Vector2[] pts, Color? fill, Color? stroke = null, float strokeW = 1)
        {
            if (fill.HasValue) Polygon(pts, fill.Value);
            if (stroke.HasValue) Stroke(pts, true, strokeW, stroke.Value);
        }

        /// <summary>Quadratic Bézier sampled into points (for paths with q/t commands).</summary>
        public static IEnumerable<Vector2> Quad(Vector2 a, Vector2 ctrl, Vector2 b, int n = 10)
        {
            for (int i = 1; i <= n; i++) { float t = i / (float)n, u = 1 - t; yield return u * u * a + 2 * u * t * ctrl + t * t * b; }
        }

        public Mesh ToMesh(Mesh mesh = null)
        {
            mesh = mesh ? mesh : new Mesh { name = "SvgPainter" };
            mesh.Clear();
            mesh.indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            // SVG colors are sRGB; in a Linear project, vertex colors are read as linear, so convert or they wash out.
            bool linear = QualitySettings.activeColorSpace == ColorSpace.Linear;
            var outCols = new List<Color>(cols.Count);
            foreach (var c in cols) outCols.Add(linear ? new Color(Mathf.GammaToLinearSpace(c.r), Mathf.GammaToLinearSpace(c.g), Mathf.GammaToLinearSpace(c.b), c.a) : c);
            mesh.SetVertices(verts); mesh.SetColors(outCols); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
