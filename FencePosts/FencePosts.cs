using System.Globalization;
using System.Numerics;
using System.Xml;

namespace FencePosts;

class FencePosts {
    static readonly IEnumerator<string> inp = File.ReadLines("fenceposts.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    const float EPSILON = 0.00001f;

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("fenceposts.out");

        // 3 <= S <= 500'000
        var S = int.Parse(Next());
        // 0 <= H <= 30'000
        var numOfObstacles = int.Parse(Next());

        // ! Oobo
        var ooboX = int.Parse(Next());
        var ooboY = int.Parse(Next());
        var oobo = new Vector2(ooboX, ooboY);

        // ! read in obstacles
        var obstacles = new List<LineSegment>();
        for (int i = 0; i < numOfObstacles; i++) {
            // 1 <= Pi <= 20
            var numPoints = int.Parse(Next());
            var points = new Vector2[numPoints];
            for (int j = 0; j < numPoints; j++) {
                // 0 <= x, y <= S
                var x = int.Parse(Next());
                var y = int.Parse(Next());
                points[j] = new Vector2(x, y);
            }

            for (int j = 0; j < numPoints; j++) {
                var start = points[j];
                var end = points[(j + 1) % numPoints];
                obstacles.Add(new LineSegment(start, end));
            }
        }

        obstacles = RemoveBackLines(obstacles, oobo);
        
        Console.WriteLine(obstacles.Count);

        foreach (var segment in obstacles) {
            Console.WriteLine($"({segment.Start.X}, {segment.Start.Y}) -> ({segment.End.X}, {segment.End.Y})");
        }

        obstacles = obstacles.OrderBy(obstacle => Vector2.Distance(obstacle.Start, oobo)).ToList();

        // ! generate fence posts
        var fencePosts = new Vector2[4 * S];
        /*
         for (int i = 0; i <= S; i++) {
           fencePosts[i] = new Vector2(i, 0);
           fencePosts[i + S + 1] = new Vector2(i, S);
           }
            for (int i = 1; i < S; i++) {
           fencePosts[i + 2 * S + 1] = new Vector2(0, i);
           fencePosts[i + 3 * S] = new Vector2(S, i);
           }
         */
        // ! changed the order to be clockwise for locality
        // top
        for (int i = 0; i < S; i++) {
            fencePosts[i] = new Vector2(i, 0);
        }

        // right
        for (int i = 0; i < S; i++) {
            fencePosts[i + S] = new Vector2(S, i);
        }

        // bottom
        for (int i = 0; i < S; i++) {
            fencePosts[i + 2 * S] = new Vector2(S - i, S);
        }

        // left
        for (int i = 0; i < S; i++) {
            fencePosts[i + 3 * S] = new Vector2(0, S - i);
        }

        /*
        foreach (var post in fencePosts) {
            Console.WriteLine(post.ToString());
        }
        /*
/*
        var line1 = new LineSegment(oobo, new Vector2(S, S));
        var line2 = new LineSegment(new Vector2(2, 3), new Vector2(4, 2));
        Console.WriteLine(Intersect(line1, line2));
*/
        // TODO can start with obstacles closest to Oobo
        var numVisibleFencePosts = 0;

        LineSegment lastCollidedObstacleLine = null;
        foreach (var fencePost in fencePosts) {
            var visionLine = new LineSegment(oobo, fencePost);
            if (lastCollidedObstacleLine != null && Intersect(visionLine, lastCollidedObstacleLine)) {
                goto nextFencePost;
            }

            foreach (var obstacleLine in obstacles) {
                if (Intersect(visionLine, obstacleLine)) {
                    lastCollidedObstacleLine = obstacleLine;
                    goto nextFencePost;
                }
            }

            numVisibleFencePosts++;
            nextFencePost: ;
        }
#if DEBUG
        Console.WriteLine($"numVisibleFencePosts: {numVisibleFencePosts}");
#endif
        outp.Write(numVisibleFencePosts);
    }

    private static List<LineSegment> RemoveBackLines(List<LineSegment> obstacles, Vector2 oobo) {
        for (int i = obstacles.Count - 1; i >= 0; i--) {
            var obstacle = obstacles[i];
            var area = AreaOfTriangle(obstacle.Start, obstacle.End, oobo);
            if (area > 0) {
                obstacles.RemoveAt(i);
            }
        }

        return obstacles;
    }

    private static bool Intersect(LineSegment a, LineSegment b) {
        Vector2 directionA = a.End - a.Start;
        Vector2 directionB = b.End - b.Start;

        Vector2 AB = a.Start - b.Start;

        float determinant = directionA.X * directionB.Y - directionA.Y * directionB.X;

        // Check if the lines are parallel (determinant is close to zero)
        if (determinant > EPSILON) {
            // Lines are parallel, no intersection
            return false;
        }

        Vector2 startDiff = b.Start - a.Start;

        // Calculate lambda and mu
        float lambda = ((-directionB.Y * AB.X) + (directionB.X * AB.Y)) / determinant;
        float mu = ((-directionA.Y * AB.X) + (directionA.X * AB.Y)) / determinant;

        // Check if the intersection point is within the bounds of both line segments
        if (lambda >= 0f && lambda <= 1f && mu >= 0f && mu <= 1f) {
            return true;
        }

        // Lines do not intersect within the given segments
        return false;
    }

    private static float AreaOfTriangle(Vector2 point1, Vector2 point2, Vector2 point3) {
        return 0.5f * (
            (point1.X * (point2.Y - point3.Y)) +
            (point2.X * (point3.Y - point1.Y)) +
            (point3.X * (point1.Y - point2.Y))
        );
    }

    private class LineSegment {
        public Vector2 Start { get; set; }
        public Vector2 End { get; set; }

        public LineSegment(Vector2 start, Vector2 end) {
            Start = start;
            End = end;
        }
    }
}