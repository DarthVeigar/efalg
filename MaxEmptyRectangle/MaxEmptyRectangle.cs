using System.Diagnostics;
using System.Numerics;
using SkiaSharp;

namespace MaxEmptyRectangle;

class MaxEmptyRectangle {
    static readonly Random random = new Random(Seed: 42);
    static readonly int populationSize = 100;
    static readonly int maxGenerations = 200;

    // Dont want the definition of a rectangle to be ambiguous
    static readonly float epsilon = 0.00001f;
    static readonly float lowerBound = 0 + epsilon;
    static readonly float upperBound = 1 - epsilon;

    static void Main() {
        // some test cases
        var rect = new Rectangle(new Vector2(0.5f, 0.5f), 1f, 1f, 0);
        Debug.Assert(!IsInBounds(rect), "Rectangle should not be in bounds because of epsilon safety");
        Debug.Assert(!ClampRectangle(rect).Equals(rect), "Clamped rectangle should be different");
        Debug.Assert(IsInBounds(ClampRectangle(rect)), "Clamped rectangle should be in bounds");
        Console.WriteLine("Passed test cases!");
        
        // read input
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

        for (var i = 0; i < numClouds; i++) {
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
            }
            else {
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
        rectangle.AngleRad %= MathF.PI;
        // clamp the rectangle so that it is within the bounds
        var (a, b, c, d) = rectangle.GetCornerPoints();
        var minX = Math.Min(a.X, Math.Min(b.X, Math.Min(c.X, d.X)));
        minX = Math.Max(minX, lowerBound);
        var maxX = Math.Max(a.X, Math.Max(b.X, Math.Max(c.X, d.X)));
        maxX = Math.Min(maxX, upperBound);
        var minY = Math.Min(a.Y, Math.Min(b.Y, Math.Min(c.Y, d.Y)));
        minY = Math.Max(minY, lowerBound);
        var maxY = Math.Max(a.Y, Math.Max(b.Y, Math.Max(c.Y, d.Y)));
        maxY = Math.Min(maxY, upperBound);

        var halfWidth = (maxX - minX) / 2;
        var halfHeight = (maxY - minY) / 2;
        var center = new Vector2(minX + halfWidth, minY + halfHeight);
        return new Rectangle(center, halfWidth * 2, halfHeight * 2, rectangle.AngleRad);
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
        var mutated = new Rectangle(rectangle);
        var center = mutated.Center;
        center.X += PickFromGaussian(stdDev: stdDev);
        center.Y += PickFromGaussian(stdDev: stdDev);
        mutated.Center = center;
        mutated.Width += PickFromGaussian(stdDev: stdDev);
        mutated.Height += PickFromGaussian(stdDev: stdDev);
        mutated.AngleRad += PickFromGaussian(stdDev: stdDev);
        return mutated;
    }

    static (Rectangle, Rectangle) UniformCrossover(Rectangle parent1, Rectangle parent2) {
        // TODO Uniform crossover
        return (parent1, parent2);
    }

    static Rectangle HeuristicCrossover(Rectangle parent1, Rectangle parent2) {
        // From http://www.tomaszgwiazda.com/heuristicX.htm
        var weight = NextFloat();

        return new Rectangle(
            parent1.Center * weight + parent2.Center * (1 - weight),
            parent1.Width * weight + parent2.Width * (1 - weight),
            parent1.Height * weight + parent2.Height * (1 - weight),
            parent1.AngleRad * weight + parent2.AngleRad * (1 - weight)
        );
    }

    static (Rectangle, Rectangle) KPointCrossover(Rectangle parent1, Rectangle parent2, int k = 1) {
        throw new NotImplementedException();
    }

    static Rectangle RouletteSelect(Rectangle[] population) {
        var totalFitness = population.Sum(individual => individual.Fitness);
        var landedOn = NextFloat() * totalFitness;
        var offset = 0f;
        var selected = 0;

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
            Console.WriteLine($"Generated rectangle {i}: {population[i]}");
        }

        return population;
    }

