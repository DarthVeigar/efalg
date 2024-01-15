using System.Diagnostics;
using System.Globalization;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using BenchmarkDotNet.Running;
using SkiaSharp;

public static class Globals {
    public const double epsilon = 0.00001;
    public const double lowerBound = 0;
    public const double upperBound = 1;
}

namespace MaxEmptyRectangle {
    using static Globals;

    // functional interfaces, i.e. delegates
    public delegate Rectangle Mutate(Rectangle rectangle, double param = 0.05);

    public delegate Rectangle Reproduce(Rectangle parent1, Rectangle parent2);

    public delegate Rectangle Select(Rectangle[] population);

    public delegate double Fitness(Cloud cloud, Rectangle rectangle);

    public delegate Rectangle Create();

    public class MaxEmptyRectangle {
        static Random random = new Random();

        public static void Main() {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            using var outp = new StreamWriter("points.out");
            var (seconds, clouds) = ParseInput(input);
            // benchmarking
            // TODO don't forget to comment this out
            GridSearch(clouds);

            // chosen solver
            MREGeneticAlgorithm algo = new MREGeneticAlgorithm(100, 20);
            algo.Creator(100, GenerateRandomRectangle);
            algo.Selector(RouletteSelect);
            algo.Mutator(0.3, GaussianMutate);
            algo.Reproducer(0.3, 0.2, HeuristicCrossover);
            algo.Elite(0.1);
            algo.Fitness(Fitness);

            // process tests
#if DEBUG
            for (var i = 0; i < clouds.Length; i++) {
                var cloud = clouds[i];
                Directory.CreateDirectory($"./{i}");
                BobRoss.DrawCloud(cloud, $"./{i}/cloud.png");
#endif
            }

            var bestRectangles = algo.Solve(clouds, seconds);
            for (var i = 0; i < clouds.Length; i++) {
                var best = bestRectangles[i];
                outp.WriteLine(best.Output());
#if DEBUG
                var cloud = clouds[i];
                Console.WriteLine($"Best area for cloud {i}: {best.Area}");
                BobRoss.DrawCloudWithPopulation(cloud, new[] { best }, $"./{i}/best.png");
#endif
            }
        }

        static double Fitness(Cloud cloud, Rectangle rectangle) {
            // this is slow
            var (inside, outside) = cloud.Split(rectangle);

            var (a, b, c, d) = rectangle.CornerPoints;
            var numCornersOutOfBounds = 0;
            if (!IsPointInBounds(a)) numCornersOutOfBounds++;
            if (!IsPointInBounds(b)) numCornersOutOfBounds++;
            if (!IsPointInBounds(c)) numCornersOutOfBounds++;
            if (!IsPointInBounds(d)) numCornersOutOfBounds++;

            if (numCornersOutOfBounds > 0) {
                return numCornersOutOfBounds / 4.0; // 0-1
            }

            if (inside.Length != 0) {
                return ((double)outside.Length / cloud.Points.Length) + rectangle.Area + 1; // 1-3
            }

            // want this to always be highest, i.e better then a rectangle with points inside or corners outside
            return rectangle.Area + 3; // 3-4
        }

        static Rectangle GaussianMutate(Rectangle rectangle, double stdDev = 0.05) {
            var xDiff = PickFromGaussian(stdDev: stdDev);
            var yDiff = PickFromGaussian(stdDev: stdDev);
            var widthDiff = PickFromGaussian(stdDev: stdDev);
            var heightDiff = PickFromGaussian(stdDev: stdDev);

            var angleRadDiff = PickFromGaussian(stdDev: stdDev);
            return new Rectangle(
                new Point(rectangle.Center.X + xDiff, rectangle.Center.Y + yDiff),
                rectangle.Width + widthDiff,
                rectangle.Height + heightDiff,
                rectangle.AngleRad + angleRadDiff
            );
        }

