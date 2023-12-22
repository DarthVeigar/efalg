using SkiaSharp;

namespace MaxEmptyRectangle;

class MaxEmptyRectangle {
    static void Main() {
        var seconds = float.Parse(Next(input));
        var numClouds = int.Parse(Next(input));
        var clouds = new Cloud[numClouds];
        for (var i = 0; i < numClouds; i++) {
            var numPoints = int.Parse(Next(input));
            var points = new Point[numPoints];
            for (var j = 0; j < numPoints; j++) {
                var coords = Next(input).Split(",");
                points[j] = new Point(float.Parse(coords[0]), float.Parse(coords[1]));
            }
            clouds[i] = new Cloud(points);
        }
        
        DrawCloud(clouds[0]);
    }


    static float Fitness(Individual individual) {
        return individual.Area;
    }

    static Individual Mutate(Individual individual) {
        // TODO Gaussian mutation
        return individual;
    }

    static (Individual, Individual) Reproduce(Individual parent1, Individual parent2) {
        // TODO Heuristic crossover
        return (parent1, parent2);
    }

    static Individual Select(Individual[] population) {
        // TODO Reminders selection
        return population[0];
    }

    static Individual[] Elite(Individual[] population, float rate) {
        return population.OrderBy(Fitness).Take((int)(population.Length * rate)).ToArray();
    }

    static readonly IEnumerator<string> input = File.ReadLines("mer.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next(IEnumerator<string> inp) {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }
    
    static void DrawCloud(Cloud cloud, int dim = 1000, int pointSize = 5) {
        var bitmap = new SKBitmap(dim, dim);
        var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);

        var paint = new SKPaint();
        paint.StrokeWidth = pointSize;
        paint.Color = SKColors.Red;
        
        foreach (var point in cloud.Points) {
            canvas.DrawPoint(point.X * dim, point.Y * dim, paint);
        }
        
        var fs = new SKFileWStream("cloud.png");
        bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
    }
}

class Cloud {
    public Point[] Points { get; set; }

    public Cloud(Point[] points) {
        Points = points;
    }
}

class Point {
    public float X { get; set; }
    public float Y { get; set; }

    public Point(float x, float y) {
        X = x;
        Y = y;
    }
}

class Individual {
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public float Angle { get; set; }
    public float Area => Width * Height;

    public Individual(float x, float y, float width, float height, float angle) {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        Angle = angle;
    }
}