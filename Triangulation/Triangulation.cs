using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using SkiaSharp;

namespace Triangulation;

class Triangulation {
    private const float Epsilon = 0.0001f;
    private static readonly IEnumerator<string> lines = File.ReadLines("triangulation.in").GetEnumerator();

    private static string Next() {
        if (!lines.MoveNext()) throw new Exception();
        return lines.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("triangulation.out");

        var numOfPolygons = int.Parse(Next());
        var polygons = new List<Polygon>();

        for (int i = 0; i < numOfPolygons; i++) {
            var polygon = new Polygon();
            var tokens = Next().Split(' ');
            var numOfPoints = int.Parse(tokens[0]);
            for (int j = 0; j < numOfPoints; j++) {
                var coords = tokens[j + 1].Split(',');
                polygon.Points.Add(new Vector2(float.Parse(coords[0]), float.Parse(coords[1])));
            }

            polygons.Add(polygon);

            for (int j = 0; j < numOfPoints; j++) {
                var start = polygon.Points[j];
                var end = polygon.Points[(j + 1) % numOfPoints];
                // ignore horizontal lines
                if (Math.Abs(start.Y - end.Y) < Epsilon) continue;
                polygon.Segments.Add(new LineSegment(start, end));
            }
        }

#if DEBUG
        foreach (var polygon in polygons) {
            Console.WriteLine(polygon);
        }
#endif

        var triangles = Triangulate(polygons);

        outp.WriteLine(triangles.Count);
        foreach (var triangle in triangles) {
            outp.WriteLine(triangle);
        }

#if DEBUG
        Console.WriteLine($"{triangles.Count}");
        foreach (var triangle in triangles) {
            Console.WriteLine(triangle);
        }

        // Add a little padding to the image
        ExportImage(triangles,
            triangles.Max(triangle => triangle.MaxX()) + 1,
            triangles.Max(triangle => triangle.MaxY() + 1)
        );
#endif
    }

    private static List<Triangle> Triangulate(List<Polygon> polygons) {
        // DataStructure Requirements:
        // - Active Set of Edges, need to quickly insert in a sorted order by x axis first start then end
        // - For a given Event quickly get the edges associated with it in outgoing and incoming

        // - Events need to be sorted by Y axis and then X axis once and then just read in

        var events = new List<Vector2>();
        foreach (var polygon in polygons) {
            foreach (var point in polygon.Points) {
                events.Add(point);
            }
        }

        SortEvents(events);

        var segments = new List<LineSegment>();
        foreach (var polygon in polygons) {
            segments.AddRange(polygon.Segments);
        }

#if DEBUG
        foreach (var segment in segments) {
            Console.WriteLine(segment);
        }
#endif

        var previousSweepLineHeight = -1f;
        var activeSet = new List<LineSegment>();
        var trapezoids = new List<Trapezoid>();

        while (events.Count > 0) {
            var currentEvents = PopEvents(events);
            var sweepLineHeight = currentEvents[0].Y;
            Debug.Assert(
                currentEvents.All(e => Math.Abs(e.Y - sweepLineHeight) < Epsilon),
                "make sure all events have the same Y axis"
            );
            Debug.Assert(
                currentEvents.OrderBy(e => e.X).SequenceEqual(currentEvents),
                "make sure currentEvents are sorted by X axis"
            );
            Debug.Assert(
                activeSet.Count % 2 == 0,
                "activeSet should always have pairs of segments"
            );

#if DEBUG
            Console.WriteLine($"SweepLineHeight: {sweepLineHeight}");
            Console.WriteLine($"ActiveSet: {string.Join(", ", activeSet)}");
#endif

            for (int i = 0; i < activeSet.Count; i += 2) {
                var segmentA = activeSet[i];
                var segmentB = activeSet[i + 1];

                trapezoids.Add(new Trapezoid(
                    GetHorizontalCutPoint(segmentA, previousSweepLineHeight),
                    GetHorizontalCutPoint(segmentB, previousSweepLineHeight),
                    GetHorizontalCutPoint(segmentA, sweepLineHeight),
                    GetHorizontalCutPoint(segmentB, sweepLineHeight)
                ));
            }

            previousSweepLineHeight = sweepLineHeight;
            RemoveEndingSegments(activeSet, sweepLineHeight);
            AddStartingSegments(activeSet, segments, sweepLineHeight);
        }

        return SplitTrapezoidsToTriangles(trapezoids);
    }

    private static List<Triangle> SplitTrapezoidsToTriangles(List<Trapezoid> trapezoids) {
        var triangles = new List<Triangle>();

        foreach (var trapezoid in trapezoids) {
            // trapezoid is a triangle
            if (trapezoid.TopLeft == trapezoid.TopRight) {
                triangles.Add(new Triangle(trapezoid.TopLeft, trapezoid.BottomRight, trapezoid.BottomLeft));
            }
            // trapezoid is a upside down triangle
            else if (trapezoid.BottomLeft == trapezoid.BottomRight) {
                triangles.Add(new Triangle(trapezoid.TopLeft, trapezoid.TopRight, trapezoid.BottomLeft));
            }
            else {
                triangles.Add(new Triangle(trapezoid.TopLeft, trapezoid.TopRight, trapezoid.BottomRight));
                triangles.Add(new Triangle(trapezoid.TopLeft, trapezoid.BottomRight, trapezoid.BottomLeft));
            }
        }

        return triangles;
    }

