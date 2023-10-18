class Sweep {
    private static readonly IEnumerator<string> lines = File.ReadLines("sweep.in").GetEnumerator();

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
            var points = new Point[numOfPoints];
            for (int j = 0; j < numOfPoints; j++) {
                var coords = tokens[j + 1].Split(',');
                points[j] = new Point(int.Parse(coords[0]), int.Parse(coords[1]));
            }
            var polygon = new Polygon(points);
            polygons[i] = polygon;
        }
        
        // TODO events = sort Points by Y axis
        
        // TODO Start Sweep line at first point
        
        // TODO Draw Trapez for each pair of points in active Set. 
        
        // TODO Remove all edges from active Set that end at current event
        
        // TODO Add all outgoing edges to active Set maintaing sorted order by X axis
    }
    
    private class Polygon {
        public Point[] Points { get; set; }
        
        public Polygon(Point[] points) {
            Points = points;
        }
    }
    
    private class Point {
        public int X { get; set; }
        public int Y { get; set; }
        
        public Point(int x, int y) {
            X = x;
            Y = y;
        }
    }
}