class Triangulation {
    private static readonly IEnumerator<string> lines = File.ReadLines("triangulation.in").GetEnumerator();

    private static string Next() {
        if (!lines.MoveNext()) throw new Exception();
        return lines.Current;
    }

    static void Main() {
        
        var numOfPolygons = int.Parse(Next());
        Console.WriteLine(numOfPolygons);
        
        var polygons = new Polygon[numOfPolygons];

        for (int i = 0; i < numOfPolygons; i++) {
            var tokens = Next().Split(' ');
            var numOfPoints = int.Parse(tokens[0]);
            var points = new Vertex[numOfPoints];
            for (int j = 0; j < numOfPoints; j++) {
                var coords = tokens[j + 1].Split(',');
                points[j] = new Vertex(int.Parse(coords[0]), int.Parse(coords[1]));
            }
            var polygon = new Polygon(points);
            polygons[i] = polygon;
        }
        
        // DataStrucuture Requirements:
        // - Active Set of Edges, need to quickly insert in a sorted order
        // - For a given Event quickly get the edges associated with it in outgoing and incoming
        // Smells like an adjacency list
        // - Events need to be sorted by Y axis once and then just read in
        
        // TODO events = sort Points by Y axis
        
        // TODO Start Triangulation line at first point
        
        // TODO to draw the trapezoid we need to remember the previous keypoints.
        
        // TODO Draw Trapez for each pair of points in active Set, i.e. store them in a list.
        // for later performance enhance just split the trapez into 2 and output directly.
        
        // TODO Remove all edges from active Set that end at current event
        
        // TODO Add all outgoing edges to active Set maintaing sorted order by X axis
    }
    
    // TODO will probably not need this
    private class Polygon {
        public Vertex[] Points { get; set; }
        
        public Polygon(Vertex[] points) {
            Points = points;
        }
    }
    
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
    
}