    private static Vector2 GetHorizontalCutPoint(LineSegment segmentA, float y) {
        var x = segmentA.Start.X + (y - segmentA.Start.Y) * (segmentA.End.X - segmentA.Start.X) /
            (segmentA.End.Y - segmentA.Start.Y);
        return new Vector2(x, y);
    }

    private static void RemoveEndingSegments(List<LineSegment> activeSet, float y) {
        for (int i = activeSet.Count - 1; i >= 0; i--) {
            if (Math.Abs(activeSet[i].End.Y - y) < Epsilon) {
                activeSet.RemoveAt(i);
            }
        }

        SortActiveSet(activeSet);
    }


    private static void AddStartingSegments(List<LineSegment> activeSet, List<LineSegment> segments, float y) {
        foreach (var segment in segments) {
            if (Math.Abs(segment.Start.Y - y) < Epsilon) {
                activeSet.Add(segment);
            }
        }

        SortActiveSet(activeSet);
    }

    private static void SortEvents(List<Vector2> events) {
        events.Sort((a, b) => {
            var yComparison = a.Y.CompareTo(b.Y);
            if (yComparison != 0) return yComparison;
            return a.X.CompareTo(b.X);
        });
    }

    private static void SortActiveSet(List<LineSegment> activeSet) {
        activeSet.Sort((a, b) => {
            var startComparison = a.Start.X.CompareTo(b.Start.X);
            if (startComparison != 0) return startComparison;
            return a.End.X.CompareTo(b.End.X);
        });
    }

    private static List<Vector2> PopEvents(List<Vector2> events) {
        // returns all events with the same Y axis 
        var result = new List<Vector2>();
        var head = events[0];
        events.RemoveAt(0);
        result.Add(head);

        while (events.Count > 0 && Math.Abs(events[0].Y - head.Y) < Epsilon) {
            result.Add(events[0]);
            events.RemoveAt(0);
        }

        return result;
    }
    
    static void ExportImage(List<Triangle> triangles, int width, int height) {
        Console.WriteLine($"Exporting image {width}x{height}");
        var bitmap = new SKBitmap(width, height);
        var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Black);

        var paint = new SKPaint() {
            Color = SKColors.LawnGreen,
            StrokeWidth = 1
        };

        foreach (var triangle in triangles) {
            canvas.DrawLine(triangle.A.X, triangle.A.Y, triangle.B.X, triangle.B.Y, paint);
            canvas.DrawLine(triangle.B.X, triangle.B.Y, triangle.C.X, triangle.C.Y, paint);
            canvas.DrawLine(triangle.C.X, triangle.C.Y, triangle.A.X, triangle.A.Y, paint);
        }

        var fs = new SKFileWStream("triangulation.png");
        bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
    }
    
    private class Polygon {
        public List<Vector2> Points { get; } = new List<Vector2>();
        public List<LineSegment> Segments { get; } = new List<LineSegment>();

        public override string ToString() {
            return string.Join("->", Points);
        }
    }

    private class LineSegment {
        public Vector2 Start { get; }
        public Vector2 End { get; }

        public LineSegment(Vector2 start, Vector2 end) {
            // always want to be above the end
            if (start.Y > end.Y) {
                Start = end;
                End = start;
            }
            else {
                Start = start;
                End = end;
            }
        }

        public override string ToString() {
            return $"Seg[{Start}->{End}]";
        }
    }

    private class Trapezoid {
        public Vector2 TopLeft { get; }
        public Vector2 TopRight { get; }
        public Vector2 BottomLeft { get; }
        public Vector2 BottomRight { get; }

        public Trapezoid(Vector2 topLeft, Vector2 topRight, Vector2 bottomLeft, Vector2 bottomRight) {
            TopLeft = topLeft;
            TopRight = topRight;
            BottomLeft = bottomLeft;
            BottomRight = bottomRight;
        }
    }

    private class Triangle {
        public Vector2 A { get; }
        public Vector2 B { get; }
        public Vector2 C { get; }

        public Triangle(Vector2 a, Vector2 b, Vector2 c) {
            A = a;
            B = b;
            C = c;
        }

        public override string ToString() {
            return $"{A.X},{A.Y} {B.X},{B.Y} {C.X},{C.Y}";
        }

        public int MaxX() {
            return (int)Math.Ceiling(Math.Max(A.X, Math.Max(B.X, C.X)));
        }

        public int MaxY() {
            return (int)Math.Ceiling(Math.Max(A.Y, Math.Max(B.Y, C.Y)));
        }
    }
}