        static Rectangle ShiftedGaussianMutate(Rectangle rectangle, double stdDev = 0.05) {
            var xDiff = PickFromGaussian(stdDev: stdDev);
            var yDiff = PickFromGaussian(stdDev: stdDev);
            // maybe it is better to scale just the width or height, but not both
            var coinFlip = random.NextDouble();
            var widthDiff = 0.0;
            var heightDiff = 0.0;
            if (coinFlip < 0.5) {
                // lets slightly bias the width and height to become larger
                widthDiff = PickFromGaussian(mean: stdDev, stdDev: stdDev);
            }
            else {
                heightDiff = PickFromGaussian(mean: stdDev, stdDev: stdDev);
            }

            var angleRadDiff = PickFromGaussian(stdDev: stdDev);
            return new Rectangle(
                new Point(rectangle.Center.X + xDiff, rectangle.Center.Y + yDiff),
                rectangle.Width + widthDiff,
                rectangle.Height + heightDiff,
                rectangle.AngleRad + angleRadDiff
            );
        }


        static Rectangle CoinFlipGaussianMutate(Rectangle rectangle, double stdDev = 0.05) {
            var xDiff = PickFromGaussian(stdDev: stdDev);
            var yDiff = PickFromGaussian(stdDev: stdDev);
            // maybe it is better to scale just the width or height, but not both
            var coinFlip = random.NextDouble();
            var widthDiff = 0.0;
            var heightDiff = 0.0;
            if (coinFlip < 0.5) {
                widthDiff = PickFromGaussian(stdDev: stdDev);
            }
            else {
                heightDiff = PickFromGaussian(stdDev: stdDev);
            }

            var angleRadDiff = PickFromGaussian(stdDev: stdDev);
            return new Rectangle(
                new Point(rectangle.Center.X + xDiff, rectangle.Center.Y + yDiff),
                rectangle.Width + widthDiff,
                rectangle.Height + heightDiff,
                rectangle.AngleRad + angleRadDiff
            );
        }

        static Rectangle UnifromMutate(Rectangle rectangle, double range) {
            // the difference should be between -range and range
            var xDiff = random.NextDouble() * range * 2 - range;
            var yDiff = random.NextDouble() * range * 2 - range;
            var widthDiff = random.NextDouble() * range * 2 - range;
            var heightDiff = random.NextDouble() * range * 2 - range;
            var angleRadDiff = random.NextDouble() * range * 2 - range;
            return new Rectangle(
                new Point(rectangle.Center.X + xDiff, rectangle.Center.Y + yDiff),
                rectangle.Width + widthDiff,
                rectangle.Height + heightDiff,
                rectangle.AngleRad + angleRadDiff
            );
        }

        static Rectangle UniformCrossover(Rectangle parent1, Rectangle parent2) {
            var xCoin = random.NextDouble();
            var yCoin = random.NextDouble();
            var widthCoin = random.NextDouble();
            var heightCoin = random.NextDouble();
            var angleCoin = random.NextDouble();

            var x = xCoin > 0.5 ? parent1.Center.X : parent2.Center.X;
            var y = yCoin > 0.5 ? parent1.Center.Y : parent2.Center.Y;
            var width = widthCoin > 0.5 ? parent1.Width : parent2.Width;
            var height = heightCoin > 0.5 ? parent1.Height : parent2.Height;
            var angle = angleCoin > 0.5 ? parent1.AngleRad : parent2.AngleRad;

            return new Rectangle(new Point(x, y), width, height, angle);
        }


        static Rectangle HeuristicCrossoverSingleWeight(Rectangle parent1, Rectangle parent2) {
            var weight = random.NextDouble();

            return new Rectangle(
                parent1.Center * weight + parent2.Center * (1 - weight),
                parent1.Width * weight + parent2.Width * (1 - weight),
                parent1.Height * weight + parent2.Height * (1 - weight),
                parent1.AngleRad * weight + parent2.AngleRad * (1 - weight)
            );
        }

