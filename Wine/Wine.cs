//code by george.rowlands@students.fhnw.ch

using System.Globalization;

class Wine {
    static readonly IEnumerator<string> inp = File.ReadLines("wine.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("wine.out");
        /*
        2 ≤ n ≤ 100'000, number of intersections
        1 ≤ e ≤ 1'000'000, number of minutes until the party starts

        following n lines each describe an intersection.
        Every description starts with m, the number of roads connected to the intersection.
        Following are m triples, each containing three integers:
           j ≤ 100'000, the index of the other connected intersection
           l ≤ 10'000, the maximum load the connecting road can bear, in tons
           t ≤ 100, the number of minutes it takes to traverse the road
           */

        var numIntersections = int.Parse(Next());
        var minutesToParty = int.Parse(Next());
        var vertices = new List<(int, int, int)>[numIntersections];
        for (int i = 0; i < numIntersections; i++) {
            vertices[i] = new List<(int, int, int)>();
        }

        for (int i = 0; i < numIntersections; i++) {
            var degree = int.Parse(Next());
            for (int j = 0; j < degree; j++) {
                var otherIntersection = int.Parse(Next());
                var maxLoad = int.Parse(Next());
                var travelTime = int.Parse(Next());
                // this prob isn't efficient
                vertices[i].Add((otherIntersection, maxLoad, travelTime));
                vertices[otherIntersection].Add((i, maxLoad, travelTime));
            }
        }

        var (bestLoad, time) = GetBestPath(vertices, 0, numIntersections - 1, minutesToParty);
#if DEBUG
        Console.WriteLine($"bestLoad: {bestLoad}, time: {time}");
#endif
        outp.Write(bestLoad + " " + time);
    }

    private static (int, int) GetBestPath(List<(int, int, int)>[] vertices, int source, int sink,
        int minutesToParty) {
        List<List<int>> paths = new List<List<int>>();
        HashSet<int> visited = new HashSet<int>();
        List<int> initialPath = new List<int> { source };

        FindAllPaths(vertices, source, sink, minutesToParty, initialPath, visited, paths);

        // Find the path with the highest maxLoad
        int currentMaxLoad = 0;
        int currentTime = 0;
        foreach (var path in paths) {
#if DEBUG
            Console.WriteLine(string.Join(" -> ", path));
#endif
            var timeTaken = 0;
            var minLoadOfPath = int.MaxValue;
            for (int i = 0; i < path.Count - 1; i++) {
                var (id, load, travelTime) = vertices[path[i]].First(v => v.Item1 == path[i + 1]);
                timeTaken += travelTime;
                minLoadOfPath = Math.Min(minLoadOfPath, load);
            }

            if (minLoadOfPath > currentMaxLoad) {
                currentMaxLoad = minLoadOfPath;
                currentTime = timeTaken;
            }
        }


        return (currentMaxLoad, currentTime);
    }

    private static void FindAllPaths(List<(int, int, int)>[] vertices, int current, int sink,
        int remainingTime, List<int> path, HashSet<int> visited, List<List<int>> paths) {
        visited.Add(current);

        if (current == sink) {
            paths.Add(new List<int>(path));
        }
        else {
            foreach (var neighbor in vertices[current]) {
                if (!visited.Contains(neighbor.Item1) && remainingTime >= neighbor.Item3) {
                    path.Add(neighbor.Item1);
                    FindAllPaths(vertices, neighbor.Item1, sink, remainingTime - neighbor.Item3, path, visited, paths);
                    path.RemoveAt(path.Count - 1); // Backtrack to explore other paths
                }
            }
        }

        visited.Remove(current); // Remove the current node from visited set to allow revisiting
    }
}