    static Rectangle GenerateRandomRectangle() {
        // only want an angle between 0 and pi, i.e. 0 and 180 degrees
        var rad = NextFloat() * MathF.PI;
        var center = new Vector2(
            NextFloat() * (upperBound - lowerBound) + lowerBound,
            NextFloat() * (upperBound - lowerBound) + lowerBound
        );

        var width = NextFloat() * (upperBound - lowerBound) + lowerBound;
        var height = NextFloat() * (upperBound - lowerBound) + lowerBound;
        var rect = new Rectangle(center, width, height, rad);
        Console.WriteLine($"Generated rectangle: {rect}");
        var clampedRect = ClampRectangle(rect);
        Console.WriteLine($"Clamped rectangle: {clampedRect}");

        Debug.Assert(IsInBounds(clampedRect));
        return clampedRect;
    }

    static bool IsInBounds(Rectangle rectangle) {
        var (a, b, c, d) = rectangle.GetCornerPoints();
        Console.WriteLine($"a: {a}, b: {b}, c: {c}, d: {d}");
        return a.X >= lowerBound && a.X <= upperBound &&
               a.Y >= lowerBound && a.Y <= upperBound &&
               b.X >= lowerBound && b.X <= upperBound &&
               b.Y >= lowerBound && b.Y <= upperBound &&
               c.X >= lowerBound && c.X <= upperBound &&
               c.Y >= lowerBound && c.Y <= upperBound &&
               d.X >= lowerBound && d.X <= upperBound &&
               d.Y >= lowerBound && d.Y <= upperBound;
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
        var (a, b, c, d) = rectangle.GetCornerPoints();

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
            var (a, b, c, d) = individual.GetCornerPoints();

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

    static float NextFloat() {
        return (float)random.NextDouble();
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
    public Vector2 Center { get; set; }
    public float Width { get; set; }
    public float Height { get; set; }
    public float AngleRad { get; set; }
    public float Area => Width * Height;
    public float Fitness { get; set; }

    public Rectangle(Vector2 center, float width, float height, float angleRad = 0) {
        Center = center;
        Width = width;
        Height = height;
        AngleRad = angleRad;
    }

    public Rectangle(Rectangle rectangle) {
        Center = rectangle.Center;
        Width = rectangle.Width;
        Height = rectangle.Height;
        AngleRad = rectangle.AngleRad;
    }

    public (Vector2 a, Vector2 b, Vector2 c, Vector2 d) GetCornerPoints() {
        var halfWidth = Width / 2;
        var halfHeight = Height / 2;

        // Calculate the rotation matrix components
        var cosTheta = MathF.Cos(AngleRad);
        var sinTheta = MathF.Sin(AngleRad);

        // Calculate the coordinates of the four corners
        var topRight = new Vector2();
        topRight.X = Center.X + (halfWidth * cosTheta) - (halfHeight * sinTheta);
        topRight.Y = Center.Y + (halfWidth * sinTheta) + (halfHeight * cosTheta);

        var topLeft = new Vector2();
        topLeft.X = Center.X - (halfWidth * cosTheta) - (halfHeight * sinTheta);
        topLeft.Y = Center.Y - (halfWidth * sinTheta) + (halfHeight * cosTheta);

        var bottomLeft = new Vector2();
        bottomLeft.X = Center.X - (halfWidth * cosTheta) + (halfHeight * sinTheta);
        bottomLeft.Y = Center.Y - (halfWidth * sinTheta) - (halfHeight * cosTheta);

        var bottomRight = new Vector2();
        bottomRight.X = Center.X + (halfWidth * cosTheta) + (halfHeight * sinTheta);
        bottomRight.Y = Center.Y + (halfWidth * sinTheta) - (halfHeight * cosTheta);

        return (bottomLeft, bottomRight, topRight, topLeft);
    }

    public override string ToString() {
        return
            $"(center: {Center}, width: {Width}, height: {Height}, angleRad: {AngleRad}, area: {Area}, fitness: {Fitness})";
    }
}