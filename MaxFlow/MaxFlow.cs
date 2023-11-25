using System.Runtime.InteropServices;

namespace MaxFlow;

class MaxFlow {
    static void Main() {
        var graph = new Vertex[6];
        for (int i = 0; i < graph.Length; i++) {
            graph[i] = new Vertex { Id = i };
        }

        graph[0].OutgoingEdges = new List<Edge> {
            new Edge { From = graph[0], To = graph[1], Capacity = 16 },
            new Edge { From = graph[0], To = graph[2], Capacity = 13 },
        };
        graph[1].OutgoingEdges = new List<Edge> {
            new Edge { From = graph[1], To = graph[2], Capacity = 10 },
            new Edge { From = graph[1], To = graph[3], Capacity = 12 },
        };
        graph[2].OutgoingEdges = new List<Edge> {
            new Edge { From = graph[2], To = graph[1], Capacity = 4 },
            new Edge { From = graph[2], To = graph[4], Capacity = 14 },
        };
        graph[3].OutgoingEdges = new List<Edge> {
            new Edge { From = graph[3], To = graph[2], Capacity = 9 },
            new Edge { From = graph[3], To = graph[5], Capacity = 20 },
        };
        graph[4].OutgoingEdges = new List<Edge> {
            new Edge { From = graph[4], To = graph[3], Capacity = 7 },
            new Edge { From = graph[4], To = graph[5], Capacity = 4 },
        };
        // 5 has no outgoing edges

        var maxFlow = GetMaxFlow(graph[0], graph[5]);
        Console.WriteLine(maxFlow);
    }

    private static int GetMaxFlow(Vertex source, Vertex sink) {
        var flow = 0;

        while (true) {
            var augmentingPath = GetAugmentingPathBFS(source, sink);
            Console.WriteLine($"Augmenting path: {string.Join(" -> ", augmentingPath.Select(v => v.Id))}");

            // while there is an augmenting path
            if (augmentingPath.Count == 0) {
                break;
            }

            var edges = GetPathEdges(augmentingPath);
            Console.WriteLine($"EdgeLength: {edges.Count}");
            foreach (var edge in edges) {
                Console.WriteLine($"Edge: {edge.From.Id} -> {edge.To.Id} ({edge.Capacity})");
            }

            // how much flow can we push through this path?
            var pathFlow = GetMaxFlowOnPath(edges);
            Console.WriteLine($"Path flow: {pathFlow}");
            // increase the flow along the path
            flow += pathFlow;
            // update the residual graph
            // 1. update the capacities of the edges along the path
            // 1.1. for each edge, subtract the path flow from the capacity
            edges.ForEach(e => e.Capacity -= pathFlow);
            // 1.2. for each edge in the opposite direction, add the path flow to the capacity
            edges.ForEach(e => {
                // check if the edge in the opposite direction exists
                var oppositeEdge = GetEdge(e.To, e.From);
                if (oppositeEdge != null) {
                    oppositeEdge.Capacity += pathFlow;
                    Console.WriteLine(
                        $"Updated edge: {oppositeEdge.From.Id} -> {oppositeEdge.To.Id} ({oppositeEdge.Capacity})");
                }
                else {
                    // if it doesn't exist, create it
                    e.To.OutgoingEdges.Add(new Edge { From = e.To, To = e.From, Capacity = pathFlow });
                    Console.WriteLine($"Added edge: {e.To.Id} -> {e.From.Id} ({pathFlow})");
                }
            });
        }

        return flow;
    }

    private static int GetMaxFlowOnPath(List<Edge> path) {
        // the max flow on a path is the minimum capacity of all edges on the path, i.e. smallest edge capacity
        return path.Min(e => e.Capacity);
    }

    private static List<Edge> GetPathEdges(List<Vertex> augmentingPath) {
        var edges = new List<Edge>();
        var current = augmentingPath[0];
        for (int i = 1; i < augmentingPath.Count; i++) {
            var next = augmentingPath[i];
            var edge = GetEdge(current, next);
            edges.Add(edge);
            current = next;
        }

        return edges;
    }

    private static Edge GetEdge(Vertex from, Vertex to) {
        foreach (var edge in from.OutgoingEdges) {
            if (edge.To.Equals(to)) {
                return edge;
            }
        }

        return null;
    }

    private static List<Vertex> GetAugmentingPathBFS(Vertex source, Vertex sink) {
        // this is a shortest path algorithm using BFS and all edges have the same weight, i.e. are ignored
        var queue = new Queue<Vertex>();
        var visited = new HashSet<Vertex>();
        var path = new Dictionary<Vertex, Vertex>();

        queue.Enqueue(source);
        visited.Add(source);

        while (queue.Count > 0) {
            var current = queue.Dequeue();

            foreach (var edge in current.OutgoingEdges) {
                // Only enqueue vertices that we haven't visited yet, i.e., no cycles
                // Ignore edges with capacity 0 or less
                if (edge.Capacity > 0 && !visited.Contains(edge.To)) {
                    queue.Enqueue(edge.To);
                    visited.Add(edge.To);
                    path[edge.To] = current;

                    // If we reached the sink, return the augmenting path
                    if (edge.To.Equals(sink)) {
                        var augmentingPath = new List<Vertex>();
                        var node = sink;
                        while (node != null) {
                            augmentingPath.Add(node);
                            node = path.GetValueOrDefault(node);
                        }

                        augmentingPath.Reverse();
                        return augmentingPath;
                    }
                }
            }
        }

        // No augmenting path found
        return new List<Vertex>();
    }


    class Vertex {
        public int Id { get; set; }
        public List<Edge> OutgoingEdges { get; set; } = new List<Edge>();

        public override int GetHashCode() {
            return Id;
        }

        public override bool Equals(object obj) {
            var other = obj as Vertex;
            if (other == null) {
                return false;
            }

            return Id == other.Id;
        }
    }

    class Edge {
        public Vertex From { get; set; }
        public Vertex To { get; set; }
        public int Capacity { get; set; }
    }
}