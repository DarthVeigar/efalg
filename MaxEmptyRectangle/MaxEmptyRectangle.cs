using System.Diagnostics;
using System.Numerics;
using SkiaSharp;

namespace MaxEmptyRectangle;

class MaxEmptyRectangle {
    static readonly Random random = new Random();
    static readonly int populationSize = 100;
    static readonly int maxGenerations = 200;

    // Dont want the definition of a rectangle to be ambiguous
    static readonly float epsilon = 0.00001f;
    static readonly float lowerBound = 0 + epsilon;
    static readonly float upperBound = 1 - epsilon;

    static void Main() {
        var samples = new float[10000];
        for (var i = 0; i < 10000; i++) {
            samples[i] = PickFromGaussian();
        }

        var seconds = float.Parse(Next(input));
        var numClouds = int.Parse(Next(input));
        var clouds = new Cloud[numClouds];
        for (var i = 0; i < numClouds; i++) {
            var numPoints = int.Parse(Next(input));
            var points = new Vector2[numPoints];
            for (var j = 0; j < numPoints; j++) {
                var coords = Next(input).Split(",");
                points[j] = new Vector2(float.Parse(coords[0]), float.Parse(coords[1]));
            }

            clouds[i] = new Cloud(points);
        }

        for(var i = 0; i < numClouds; i++) {
            // create directory for each cloud
            Directory.CreateDirectory($"./{i}");
            DrawCloud(clouds[i], $"./{i}/cloud.png");
            var best = GetMaxEmptyRectangle(i, clouds[i], populationSize, maxGenerations);
            Console.WriteLine($"Best area for cloud {i}: {best.Area}");
        }
    }

    static Rectangle GetMaxEmptyRectangle(int id, Cloud cloud, int populationSize, int maxGenerations,
        float mutationRate = 0.3f,
        float reproductionRate = 0.3f,
        float reproduceAndMutateRate = 0.2f,
        float eliteRate = 0.1f) {
        Debug.Assert(mutationRate + reproductionRate + reproduceAndMutateRate + eliteRate <= 1);
        var population = GenerateRandomPopulation(populationSize);
        var lastBestFitness = 0f;
        var gensOfNoImprovement = 0;
        for (var i = 0; i < maxGenerations; i++) {
            //calculate fitnesses
            foreach (var individual in population) {
                individual.Fitness = Fitness(cloud, individual);
            }
            
            DrawCloudWithPopulation(cloud, population, $"./{id}/gen{i}.png");
            
            // check for convergence
            var bestFitness = population.Max(individual => individual.Fitness);
            Console.WriteLine($"Generation {i}: best fitness = {bestFitness}");
            if (Math.Abs(bestFitness - lastBestFitness) < epsilon) {
                gensOfNoImprovement++;
                if (gensOfNoImprovement >= 20) {
                    Console.WriteLine($"Converged after {i} generations");
                    break;
                }
            } else {
                gensOfNoImprovement = 0;
            }
            
            lastBestFitness = bestFitness;
            
            var newPopulation = new Rectangle[populationSize];
            
            var numElites = (int)(populationSize * eliteRate);
            var elites = Elite(population, numElites);

            var numReproductions = (int)(populationSize * reproductionRate);
            var reproductionPool = new Rectangle[numReproductions];
            for (var j = 0; j < numReproductions; j++) {
                var parent1 = RouletteSelect(population);
                var parent2 = RouletteSelect(population);
                var child = HeuristicCrossover(parent1, parent2);
                reproductionPool[j] = child;
            }

            var numMutations = (int)(populationSize * mutationRate);
            var mutationPool = new Rectangle[numMutations];
            for (var j = 0; j < numMutations; j++) {
                var parent = RouletteSelect(population);
                var child = GaussianMutate(parent);
                mutationPool[j] = child;
            }

            var numReproduceAndMutate = (int)(populationSize * reproduceAndMutateRate);
            var reproduceAndMutatePool = new Rectangle[numReproduceAndMutate];
            for (var j = 0; j < numReproduceAndMutate; j++) {
                var parent1 = RouletteSelect(population);
                var parent2 = RouletteSelect(population);
                var child = HeuristicCrossover(parent1, parent2);
                child = GaussianMutate(child);
                reproduceAndMutatePool[j] = child;
            }

            var numNewIndividuals =
                populationSize - numReproductions - numMutations - numReproduceAndMutate - numElites;
            var newIndividuals = GenerateRandomPopulation(numNewIndividuals);

            newPopulation = elites.Concat(reproductionPool).Concat(mutationPool).Concat(reproduceAndMutatePool)
                .Concat(newIndividuals).ToArray();
            Debug.Assert(newPopulation.Length == populationSize);

            newPopulation = newPopulation.Select(ClampRectangle).ToArray();

            Debug.Assert(newPopulation.All(IsInBounds));

            population = newPopulation;
        }

        return population.OrderByDescending(individual => individual.Fitness).First();
    }

