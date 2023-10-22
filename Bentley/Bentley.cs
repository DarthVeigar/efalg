using System.Diagnostics;
using System.Numerics;

namespace Bentley;

class Bentley {
    const float EPSILON = 0.0001f;

    public static void Main() {
        
        LineSegment a = new LineSegment() { Start = new Vector2(0, 0), End = new Vector2(2, 2) };
        LineSegment b = new LineSegment() { Start = new Vector2(0, 2), End = new Vector2(2, 0) };
        
        var intersectionPoint = GetIntersectionPoint(a, b);
        if (intersectionPoint != null) Console.WriteLine(intersectionPoint);

        /*
        var segments = new List<LineSegment> {
            new LineSegment() { Start = new Vector2(0, 0), End = new Vector2(2, 2) },
            new LineSegment() { Start = new Vector2(1, 2), End = new Vector2(3, 0) },
            new LineSegment() { Start = new Vector2(4, 2), End = new Vector2(2, 0) },
        };

        // make sure that the start of each segment is left of the end -> O(n)
        foreach (var segment in segments) {
            // TODO what if start and end X are equal, i.e horizontal line?
            Debug.Assert(Math.Abs(segment.Start.X - segment.End.X) < EPSILON);
            if (segment.Start.X > segment.End.X) {
                (segment.Start, segment.End) = (segment.End, segment.Start);
            }
        }

        var events = new List<Event>();
        foreach (var lineSegment in segments) {
            // make sure that the start of each segment is left of the end
            Debug.Assert(lineSegment.Start.X < lineSegment.End.X);
            events.Add(new Event(lineSegment.Start, EventType.Left, lineSegment));
            events.Add(new Event(lineSegment.End, EventType.Right, lineSegment));
        }

        // Sorted by x axis, from left to right, if x axis is equal then sort by y axis
        events = events.OrderBy(e => e.Point.X).ThenBy(e => e.Point.Y).ToList();

        var activeSet = new List<LineSegment>();
        while (events.Count > 0) {
            var currentEvent = RemoveFirstEvent(events);

            switch (currentEvent.Type) {
                case EventType.Left: {
                    var s = currentEvent.Segment;
                    // insert segment s starting at event into activeSet
                    activeSet = InsertSegmentIntoActiveSet(s, activeSet);
                    // find segments r and t directly above and below s in activeSet
                    var indexS = activeSet.IndexOf(s);
                    // r is the segment directly above s in activeSet
                    var r = indexS - 1 >= 0 ? activeSet[indexS - 1] : null;
                    // t is the segment directly below s in activeSet
                    var t = indexS + 1 < activeSet.Count ? activeSet[indexS + 1] : null;
                    // if r and t intersect then remove the corresponding event from the queue
                    if (r != null && t != null) {
                        var intersectionEvent = events.Find(e =>
                            e is IntersectionEvent &&
                            (((IntersectionEvent)e).Segment1 == r && ((IntersectionEvent)e).Segment2 == t)
                            || (((IntersectionEvent)e).Segment1 == t && ((IntersectionEvent)e).Segment2 == r));
                        if (intersectionEvent != null) {
                            events.Remove(intersectionEvent);
                        }
                    }

                    // if s intersects with r or t then insert the corresponding events to the queue
                    if (r != null && r.End.X > currentEvent.Point.X) {
                        var intersectionPoint = GetIntersectionPoint(s, r);
                        var intersectionEvent = new IntersectionEvent(intersectionPoint, r, s);
                        events = InsertIntersectionEvent(intersectionEvent, events);
                    }

                    if (t != null && t.End.X > currentEvent.Point.X) {
                        // TODO is this guaranteed to intersect?
                        var intersectionPoint = GetIntersectionPoint(s, t);
                        if (intersectionPoint != null) {
                            var p = (Vector2)intersectionPoint;
                            var intersectionEvent = new IntersectionEvent(p, t, s);
                            events = InsertIntersectionEvent(intersectionEvent, events);
                        }
                    }

                    break;
                }
                case EventType.Right: {
                    var s = currentEvent.Segment;
                    // find segments r and t directly above and below s in activeSet
                    var indexS = activeSet.IndexOf(s);
                    // r is the segment directly above s in activeSet
                    var r = indexS - 1 >= 0 ? activeSet[indexS - 1] : null;
                    // t is the segment directly below s in activeSet
                    var t = indexS + 1 < activeSet.Count ? activeSet[indexS + 1] : null;
                    // remove segment s ending at event from activeSet
                    Debug.Assert(activeSet.Contains(s));
                    activeSet.Remove(s);
                    // if r and t intersect then insert the corresponding event to the queue
                    // TODO do they need to exist?
                    Debug.Assert(r != null || t != null);
                    if (r != null && t != null) {
                        // TODO is this guaranteed to intersect?
                        Vector2? intersectionPoint = GetIntersectionPoint(r, t);
                        if (intersectionPoint != null) {
                            var p = (Vector2)intersectionPoint;
                            var intersectionEvent = new IntersectionEvent(p, r, t);
                            events = InsertIntersectionEvent(intersectionEvent, events);
                        }
                    }

                    break;
                }
                case EventType.Intersection:
                    // TODO this I don't get
                    break;
            }
        }*/
    }

