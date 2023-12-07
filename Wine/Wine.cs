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
        var vertices = new Vertex[numIntersections];

        for (int i = 0; i < numIntersections; i++) {
            vertices[i] = new Vertex(i);
        }
        
        var edges = new Stack<Edge>();

        for (int i = 0; i < numIntersections; i++) {
            var degree = int.Parse(Next());
            for (int j = 0; j < degree; j++) {
                var otherIntersection = int.Parse(Next());
                var maxLoad = int.Parse(Next());
                var travelTime = int.Parse(Next());
                // this prob isn't efficient
                var edge = new Edge(i, otherIntersection, maxLoad, travelTime);
                vertices[i].Edges.Add(edge);
                vertices[otherIntersection].Edges.Add(edge);
                
                edges.Push(edge);
            }
        }

        var (bestLoad, time) = GetBestPath(vertices,edges, 0, numIntersections - 1, minutesToParty);
#if DEBUG
        Console.WriteLine($"bestLoad: {bestLoad}, time: {time}");
#endif
        outp.Write(bestLoad + " " + time);
    }

    private static (int, int) GetBestPath(Vertex[] vertices, Stack<Edge> edges, int source, int sink, int timeToParty) {
        // we sort the edges by their maxLoad
        edges = new Stack<Edge>(edges.OrderByDescending(e => e.MaxLoad));
        for (int i = 0; i < edges.Count; i++) {
            Console.WriteLine(edges.ToArray()[i].MaxLoad);
        }

        var discardedEdges = new Stack<Edge>();
        // then we repeatedly remove the edge with the lowest maxLoad till the graph is no longer connected
        while (IsConnected(vertices)) {
            var discardedEdge = edges.Pop();
            discardedEdges.Push(discardedEdge);
            vertices[discardedEdge.FromId].Edges.Remove(discardedEdge);
            vertices[discardedEdge.ToId].Edges.Remove(discardedEdge);
        }
        // if we didnt remove any edges, then the graph is already disconnected, so we just find the shortest path
        if(discardedEdges.Count == 0) {
            return ShortestPath(vertices, source, sink);
        }
        // then we add the last removed edge back in, the cut edge
        var cutEdge = discardedEdges.Pop();
        Console.WriteLine($"discarded edges: {discardedEdges.Count}");
        Console.WriteLine($"cut edge: {cutEdge.FromId} {cutEdge.ToId}");
        vertices[cutEdge.FromId].Edges.Add(cutEdge);
        vertices[cutEdge.ToId].Edges.Add(cutEdge);
        // we then find the shortest path from source to sink
        var (maxLoad, usedTime) = ShortestPath(vertices, source, sink);
        Console.WriteLine($"maxLoad: {maxLoad}, usedTime: {usedTime}");
        // if the shortest path is longer than the time we have, we need to keep adding edges back in
        if (usedTime > timeToParty) {
            // we keep adding edges back in till the shortest path is less than the time we have
            while (usedTime > timeToParty) {
                var discardedEdge = discardedEdges.Pop();dd-01DS
                vertices[discardedEdge.FromId].Edges.Add(discardedEdge);
                vertices[discardedEdge.ToId].Edges.Add(discardedEdge);
                (maxLoad, usedTime) = ShortestPath(vertices, source, sink);
            }
        }
        
        return (maxLoad, usedTime);
    }

    private static (int minLoad, int usedTime) ShortestPath(Vertex[] vertices, int source, int sink) {
        //use dijkstra's algorithm to find the shortest path, the priority is the time taken to get to the vertex
        // we want to know the smallest maxLoad of the shortest path that is taken
        var path = new List<Vertex>();
        var timeTaken = 0;
        
        var visited = new bool[vertices.Length];
        var queue = new PriorityQueue<Vertex, int>();
        queue.Enqueue(vertices[source], 0);
        visited[source] = true;
        
        while (queue.TryDequeue(out var vertex, out var time)) {
            path.Add(vertex);
            
            if (vertex.Id == sink) {
                timeTaken = time;
                break;
            }
            foreach (var edge in vertex.Edges) {
                var otherVertex = vertices[edge.FromId == vertex.Id ? edge.ToId : edge.FromId];
                if (!visited[otherVertex.Id]) {
                    visited[otherVertex.Id] = true;
                    queue.Enqueue(otherVertex, time + edge.TravelTime);
                }
            }
        }

        var minLoad = int.MaxValue;
        // travel back along the path to find the smallest maxLoad
        for (int i = 0; i < path.Count - 1; i++) {
            var load = path[i].Edges.First(e => e.FromId == path[i].Id || e.ToId == path[i].Id).MaxLoad;
            if (load < minLoad) {
                minLoad = load;
            }
        }

        return (minLoad, timeTaken);
    }

    private static bool IsConnected(Vertex[] vertices) {
        // check if the graph is weakly connected
        var visited = new bool[vertices.Length];
        var queue = new Queue<Vertex>();
        queue.Enqueue(vertices[0]);
        visited[0] = true;
        while (queue.Count > 0) {
            var vertex = queue.Dequeue();
            foreach (var edge in vertex.Edges) {
                var otherVertex = vertices[edge.FromId == vertex.Id ? edge.ToId : edge.FromId];
                if (!visited[otherVertex.Id]) {
                    visited[otherVertex.Id] = true;
                    queue.Enqueue(otherVertex);
                }
            }
        }
        
        return visited.All(b => b);
    }

    class Vertex {
        public int Id { get; }
        public List<Edge> Edges { get; } = new List<Edge>();
        
        public Vertex(int id) {
            Id = id;
        }

        public override bool Equals(object? obj) {
            if (obj is Vertex other) {
                return Id == other.Id;
            }

            return false;
        }
    }

    class Edge {
        public int FromId { get; }
        public int ToId { get; }
        public int MaxLoad { get; }
        public int TravelTime { get; }

        public Edge(int from, int to, int maxLoad, int travelTime) {
            FromId = from;
            ToId = to;
            MaxLoad = maxLoad;
            TravelTime = travelTime;
        }

        public override bool Equals(object? obj) {
            if (obj is Edge other) {
                return FromId == other.FromId && ToId == other.ToId && MaxLoad == other.MaxLoad &&
                       TravelTime == other.TravelTime;
            }

            return false;
        }
    }
}