    static Rectangle ClampRectangle(Rectangle rectangle) {
        var x = Math.Min(Math.Max(rectangle.X, lowerBound), upperBound);
        var y = Math.Min(Math.Max(rectangle.Y, lowerBound), upperBound);
        var width = Math.Min(rectangle.Width, upperBound - x);
        var height = Math.Min(rectangle.Height, upperBound - y);
        return new Rectangle(x, y, width, height);
    }
    
    static Rectangle CreateAmbiguousRectangle(Rectangle rectangle) {
        return rectangle;
    }

    static float Fitness(Cloud cloud, Rectangle rectangle) {
        var (inside, outside) = SplitCloud(cloud, rectangle);

        if (inside.Length == 0) {
            return rectangle.Area + 1f; // want this to always be higher, i.e better then a rectangle with points inside
        }
        else {
            return (float)outside.Length / cloud.Points.Length; // between 0 and 1
        }
    }

    static Rectangle GaussianMutate(Rectangle rectangle, float stdDev = 0.05f) {
        var mutated = new Rectangle(rectangle.X, rectangle.Y, rectangle.Width, rectangle.Height);
        mutated.X += PickFromGaussian(stdDev: stdDev);
        mutated.Y += PickFromGaussian(stdDev: stdDev);
        mutated.Width += PickFromGaussian(stdDev: stdDev);
        mutated.Height += PickFromGaussian(stdDev: stdDev);
        return mutated;
    }

    static (Rectangle, Rectangle) UniformCrossover(Rectangle parent1, Rectangle parent2) {
        // TODO Uniform crossover
        return (parent1, parent2);
    }

    static Rectangle HeuristicCrossover(Rectangle parent1, Rectangle parent2) {
        // From http://www.tomaszgwiazda.com/heuristicX.htm
        var weight = random.NextDouble();

        return new Rectangle(
            (float)(Math.Min(parent1.X, parent2.X) * weight + Math.Max(parent1.X, parent2.X) * (1 - weight)),
            (float)(Math.Min(parent1.Y, parent2.Y) * weight + Math.Max(parent1.Y, parent2.Y) * (1 - weight)),
            (float)(Math.Min(parent1.Width, parent2.Width) * weight +
                    Math.Max(parent1.Width, parent2.Width) * (1 - weight)),
            (float)(Math.Min(parent1.Height, parent2.Height) * weight +
                    Math.Max(parent1.Height, parent2.Height) * (1 - weight))
        );
    }

    static (Rectangle, Rectangle) KPointCrossover(Rectangle parent1, Rectangle parent2, int k = 1) {
        throw new NotImplementedException();
    }

    static Rectangle RouletteSelect(Rectangle[] population) {
        float totalFitness = population.Sum(individual => individual.Fitness);
        float landedOn = (float)random.NextDouble() * totalFitness;
        float offset = 0;
        int selected = 0;

        for (int i = 0; i < population.Length; i++) {
            offset += population[i].Fitness;
            if (landedOn <= offset) {
                selected = i;
                break;
            }
        }

        return population[selected];
    }

    static Rectangle TournamentSelect(Rectangle[] population) {
        return population[0];
    }

    static Rectangle StochasticUniversalSamplingSelect(Rectangle[] population) {
        return population[0];
    }

    static Rectangle[] Elite(Rectangle[] population, int topK) {
        return population.OrderByDescending(individual => individual.Fitness).Take(topK).ToArray();
    }