        static Rectangle HeuristicCrossover(Rectangle parent1, Rectangle parent2) {
            // From http://www.tomaszgwiazda.com/heuristicX.htm
            var centerWeight = random.NextDouble();
            var widthWeight = random.NextDouble();
            var heightWeight = random.NextDouble();
            var angleWeight = random.NextDouble();

            return new Rectangle(
                parent1.Center * centerWeight + parent2.Center * (1 - centerWeight),
                parent1.Width * widthWeight + parent2.Width * (1 - widthWeight),
                parent1.Height * heightWeight + parent2.Height * (1 - heightWeight),
                parent1.AngleRad * angleWeight + parent2.AngleRad * (1 - angleWeight)
            );
        }

        static Rectangle RouletteSelect(Rectangle[] population) {
            var totalFitness = population.Sum(individual => individual.Fitness);
            var landedOn = random.NextDouble() * totalFitness;
            var offset = 0.0;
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

        static Rectangle GenerateRandomRectangle() {
            // only want an angle between 0 and pi, i.e. 0 and 180 degrees
            var rad = random.NextDouble() * Math.PI;
            var center = new Point(
                random.NextDouble() * (upperBound - lowerBound) + lowerBound,
                random.NextDouble() * (upperBound - lowerBound) + lowerBound
            );

            var width = random.NextDouble() * (upperBound - lowerBound) + lowerBound;
            var height = random.NextDouble() * (upperBound - lowerBound) + lowerBound;
            return new Rectangle(center, width, height, rad);
        }

        static double PickFromGaussian(double mean = 0, double stdDev = 0.1f) {
            // Box-Muller transform
            double u1 = 1.0 - random.NextDouble();
            double u2 = 1.0 - random.NextDouble();
            double randStdNormal = Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
            double randNormal = mean + stdDev * randStdNormal;
            return randNormal;
        }

        static bool IsRectangleInBounds(Rectangle rectangle) {
            var (a, b, c, d) = rectangle.CornerPoints;
            return IsPointInBounds(a) && IsPointInBounds(b) && IsPointInBounds(c) && IsPointInBounds(d);
        }

        static bool IsPointInBounds(Point point) {
            return point.X >= lowerBound && point.X <= upperBound &&
                   point.Y >= lowerBound && point.Y <= upperBound;
        }

        private static void GridSearch(Cloud[] clouds) {
            throw new NotImplementedException();
        }

        static (double, Cloud[]) ParseInput(IEnumerator<string> inp) {
            var seconds = double.Parse(Next(inp));
            var numClouds = int.Parse(Next(inp));
            var clouds = new Cloud[numClouds];
            for (var i = 0; i < numClouds; i++) {
                var numPoints = int.Parse(Next(inp));
                var points = new Point[numPoints];
                for (var j = 0; j < numPoints; j++) {
                    var coords = Next(inp).Split(",");
                    points[j] = new Point(double.Parse(coords[0]), double.Parse(coords[1]));
                }

                clouds[i] = new Cloud(points);
            }

            return (seconds, clouds);
        }

        static readonly IEnumerator<string> input =
            File.ReadLines("points.in").SelectMany(line => line.Split(' '))
                .GetEnumerator();

        static string Next(IEnumerator<string> inp) {
            if (!inp.MoveNext()) throw new Exception();
            return inp.Current;
        }
    }

    public class MREGeneticAlgorithm {
        int MaxEpochs { get; set; }
        int ConvergenceThreshold { get; set; }
        int PopulationSize { get; set; }

        double MutationRate { get; set; }
        double ReproductionRate { get; set; }
        double ReproductionAndMutationRate { get; set; }
        double ElitismRate { get; set; }

        Create CreationMethod { get; set; }
        Select SelectionMethod { get; set; }
        Mutate MutationMethod { get; set; }
        Reproduce ReproductionMethod { get; set; }
        Fitness FitnessMethod { get; set; }

        public MREGeneticAlgorithm(int maxEpochs, int convergenceThreshold) {
            MaxEpochs = maxEpochs;
            ConvergenceThreshold = convergenceThreshold;
        }

        public MREGeneticAlgorithm Creator(int populationSize, Create creationMethod) {
            PopulationSize = populationSize;
            CreationMethod = creationMethod;
            return this;
        }

