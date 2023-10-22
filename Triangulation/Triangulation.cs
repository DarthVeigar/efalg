using System.Diagnostics;
using System.Numerics;

class Triangulation
{
    private const float EPSILON = 0.0001f;
    private static readonly IEnumerator<string> lines = File.ReadLines("rectangle.in").GetEnumerator();

    private static string Next()
    {
        if (!lines.MoveNext()) throw new Exception();
        return lines.Current;
    }

    static void Main()
    {
        var numOfPolygons = int.Parse(Next());

        var polygons = new List<Polygon>();
                 
        for (int i = 0; i < numOfPolygons; i++)
        {
            var polygon = new Polygon();
            var tokens = Next().Split(' ');
            var numOfPoints = int.Parse(tokens[0]);
            for (int j = 0; j < numOfPoints; j++)
            {
                var coords = tokens[j + 1].Split(',');
                polygon.Points.Add(new Vector2(float.Parse(coords[0]), float.Parse(coords[1])));
            }

            polygons.Add(polygon);

            for (int j = 0; j < numOfPoints; j++)
            {
                var start = polygon.Points[j];
                var end = polygon.Points[(j + 1) % numOfPoints];
                // ignore horizontal lines
                if (Math.Abs(start.Y - end.Y) < EPSILON) continue;
                polygon.Segments.Add(new LineSegment(start, end));
            }
        }

#if DEBUG
        foreach (var polygon in polygons)
        {
            Console.WriteLine(polygon);
        }
#endif

        var triangles = Triangulate(polygons);
        
#if DEBUG
        foreach (var triangle in triangles)
        {
            Console.WriteLine(triangle);
        }
#endif 
    }

    private static List<Triangle> Triangulate(List<Polygon> polygons)
    {
        // DataStrucuture Requirements:
        // - Active Set of Edges, need to quickly insert in a sorted order
        // - For a given Event quickly get the edges associated with it in outgoing and incoming
        // Smells like an adjacency list
        // - Events need to be sorted by Y axis once and then just read in
        
        var events = new List<Vector2>();
        foreach (var polygon in polygons)
        {
            foreach (var point in polygon.Points)
            {
                events.Add(point);
            }
        }

        events = events.OrderBy(e => e.Y).ThenBy(e => e.X).ToList();

        var segments = new List<LineSegment>();
        foreach (var polygon in polygons)
        {
            segments.AddRange(polygon.Segments);
        }

#if DEBUG
        foreach (var segment in segments)
        {
            Console.WriteLine(segment);
        }
#endif

        var previousEvents = new List<Vector2>();
        var activeSet = new List<LineSegment>();
        var triangles = new List<Triangle>();

        while (events.Count > 0)
        {
            var currentEvents = PopEvents(events);
            var sweepLineHeight = currentEvents[0].Y;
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
                "activeSet should always have pairs of segments"
            );

            // first sweep line
            if (previousEvents.Count == 0)
            {
                previousEvents = currentEvents;
                // add all outgoing edges to activeSet while maintaining sorted order by X axis
                foreach (var e in currentEvents)
                {
                    AddStartingSegments(activeSet, e, segments);
                }
            }
            else
            {
                // TODO what if triangle is next to a rectangle?
                // im skipping creating a trapez for now and just outputting the triangles
                // if there is only one previous event, then we can only output one triangle
                if (previousEvents.Count == 1)
                {
                    var previousEvent = previousEvents[0];
                    Debug.Assert(
                        activeSet.Count == 2,
                        "there should only be two segments in the active set because an event can only have two outgoing edges"
                    );
                    var segmentA = activeSet[0];
                    var segmentB = activeSet[1];

                    triangles.Add(new Triangle(previousEvent, GetHorizontalCutPoint(segmentA, sweepLineHeight),
                        GetHorizontalCutPoint(segmentB, sweepLineHeight)));
                }
                else
                {
                    // for each pair of points in previousEvents, output a triangle
                    for (int i = 0; i < activeSet.Count; i += 2)
                    {
                        var pointA = previousEvents[i];
                        var pointB = previousEvents[i + 1];
                        var segmentA = activeSet[i];
                        var segmentB = activeSet[i+1];
                        // TODO want to create these triangles in clockwise order?
                        triangles.Add(new Triangle(pointA, GetHorizontalCutPoint(segmentB, sweepLineHeight),
                            GetHorizontalCutPoint(segmentA, sweepLineHeight)));
                        triangles.Add(new Triangle(pointB, GetHorizontalCutPoint(segmentB, sweepLineHeight),
                            GetHorizontalCutPoint(segmentA, sweepLineHeight)));
                    }
                }

                foreach (var currentEvent in currentEvents)
                {
                    RemoveEndingSegments(activeSet, currentEvent);
                }

                foreach (var currentEvent in currentEvents)
                {
                    AddStartingSegments(activeSet, currentEvent, segments);
                }

                previousEvents = currentEvents;
            }
        }