    static Rectangle[] GenerateRandomPopulation(int size) {
        var population = new Rectangle[size];
        for (var i = 0; i < size; i++) {
            population[i] = GenerateRandomRectangle();
        }

        return population;
    }

    static Rectangle GenerateRandomRectangle() {
        var a = new Vector2(
            (float)random.NextDouble() * (upperBound - lowerBound) + lowerBound,
            (float)random.NextDouble() * (upperBound - lowerBound) + lowerBound
        );
        var b = new Vector2(
            (float)random.NextDouble() * (upperBound - lowerBound) + lowerBound,
            (float)random.NextDouble() * (upperBound - lowerBound) + lowerBound
        );

        var width = Math.Abs(a.X - b.X);
        var height = Math.Abs(a.Y - b.Y);

        var bottomLeft = new Vector2(
            Math.Min(a.X, b.X),
            Math.Min(a.Y, b.Y)
        );

        var rect = new Rectangle(bottomLeft.X, bottomLeft.Y, width, height);
        Debug.Assert(IsInBounds(rect));
        return rect;
    }

    static bool IsInBounds(Rectangle rectangle) {
        return lowerBound <= rectangle.X && rectangle.X + rectangle.Width <= upperBound &&
               lowerBound <= rectangle.Y && rectangle.Y + rectangle.Height <= upperBound;
    }

    static float PickFromGaussian(float mean = 0, float stdDev = 0.1f) {
        // Box-Muller transform
        double u1 = 1.0 - random.NextDouble();
        double u2 = 1.0 - random.NextDouble();
        double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        double randNormal = mean + stdDev * randStdNormal;
        return (float)randNormal;
    }

    static (Vector2[] inside, Vector2[] outside) SplitCloud(Cloud cloud, Rectangle rectangle) {
        var (a, b, c, d) = GetCorners(rectangle);

        var ab = b - a;
        var bc = c - b;

        var inside = new List<Vector2>();
        var outside = new List<Vector2>();

        foreach (var point in cloud.Points) {
            var ap = point - a;
            var bp = point - b;

            var dotABAP = Vector2.Dot(ab, ap);
            var dotABAB = Vector2.Dot(ab, ab);
            var dotBCBP = Vector2.Dot(bc, bp);
            var dotBCBC = Vector2.Dot(bc, bc);
            // when it is on the edge, it is considered inside just to be safe
            if (0 <= dotABAP && dotABAP <= dotABAB && 0 <= dotBCBP && dotBCBP <= dotBCBC) {
                inside.Add(point);
            }
            else {
                outside.Add(point);
            }
        }

        Debug.Assert(inside.Count + outside.Count == cloud.Points.Length);

        return (inside.ToArray(), outside.ToArray());
    }

    static (Vector2 a, Vector2 b, Vector2 c, Vector2 d) GetCorners(Rectangle rectangle) {
        var a = new Vector2(rectangle.X, rectangle.Y);

        var b = new Vector2(
            a.X + (rectangle.Width * (float)Math.Cos(rectangle.AngleRad)),
            a.Y + (rectangle.Width * (float)Math.Sin(rectangle.AngleRad))
        );

        var d = new Vector2(
            a.X + (rectangle.Height * (float)Math.Cos(rectangle.AngleRad + Math.PI / 2)),
            a.Y + (rectangle.Height * (float)Math.Sin(rectangle.AngleRad + Math.PI / 2))
        );

        var c = new Vector2(
            d.X + (rectangle.Width * (float)Math.Cos(rectangle.AngleRad)),
            d.Y + (rectangle.Width * (float)Math.Sin(rectangle.AngleRad))
        );

        return (a, b, c, d);
    }
    