        public MREGeneticAlgorithm Selector(Select selectionMethod) {
            SelectionMethod = selectionMethod;
            return this;
        }

        public MREGeneticAlgorithm Mutator(double mutationRate, Mutate mutationMethod) {
            MutationRate = mutationRate;
            MutationMethod = mutationMethod;
            return this;
        }

        public MREGeneticAlgorithm Reproducer(double reproductionRate, double reproductionAndMutationRate,
            Reproduce reproductionMethod) {
            ReproductionRate = reproductionRate;
            ReproductionAndMutationRate = reproductionAndMutationRate;
            ReproductionMethod = reproductionMethod;
            return this;
        }

        public MREGeneticAlgorithm Elite(double elitismRate) {
            ElitismRate = elitismRate;
            return this;
        }

        public MREGeneticAlgorithm Fitness(Fitness fitnessMethod) {
            FitnessMethod = fitnessMethod;
            return this;
        }

        public Rectangle[] Solve(Cloud[] clouds, double seconds) {
#if DEBUG
            SanityChecks();
#endif

            var bestRectangles = new Rectangle[clouds.Length];
            // todo add the time distribution

            for (var id = 0; id < clouds.Length; id++) {
                var cloud = clouds[id];

                var population = GenerateRandomPopulation(PopulationSize);

                var bypass = new Rectangle(new Point(0.5, 0.5), 0, 0);
                population[0] = bypass;

                var lastBestFitness = 0.0;
                var gensOfNoImprovement = 0;
                for (var i = 0; i < MaxEpochs; i++) {
                    //calculate fitnesses
                    foreach (var individual in population) {
                        individual.Fitness = FitnessMethod(cloud, individual);
                    }
#if DEBUG
                    BobRoss.DrawCloudWithPopulation(cloud, population, $"./{id}/gen{i}.png");
#endif

                    var bestFitness = population.Max(individual => individual.Fitness);
#if DEBUG
                    Console.WriteLine($"Generation {i}: best fitness = {bestFitness}");
#endif
                    // check for convergence
                    if (Math.Abs(bestFitness - lastBestFitness) < epsilon) {
                        gensOfNoImprovement++;
                        if (gensOfNoImprovement >= ConvergenceThreshold) {
                            var theBest = population.OrderByDescending(individual => individual.Fitness).First();
#if DEBUG
                            Console.WriteLine($"Converged after {i} generations");
#endif
                            break;
                        }
                    }
                    else {
                        gensOfNoImprovement = 0;
                    }

                    lastBestFitness = bestFitness;

                    var newPopulation = new Rectangle[PopulationSize];

                    var numElites = (int)(PopulationSize * ElitismRate);
                    var elites = ElitismMethod(population, numElites);

                    var numReproductions = (int)(PopulationSize * ReproductionRate);
                    var reproductionPool = new Rectangle[numReproductions];
                    for (var j = 0; j < numReproductions; j++) {
                        var parent1 = SelectionMethod(population);
                        var parent2 = SelectionMethod(population);
                        var child = ReproductionMethod(parent1, parent2);
                        reproductionPool[j] = child;
                    }

                    var numMutations = (int)(PopulationSize * MutationRate);
                    var mutationPool = new Rectangle[numMutations];
                    for (var j = 0; j < numMutations; j++) {
                        var parent = SelectionMethod(population);
                        var child = MutationMethod(parent);
                        mutationPool[j] = child;
                    }

                    var numReproduceAndMutate = (int)(PopulationSize * ReproductionAndMutationRate);
                    var reproduceAndMutatePool = new Rectangle[numReproduceAndMutate];
                    for (var j = 0; j < numReproduceAndMutate; j++) {
                        var parent1 = SelectionMethod(population);
                        var parent2 = SelectionMethod(population);
                        var child = ReproductionMethod(parent1, parent2);
                        child = MutationMethod(child);
                        reproduceAndMutatePool[j] = child;
                    }

                    var numNewIndividuals =
                        PopulationSize - numReproductions - numMutations - numReproduceAndMutate - numElites;
                    var newIndividuals = GenerateRandomPopulation(numNewIndividuals);

                    newPopulation = elites.Concat(reproductionPool).Concat(mutationPool).Concat(reproduceAndMutatePool)
                        .Concat(newIndividuals).ToArray();

                    Debug.Assert(newPopulation.Length == PopulationSize);

                    population = newPopulation;
                }

                bestRectangles[id] = population.OrderByDescending(individual => individual.Fitness).First();
            }

            return bestRectangles;
        }

