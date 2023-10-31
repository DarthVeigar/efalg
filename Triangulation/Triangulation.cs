using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Text;
using SkiaSharp;

namespace Triangulation;

class Triangulation {
    private const float EPSILON = 0.0001f;
    private static readonly IEnumerator<string> lines = File.ReadLines("squaresInsideEachOther10000.in").GetEnumerator();

    private static string Next() {
        if (!lines.MoveNext()) throw new Exception();
        return lines.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("triangulation.out");

        Stopwatch stopwatch = Stopwatch.StartNew();
        
        var numOfPolygons = int.Parse(Next());
        var events = new List<Vector2>();
        var segments = new List<LineSegment>();

        for (int i = 0; i < numOfPolygons; i++) {
            var tokens = Next().Split(' ');
            var numOfPoints = int.Parse(tokens[0]);
            Vector2? firstPoint = null;
            Vector2? previousPoint = null;
            for (int j = 0; j < numOfPoints; j++) {
                var coords = tokens[j + 1].Split(',');
                var point = new Vector2(float.Parse(coords[0]), float.Parse(coords[1]));
                events.Add(point);
                if (firstPoint == null) firstPoint = point;
                if (previousPoint != null) {
                    // ignore horizontal lines
                    if (Math.Abs(point.Y - previousPoint.Value.Y) > EPSILON) {
                        segments.Add(new LineSegment(previousPoint.Value, point));
                    }
                }

                previousPoint = point;
            }

            // close the polygon
            if (firstPoint != null && previousPoint != null) {
                // ignore horizontal lines
                if (Math.Abs(firstPoint.Value.Y - previousPoint.Value.Y) > EPSILON) {
                    segments.Add(new LineSegment(previousPoint.Value, firstPoint.Value));
                }
            }
        }

        var triangles = Triangulate(events, segments);

        StringBuilder buffer = new StringBuilder();
        buffer.AppendLine(triangles.Count.ToString());
        foreach (var triangle in triangles) {
            buffer.AppendLine(triangle.ToString());
        }
        
        outp.Write(buffer.ToString());
        
        stopwatch.Stop();
        Console.WriteLine($"Time: {stopwatch.ElapsedMilliseconds}ms");

#if DEBUG
        // Add a little padding to the image because otherwise don't see far right lines
        ExportImage(triangles,
            triangles.Max(triangle => triangle.MaxX()) + 1,
            triangles.Max(triangle => triangle.MaxY() + 1)
        );
        Console.WriteLine("Exported image");
        Console.WriteLine(buffer.ToString());
#endif
    }