    /*
    private static (Vector2[] inside, Vector2[] outside) SplitCloud(Cloud cloud, Rectangle rectangle) {
        var inside = new List<Vector2>();
        var outside = new List<Vector2>();
        foreach (var point in cloud.Points) {
            if (rectangle.X <= point.X && point.X <= rectangle.X + rectangle.Width &&
                rectangle.Y <= point.Y && point.Y <= rectangle.Y + rectangle.Height) {
                inside.Add(point);
            }
            else {
                outside.Add(point);
            }
        }

        return (inside.ToArray(), outside.ToArray());
    }

    private static (Vector2 a, Vector2 b, Vector2 c, Vector2 d) GetCorners(Rectangle rectangle) {
        var a = new Vector2(rectangle.X, rectangle.Y);
        var b = new Vector2(rectangle.X + rectangle.Width, rectangle.Y);
        var c = new Vector2(rectangle.X + rectangle.Width, rectangle.Y + rectangle.Height);
        var d = new Vector2(rectangle.X, rectangle.Y + rectangle.Height);
        return (a, b, c, d);
    }
    */

    static readonly IEnumerator<string> input = File.ReadLines("mer.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next(IEnumerator<string> inp) {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    static void DrawCloud(Cloud cloud, string path, int dim = 1000, int pointSize = 5) {
        var bitmap = new SKBitmap(dim, dim);
        var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);

        var paint = new SKPaint();
        paint.StrokeWidth = pointSize;
        paint.Color = SKColors.Red;

        foreach (var point in cloud.Points) {
            // Invert the Y-coordinate to change the origin to the bottom left
            canvas.DrawPoint((point.X * dim), (1 - point.Y) * dim, paint);
        }

        var fs = new SKFileWStream(path);
        bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
    }

    static void DrawCloudWithPopulation(Cloud cloud, Rectangle[] population, string path, int dim = 1000,
        int pointSize = 5) {
        var bitmap = new SKBitmap(dim, dim);
        var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.White);

        var paint = new SKPaint();
        paint.StrokeWidth = pointSize;

        var currentBest = population.OrderBy(individual => individual.Fitness).Last();
        // order by fitness so that the best is drawn last
        population = population.OrderBy(individual => individual.Fitness).ToArray();
        for (var i = 0; i < population.Length; i++) {
            var individual = population[i];
            var (a, b, c, d) = GetCorners(individual);

            // Invert Y-coordinates for each corner, since the origin is at the top left
            a.Y = 1 - a.Y;
            b.Y = 1 - b.Y;
            c.Y = 1 - c.Y;
            d.Y = 1 - d.Y;

            if (individual == currentBest) {
                Console.WriteLine($"Best: {individual} at index {i} of {population.Length}");
                paint.Color = SKColors.Fuchsia;
            }
            else {
                paint.Color = SKColors.Blue;
            }

            canvas.DrawLine(a.X * dim, a.Y * dim, b.X * dim, b.Y * dim, paint);
            canvas.DrawLine(b.X * dim, b.Y * dim, c.X * dim, c.Y * dim, paint);
            canvas.DrawLine(c.X * dim, c.Y * dim, d.X * dim, d.Y * dim, paint);
            canvas.DrawLine(d.X * dim, d.Y * dim, a.X * dim, a.Y * dim, paint);
        }

        paint.Color = SKColors.Red;
        foreach (var point in cloud.Points) {
            // Invert the Y-coordinate to change the origin to the bottom left
            canvas.DrawPoint((point.X * dim), (1 - point.Y) * dim, paint);
        }

        paint.Color = SKColors.Green;
        foreach (var individual in population) {
            var (inside, outside) = SplitCloud(cloud, individual);
            foreach (var point in inside) {
                canvas.DrawPoint((point.X * dim), (1 - point.Y) * dim, paint);
            }
        }

        var fs = new SKFileWStream(path);
        bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
    }
}

class Cloud {
    public Vector2[] Points { get; set; }

    public Cloud(Vector2[] points) {
        Points = points;
    }
}

// for now we just focus on axis-aligned rectangles
class Rectangle {
    public float X { get; set; }
    public float Y { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public float AngleRad { get; set; }
    public float Area => Width * Height;
    public float Fitness { get; set; }

    public Rectangle(float x, float y, float width, float height, float angleRad = 0) {
        X = x;
        Y = y;
        Width = width;
        Height = height;
        AngleRad = angleRad;
    }

    public override string ToString() {
        return $"(x={X}, y={Y}, w={Width}, h={Height}, angle={AngleRad}), area={Area}, fitness={Fitness}";
    }
}