        private void SanityChecks() {
            Debug.Assert(MutationRate + ReproductionRate + ReproductionAndMutationRate + ElitismRate <= 1);
            // check all the methods are set
            Debug.Assert(CreationMethod != null);
            Debug.Assert(SelectionMethod != null);
            Debug.Assert(MutationMethod != null);
            Debug.Assert(ReproductionMethod != null);
            Debug.Assert(FitnessMethod != null);

            var rectangle = new Rectangle(new Point(0.5, 0.5), 1, 1);
            Debug.Assert(rectangle.Contains(new Point(0.5, 0.5)));
            // on the edge is considered okay
            Debug.Assert(!rectangle.Contains(new Point(0.0, 0.0)));
            Debug.Assert(!rectangle.Contains(new Point(1.0, 1.0)));
            Debug.Assert(rectangle.Contains(new Point(1.0 - epsilon, 1.0 - epsilon)));

            // make sure the guaranteed correct rectangle is okay
            var point = new Point(0.5, 0.5);
            var rect = new Rectangle(point, 0, 0);
            // should be on the edge so okay
            Debug.Assert(!rect.Contains(point));
        }

        private Rectangle[] GenerateRandomPopulation(int size) {
            var population = new Rectangle[size];
            for (var i = 0; i < size; i++) {
                population[i] = CreationMethod();
            }

            return population;
        }

        private Rectangle[] ElitismMethod(Rectangle[] population, int topK) {
            return population.OrderByDescending(individual => individual.Fitness).Take(topK).ToArray();
        }
    }

    public class Point {
        public double X { get; }
        public double Y { get; }

        public Point() {
            X = 0;
            Y = 0;
        }

        public Point(double x, double y) {
            X = x;
            Y = y;
        }

        public Point(Point point) {
            X = point.X;
            Y = point.Y;
        }

        public override string ToString() {
            return $"({X}, {Y})";
        }

        public override bool Equals(object? obj) {
            if (obj is Point other) {
                return X.Equals(other.X) || Y.Equals(other.Y);
            }

            return false;
        }

        public override int GetHashCode() {
            return HashCode.Combine(X, Y);
        }

        public static Point operator +(Point a, Point b) {
            return new Point(a.X + b.X, a.Y + b.Y);
        }

        public static Point operator -(Point a, Point b) {
            return new Point(a.X - b.X, a.Y - b.Y);
        }

        public static Point operator *(Point a, double scalar) {
            return new Point(a.X * scalar, a.Y * scalar);
        }

        public static double Dot(Point a, Point b) {
            return a.X * b.X + a.Y * b.Y;
        }
    }

    public class Cloud {
        public Point[] Points { get; }

        public Cloud(Point[] points) {
            Points = points;
        }

        public (Point[] inside, Point[] outside) Split(Rectangle rectangle) {
            var inside = new List<Point>();
            var outside = new List<Point>();

            foreach (var point in Points) {
                if (rectangle.Contains(point)) {
                    inside.Add(point);
                }
                else {
                    outside.Add(point);
                }
            }

            Debug.Assert(inside.Count + outside.Count == Points.Length);

            return (inside.ToArray(), outside.ToArray());
        }
    }

// for now we just focus on axis-aligned rectangles
    public class Rectangle {
        public Point Center { get; }
        public double Width { get; }
        public double Height { get; }
        public double AngleRad { get; }
        public double Area => Width * Height;
        public double Fitness { get; set; }
        public (Point, Point, Point, Point) CornerPoints { get; }

        public Rectangle(Point center, double width, double height, double angleRad = 0) {
            Center = center;
            Width = width;
            Height = height;
            AngleRad = angleRad % Math.PI;
            CornerPoints = GetCornerPoints();
        }