    private static List<Triangle> Triangulate(List<Vector2> events, List<LineSegment> segments) {
        // I think just sorting by y axis is enough since we anyways pop all events with the same y axis
        // but just to be safe we sort by x axis as well if y axis are equal
        events.Sort((a, b) => {
            var yComparison = a.Y.CompareTo(b.Y);
            if (yComparison != 0) return yComparison;
            return a.X.CompareTo(b.X);
        });
        // Events need to be sorted by Y axis and then X axis to be safe and then just read in fast
        // // -> Array: popping is O(n) because of shift and sorting is O(n log n) if remember current reading position
        // // -> Queue/LinkedList: popping is O(1) but sorting is O(n log n), BETTER!
        var eventsQueue = new Queue<Vector2>(events);

#if DEBUG
        foreach (var e in events) {
            Console.WriteLine(e);
        }
#endif

        // the hope is that insertion is faster due to locality
        segments.Sort((a, b) => {
            var yComparison = a.Start.Y.CompareTo(b.Start.Y);
            if (yComparison != 0) return yComparison;
            var xStartComparison = a.Start.X.CompareTo(b.Start.X);
            if (xStartComparison != 0) return xStartComparison;
            return a.End.X.CompareTo(b.End.X);
        });
        // Want to quickly get all segments that have a given Y axis
        // Can do the same as with events but we need to sort by Y axis maybe insertion can be faster if then
        // also sorted by X axis if Y axis are equal
        // -> HashMap where key is Y axis, lose additional order in X axis, maybe faster?
        var segmentsQueue = new Queue<LineSegment>(segments);

#if DEBUG
        foreach (var segment in segments) {
            Console.WriteLine(segment);
        }
#endif

        var previousSweepLineHeight = -1f;
        // Active Set of Edges, need to quickly insert, and remove edges while keeping the order
        // but also need to read in pairs in order
        // -> Self balancing binary tree but probably only worth it if we have a lot of edges
        var activeSet = new SortedSet<LineSegment>(new LineSegmentComparer());
        var trapezoids = new List<Trapezoid>();

        while (eventsQueue.Count > 0) {
            var currentEvents = PopEvents(eventsQueue);
            var sweepLineHeight = currentEvents[0].Y;
#if DEBUG
            Console.WriteLine($"SweepLineHeight: {sweepLineHeight}");
            Console.WriteLine($"ActiveSet: {string.Join(", ", activeSet)}");
#endif
            Debug.Assert(
                currentEvents.All(e => Math.Abs(e.Y - sweepLineHeight) < EPSILON),
                "make sure all events have the same Y axis"
            );
            Debug.Assert(
                currentEvents.OrderBy(e => e.X).SequenceEqual(currentEvents),
                "make sure currentEvents are sorted by X axis"
            );
            Debug.Assert(
                activeSet.Count % 2 == 0,
                $"activeSet should always have pairs of segments was {activeSet.Count}"
            );

            var enumerator = activeSet.GetEnumerator();
            while (enumerator.MoveNext()) {
                var segmentA = enumerator.Current;
                enumerator.MoveNext();
                var segmentB = enumerator.Current;

                trapezoids.Add(new Trapezoid(
                    GetHorizontalCutPoint(segmentA, previousSweepLineHeight),
                    GetHorizontalCutPoint(segmentB, previousSweepLineHeight),
                    GetHorizontalCutPoint(segmentA, sweepLineHeight),
                    GetHorizontalCutPoint(segmentB, sweepLineHeight)
                ));
            }

            enumerator.Dispose(); // no idea why but IDE says so

            previousSweepLineHeight = sweepLineHeight;
            RemoveEndingSegments(activeSet, sweepLineHeight);
            AddStartingSegments(activeSet, segmentsQueue, sweepLineHeight);
        }

        // doing this at the end rather on each loop is maybe kinder to branch prediction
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

    private static void RemoveEndingSegments(SortedSet<LineSegment> activeSet, float y) {
        // remove all segments that end at the current y axis
        // walks the tree to find them and then removes them
        activeSet.RemoveWhere(segment => Math.Abs(segment.End.Y - y) < EPSILON);
    }

    private static void AddStartingSegments(SortedSet<LineSegment> activeSet, Queue<LineSegment> segments, float y) {
        Debug.Assert(segments.ToList().OrderBy(segment => segment.Start.Y).SequenceEqual(segments.ToList()),
            "make sure segments are first sorted by Y axis"
        );
        while (segments.Count > 0 && Math.Abs(segments.Peek().Start.Y - y) < EPSILON) {
            activeSet.Add(segments.Dequeue());
        }
    }

    private static List<Vector2> PopEvents(Queue<Vector2> events) {
        // returns all events with the same Y axis 
        var result = new List<Vector2>();
        var head = events.Dequeue();
        result.Add(head);

        while (events.Count > 0 && Math.Abs(events.Peek().Y - head.Y) < EPSILON) {
            result.Add(events.Dequeue());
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

    // A triangle has the same start x so we in that case also sort by end x
    private class LineSegmentComparer : IComparer<LineSegment> {
        public int Compare(LineSegment a, LineSegment b) {
            // A triangle has the same start x so we in that case also sort by end x
            var startComparison = a.Start.X.CompareTo(b.Start.X);
            if (startComparison != 0) return startComparison;
            return a.End.X.CompareTo(b.End.X);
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