    private static Vector2? GetIntersectionPoint(LineSegment a, LineSegment b) {
        Vector2 directionA = a.End - a.Start;
        Vector2 directionB = b.End - b.Start;

        float determinant = directionA.X * directionB.Y - directionA.Y * directionB.X;

        // Check if the lines are parallel (determinant is close to zero)
        if (Math.Abs(determinant) > EPSILON) {
            // Lines are parallel, no intersection
            return null;
        }

        Vector2 startDiff = b.Start - a.Start;

        // Calculate lambda and mu
        float lambda = (startDiff.X * directionB.Y - startDiff.Y * directionB.X) / determinant;
        float mu = (startDiff.X * directionA.Y - startDiff.Y * directionA.X) / determinant;

        // Check if the intersection point is within the bounds of both line segments
        if (lambda >= 0f && lambda <= 1f && mu >= 0f && mu <= 1f) {
            // Calculate the intersection point
            Vector2 intersection = a.Start + lambda * directionA;
            return intersection;
        }

        // Lines do not intersect within the given segments
        return null;
    }

    private static List<LineSegment> GetStartingSegments(List<LineSegment> segments, Vector2 point) {
        var startingSegments = new List<LineSegment>();
        foreach (var segment in segments) {
            if (segment.Start == point) {
                startingSegments.Add(segment);
            }
        }

        return startingSegments;
    }

    private static List<LineSegment> GetEndingSegments(List<LineSegment> segments, Vector2 point) {
        var endingSegments = new List<LineSegment>();
        foreach (var segment in segments) {
            if (segment.End == point) {
                endingSegments.Add(segment);
            }
        }

        return endingSegments;
    }

    private static Event RemoveFirstEvent(List<Event> events) {
        var firstEvent = events[0];
        events.RemoveAt(0);
        return firstEvent;
    }

    private static List<Event> InsertIntersectionEvent(IntersectionEvent intersectionEvent, List<Event> events) {
        // TODO this is not very fast
        events.Add(intersectionEvent);
        return events.OrderBy(e => e.Point.X).ThenBy(e => e.Point.Y).ToList();
    }

    private static List<Event> SortEventsByXAxis(List<Event> events) {
        return events.OrderBy(e => e.Point.X).ThenBy(e => e.Point.Y).ToList();
    }

    private static List<LineSegment> InsertSegmentIntoActiveSet(LineSegment segment, List<LineSegment> activeSet) {
        // TODO this is not very fast
        activeSet.Add(segment);
        return SortActiveSetByYAxis(activeSet);
    }

    private static List<LineSegment> SortActiveSetByYAxis(List<LineSegment> activeSet) {
        // Is this correct?
        activeSet.Sort(new LineSegmentComparerByY());
        return activeSet;
    }

    private class LineSegment {
        public Vector2 Start { get; set; }
        public Vector2 End { get; set; }

        public string ToString() {
            return $"Start: {Start}, End: {End}";
        }
    }

    private class LineSegmentComparerByY : IComparer<LineSegment> {
        // want to sort by y axis
        public int Compare(LineSegment a, LineSegment b) {
            // start y is not always smaller than end so we need to check both
            var minAY = Math.Min(a.Start.Y, a.End.Y);
            var minBY = Math.Min(b.Start.Y, b.End.Y);

            // if y axis are equal then sort by x axis
            if (minAY == minBY) {
                var minAX = Math.Min(a.Start.X, a.End.X);
                var minBX = Math.Min(b.Start.X, b.End.X);
                return minAX.CompareTo(minBX);
            }

            return minAY.CompareTo(minBY);
        }
    }

    private class Event {
        public Vector2 Point { get; set; }
        public EventType Type { get; set; }
        public LineSegment Segment { get; set; }

        public Event(Vector2 point, EventType type, LineSegment segment) {
            Point = point;
            Type = type;
            Segment = segment;
        }
    }

    private class IntersectionEvent : Event {
        public LineSegment Segment1 { get; set; }
        public LineSegment Segment2 { get; set; }

        public IntersectionEvent(Vector2 point, LineSegment segment1, LineSegment segment2) : base(point,
            EventType.Intersection, null) {
            Segment1 = segment1;
            Segment2 = segment2;
        }
    }

    private enum EventType {
        Left,
        Right,
        Intersection
    }
}