        public Rectangle(Rectangle rectangle) {
            Center = rectangle.Center;
            Width = rectangle.Width;
            Height = rectangle.Height;
            AngleRad = rectangle.AngleRad % Math.PI;
            CornerPoints = GetCornerPoints();
        }

        private (Point a, Point b, Point c, Point d) GetCornerPoints() {
            var halfWidth = Width / 2;
            var halfHeight = Height / 2;

            // Calculate the rotation matrix components
            var cosTheta = Math.Cos(AngleRad);
            var sinTheta = Math.Sin(AngleRad);

            // Calculate the coordinates of the four corners, anti-clockwise order
            var aX = Center.X + (halfWidth * cosTheta) - (halfHeight * sinTheta);
            var aY = Center.Y + (halfWidth * sinTheta) + (halfHeight * cosTheta);
            var a = new Point(aX, aY);

            var bX = Center.X - (halfWidth * cosTheta) - (halfHeight * sinTheta);
            var bY = Center.Y - (halfWidth * sinTheta) + (halfHeight * cosTheta);
            var b = new Point(bX, bY);

            var cX = Center.X - (halfWidth * cosTheta) + (halfHeight * sinTheta);
            var cY = Center.Y - (halfWidth * sinTheta) - (halfHeight * cosTheta);
            var c = new Point(cX, cY);

            var dX = Center.X + (halfWidth * cosTheta) + (halfHeight * sinTheta);
            var dY = Center.Y + (halfWidth * sinTheta) - (halfHeight * cosTheta);
            var d = new Point(dX, dY);

            return (a, b, c, d);
        }

        public bool Contains(Point m) {
            /*
            //https://stackoverflow.com/questions/17136084/checking-if-a-point-is-inside-a-rotated-rectangle
            var (a, b, c, d) = CornerPoints;
            var areaSum = AreaOfTriangle(a, p, d) + AreaOfTriangle(d, p, c) + AreaOfTriangle(c, p, b) +
                          AreaOfTriangle(p, b, a);
            var areaIsGreaterThanRectangle = Math.Abs(areaSum - Area) > 0.00001;
            // If this sum is greater, then point p is outside the rectangle.
            return !areaIsGreaterThanRectangle;
            */

            //https://math.stackexchange.com/questions/190111/how-to-check-if-a-point-is-inside-a-rectangle
            //https://stackoverflow.com/questions/2752725/finding-whether-a-point-lies-inside-a-rectangle-or-not#:~:text=In%20any%20case%2C%20for%20any,test%20%2D%20the%20point%20is%20inside.
            var (a, b, c, d) = CornerPoints;
            var am = m - a;
            var ab = b - a;
            var ad = d - a;

            return 0 < Point.Dot(am, ab) && Point.Dot(am, ab) < Point.Dot(ab, ab) &&
                   0 < Point.Dot(am, ad) && Point.Dot(am, ad) < Point.Dot(ad, ad);
        }

        private double AreaOfTriangle(Point a, Point b, Point c) {
            return Math.Abs(
                (b.X * a.Y - a.X * b.Y)
                + (c.X * b.Y - b.X * c.Y)
                + (a.X * c.Y - c.X * a.Y)
            ) / 2;
        }

        public string Output() {
            var (a, b, c, d) = CornerPoints;
            return $"{a.X},{a.Y} {b.X},{b.Y} {c.X},{c.Y} {d.X},{d.Y}";
        }

        public override string ToString() {
            return
                $"(center: {Center}, width: {Width}, height: {Height}, angleRad: {AngleRad}, area: {Area}, fitness: {Fitness})";
        }
    }

    public class BobRoss {
        public static void DrawRectangle(Rectangle rectangle, string path, int dim = 1000, int pointSize = 3,
            int border = 10) {
            var bitmap = new SKBitmap(dim + 2 * border, dim + 2 * border);
            var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);

            var paint = new SKPaint();
            paint.StrokeWidth = 1;
            paint.Color = SKColors.Blue;