        return triangles;
    }

    private static Vector2 GetHorizontalCutPoint(LineSegment segmentA, float y)
    {
        var x = segmentA.Start.X + (y - segmentA.Start.Y) * (segmentA.End.X - segmentA.Start.X) / (segmentA.End.Y - segmentA.Start.Y);
        return new Vector2(x, y);
    }

    private static void RemoveEndingSegments(List<LineSegment> activeSet, Vector2 point)
    {
        for (int i = activeSet.Count - 1; i >= 0; i--)
        {
            if (activeSet[i].End == point)
            {
                activeSet.RemoveAt(i);
            }
        }

        SortActiveSet(activeSet);
    }


    private static void AddStartingSegments(List<LineSegment> activeSet, Vector2 point, List<LineSegment> segments)
    {
        var startingSegments = new List<LineSegment>();
        foreach (var segment in segments)
        {
            if (segment.Start == point)
            {
                startingSegments.Add(segment);
            }
        }

        activeSet.AddRange(startingSegments);
        SortActiveSet(activeSet);
    }

    private static void SortActiveSet(List<LineSegment> activeSet)
    {
        activeSet = activeSet.OrderBy(e => e.Start.X).ToList();
    }

    private static List<Vector2> PopEvents(List<Vector2> events)
    {
        // returns all events with the same Y axis 
        var result = new List<Vector2>();
        var head = events[0];
        events.RemoveAt(0);
        result.Add(head);

        while (events.Count > 0 && Math.Abs(events[0].Y - head.Y) < EPSILON)
        {
            result.Add(events[0]);
            events.RemoveAt(0);
        }

        return result;
    }

    // TODO will probably not need this
    private class Polygon
    {
        public List<Vector2> Points { get; } = new List<Vector2>();
        public List<LineSegment> Segments { get; } = new List<LineSegment>();

        public override string ToString()
        {
            return string.Join("->", Points);
        }
    }

    private class LineSegment
    {
        public Vector2 Start { get; }
        public Vector2 End { get; }

        public LineSegment(Vector2 start, Vector2 end)
        {
            // always want to be above the end
            if (start.Y > end.Y)
            {
                Start = end;
                End = start;
            }
            else
            {
                Start = start;
                End = end;
            }
        }

        public override string ToString()
        {
            return $"Seg[{Start}->{End}]";
        }
    }

    private class Triangle
    {
        public Vector2 A { get; }
        public Vector2 B { get; }
        public Vector2 C { get; }

        public Triangle(Vector2 a, Vector2 b, Vector2 c)
        {
            A = a;
            B = b;
            C = c;
        }
        
        public override string ToString()
        {
            return $"T[{A}->{B}->{C}]";
        }
    }

    /*
    private class Graph {
        // TODO this needs to be sorted by Y axis -> SortedSet?
        public List<Vertex> Vertices { get; set; }

        public Graph(List<Vertex> vertices) {
            Vertices = vertices;
        }
    }

    // TODO does c# not have vectors? or do I need to implement them myself? Maybe use tuples?

    // TODO Vector exists, so maybe just use an array of lists for incoming, same for outgoing
    private class Vertex {
        public int X { get; set; }
        public int Y { get; set; }

        public List<Vertex> Incoming = new List<Vertex>();
        public List<Vertex> Outgoing = new List<Vertex>();

        public Vertex(int x, int y) {
            X = x;
            Y = y;
        }
    }
    */
}