            var (a, b, c, d) = rectangle.CornerPoints;

            // Invert Y-coordinates for each corner, since the origin is at the top left
            var aY = 1 - a.Y;
            var bY = 1 - b.Y;
            var cY = 1 - c.Y;
            var dY = 1 - d.Y;

            canvas.DrawLine((float)a.X * dim + border, (float)aY * dim + border, (float)b.X * dim + border,
                (float)bY * dim + border, paint);
            canvas.DrawLine((float)b.X * dim + border, (float)bY * dim + border, (float)c.X * dim + border,
                (float)cY * dim + border, paint);
            canvas.DrawLine((float)c.X * dim + border, (float)cY * dim + border, (float)d.X * dim + border,
                (float)dY * dim + border, paint);
            canvas.DrawLine((float)d.X * dim + border, (float)dY * dim + border, (float)a.X * dim + border,
                (float)aY * dim + border, paint);

            paint.Color = SKColors.Red;
            paint.StrokeWidth = pointSize;
            canvas.DrawPoint((float)(rectangle.Center.X * dim) + border,
                (float)(1 - rectangle.Center.Y) * dim + border,
                paint);

            var fs = new SKFileWStream(path);
            bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
        }

        public static void DrawCloud(Cloud cloud, string path, int dim = 1000, int pointSize = 3, int border = 10) {
            var bitmap = new SKBitmap(dim + 2 * border, dim + 2 * border);
            var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);

            var paint = new SKPaint();
            paint.StrokeWidth = pointSize;
            paint.Color = SKColors.Red;

            foreach (var point in cloud.Points) {
                // Invert the Y-coordinate to change the origin to the bottom left
                canvas.DrawPoint((float)(point.X * dim + border), (float)(1 - point.Y) * dim + border, paint);
            }

            var fs = new SKFileWStream(path);
            bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
        }

        public static void DrawCloudWithPopulation(Cloud cloud, Rectangle[] population, string path, int dim = 1000,
            int pointSize = 3, int border = 10) {
            var bitmap = new SKBitmap(dim + 2 * border, dim + 2 * border);
            var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.White);

            var paint = new SKPaint();
            paint.StrokeWidth = pointSize;

            var currentBest = population.OrderBy(individual => individual.Fitness).Last();
            // order by fitness so that the best is drawn last
            population = population.OrderBy(individual => individual.Fitness).ToArray();
            for (var i = 0; i < population.Length; i++) {
                var individual = population[i];
                var (a, b, c, d) = individual.CornerPoints;

                // Invert Y-coordinates for each corner, since the origin is at the top left
                var aY = 1 - a.Y;
                var bY = 1 - b.Y;
                var cY = 1 - c.Y;
                var dY = 1 - d.Y;

                if (individual == currentBest) {
                    paint.Color = SKColors.Fuchsia;
                }
                else {
                    paint.Color = SKColors.Blue;
                }

                canvas.DrawLine((float)a.X * dim + border, (float)aY * dim + border, (float)b.X * dim + border,
                    (float)bY * dim + border, paint);
                canvas.DrawLine((float)b.X * dim + border, (float)bY * dim + border, (float)c.X * dim + border,
                    (float)cY * dim + border, paint);
                canvas.DrawLine((float)c.X * dim + border, (float)cY * dim + border, (float)d.X * dim + border,
                    (float)dY * dim + border, paint);
                canvas.DrawLine((float)d.X * dim + border, (float)dY * dim + border, (float)a.X * dim + border,
                    (float)aY * dim + border, paint);
            }

            var (inside, outside) = cloud.Split(currentBest);

            paint.Color = SKColors.Green;
            foreach (var point in outside) {
                canvas.DrawPoint((float)(point.X * dim + border), (float)(1 - point.Y) * dim + border, paint);
            }

            paint.Color = SKColors.Red;
            foreach (var point in inside) {
                canvas.DrawPoint((float)(point.X * dim + border), (float)(1 - point.Y) * dim + border, paint);
            }

            var fs = new SKFileWStream(path);
            bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
        }
    }
}