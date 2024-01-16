using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using SkiaSharp;

public static class Globals {
    public const float Epsilon = 0.00001f;
    public const float LowerBound = 0;
    public const float UpperBound = 1;
}

namespace MaxEmptyRectangle {
    using static Globals;

    // functional interfaces, i.e. delegates
    public delegate Rectangle MutationMethod(Rectangle rectangle, float stdDev = 0.05f);

    public delegate Rectangle ReproductionMethod(Rectangle parent1, Rectangle parent2);

    public delegate Rectangle SelectionMethod(Rectangle[] population);

    public delegate float FitnessMethod(Cloud cloud, Rectangle rectangle);

    public delegate Rectangle CreationMethod(Cloud cloud);


    public class MreGeneticAlgorithm {
        // The idea of building this class with delegates etc. was so I could easily swap out different methods
        // and also to make it easier to implement the grid search, but the grid search failed :(
        int MaxEpochs { get; set; }
        int ConvergenceThreshold { get; set; }
        int PopulationSize { get; set; }

        float MutationRate { get; set; }
        float ReproductionRate { get; set; }
        float ReproductionAndMutationRate { get; set; }
        float ElitismRate = 0.1f;

        CreationMethod Create { get; set; }
        SelectionMethod Select { get; set; }
        MutationMethod Mutate { get; set; }
        ReproductionMethod Reproduce { get; set; }
        FitnessMethod Fitness { get; set; }

        public MreGeneticAlgorithm(int maxEpochs, int convergenceThreshold) {
            MaxEpochs = maxEpochs;
            ConvergenceThreshold = convergenceThreshold;
        }

        public MreGeneticAlgorithm Creator(int populationSize, CreationMethod creationMethod) {
            PopulationSize = populationSize;
            Create = creationMethod;
            return this;
        }

        public MreGeneticAlgorithm Selector(SelectionMethod selectionMethod) {
            Select = selectionMethod;
            return this;
        }

        public MreGeneticAlgorithm Mutator(float mutationRate, MutationMethod mutationMethod) {
            MutationRate = mutationRate;
            Mutate = mutationMethod;
            return this;
        }

        public MreGeneticAlgorithm Reproducer(float reproductionRate, float reproductionAndMutationRate,
            ReproductionMethod reproductionMethod) {
            ReproductionRate = reproductionRate;
            ReproductionAndMutationRate = reproductionAndMutationRate;
            Reproduce = reproductionMethod;
            return this;
        }

        public MreGeneticAlgorithm FitnessScore(FitnessMethod fitnessMethodMethod) {
            Fitness = fitnessMethodMethod;
            return this;
        }

        public Rectangle[] Solve(Cloud[] clouds, double seconds) {
            // this is the main method that runs the genetic algorithm whilst keeping track of time
            var startTime = Stopwatch.StartNew();
#if DEBUG
            SanityChecks();
#endif
            var iterations = new int[clouds.Length];
            var populations = new Rectangle[clouds.Length][];
            var converged = new bool[clouds.Length];
            var remainingClouds = clouds.Length;

            // initialize the populations, we add the bypass rectangle to the first index to make sure we always have
            // a rectangle that is guaranteed to be correct
            // Im aware that storing all the populations in memory is not ideal, but it was done so that I could
            // allocate each cloud an amount of time and if they converged early, they would not waste time
            // and I could come back to the non-converged clouds later and continue their search using the leftover time
            var bypass = new Rectangle(new Vector2(0.5f, 0.5f), 0, 0);
            for (var i = 0; i < clouds.Length; i++) {
                populations[i] = GenerateRandomPopulation(PopulationSize, clouds[i]);
                populations[i][0] = bypass;
            }

            var bestRectangles = new Rectangle[clouds.Length];
            for (var i = 0; i < clouds.Length; i++) {
                bestRectangles[i] = bypass;
            }

            var remainingTime = seconds - startTime.Elapsed.TotalSeconds;
            while (remainingTime > 0.1f && remainingClouds > 0) {
#if DEBUG
                Console.WriteLine($"Remaining time: {remainingTime} seconds, remaining clouds: {remainingClouds}");
#endif
                var timePerCloud = remainingTime / remainingClouds;
                for (var id = 0; id < clouds.Length; id++) {
                    if (converged[id]) continue;

                    var cloudStartTime = Stopwatch.StartNew();
                    var cloud = clouds[id];
                    var currentPopulation = populations[id];

                    var lastBestFitness = 0.0;
                    var epochsOfNoImprovement = 0;
                    var durationLastEpoch = 0.0;
                    for (var i = 0; i < MaxEpochs; i++) {
                        // just to be safe because I dont want 0 points
                        if (startTime.Elapsed.TotalSeconds > seconds) {
                            goto killSwitch;
                        }


                        var epochStartTime = Stopwatch.StartNew();

                        // ------- Has this clouds time run out? -------
                        if (cloudStartTime.Elapsed.TotalSeconds + durationLastEpoch > timePerCloud) {
                            goto nextCloud;
                        }

                        // calculate fitness scores
                        var bestFitness = 0.0;
                        foreach (var individual in currentPopulation) {
                            var fitness = Fitness(cloud, individual);
                            individual.Score = fitness;
                            if (fitness > bestFitness) {
                                bestFitness = fitness;
                            }
                        }
#if DEBUG
                        //Console.WriteLine($"Cloud {id}, epoch {iterations[id]}, best fitness: {bestFitness}");
                        BobRoss.DrawCloudWithPopulation(cloud, currentPopulation, $"./{id}/gen{iterations[id]}.png");
#endif

                        // ------- Has this clouds population converged? -------
                        if (Math.Abs(bestFitness - lastBestFitness) < Epsilon) {
                            epochsOfNoImprovement++;
                            if (epochsOfNoImprovement >= ConvergenceThreshold) {
#if DEBUG
                                Console.WriteLine($"Cloud {id} has converged after {iterations[id]} iterations");
#endif
                                converged[id] = true;
                                remainingClouds--;
                                goto nextCloud;
                            }
                        }
                        else {
                            // reset the counter as we have improved
                            epochsOfNoImprovement = 0;
                        }

                        // ------- Create new population -------
                        var elitePool = GetElite(currentPopulation, ElitismRate);
                        var reproductionPool = GetReproductions(currentPopulation, ReproductionRate);
                        var mutatedPool = GetMutated(currentPopulation, MutationRate);
                        var reproduceAndMutatePool = GetReproductions(currentPopulation, ReproductionAndMutationRate);
                        for (var j = 0; j < reproduceAndMutatePool.Length; j++) {
                            reproduceAndMutatePool[j] = Mutate(reproduceAndMutatePool[j]);
                        }

                        var newPopulation = elitePool.Concat(reproductionPool).Concat(mutatedPool)
                            .Concat(reproduceAndMutatePool).ToArray();
                        var numNewIndividuals = PopulationSize - newPopulation.Length;
                        newPopulation = newPopulation.Concat(GenerateRandomPopulation(numNewIndividuals, cloud))
                            .ToArray();

                        Debug.Assert(newPopulation.Length == PopulationSize);

                        // bookkeeping
                        currentPopulation = newPopulation;
                        lastBestFitness = bestFitness;
                        durationLastEpoch = epochStartTime.Elapsed.TotalSeconds;
                        iterations[id]++;
                    }

                    nextCloud:
                    // more bookkeeping so that we can resume this cloud later
                    populations[id] = currentPopulation;
                    bestRectangles[id] = currentPopulation.OrderByDescending(individual => individual.Score).First();
                }

                remainingTime = seconds - startTime.Elapsed.TotalSeconds;
            }

            killSwitch:
#if DEBUG
            var wastedTime = seconds - startTime.Elapsed.TotalSeconds;
            Console.WriteLine($"Solve time: {startTime.Elapsed.TotalSeconds} seconds");
            Console.WriteLine($"Wasted time: {wastedTime} seconds");
#endif
            return bestRectangles;
        }

        private Rectangle[] GenerateRandomPopulation(int size, Cloud cloud) {
            var population = new Rectangle[size];
            for (var i = 0; i < size; i++) {
                population[i] = Create(cloud);
            }

            return population;
        }

        private Rectangle[] GetElite(Rectangle[] population, float rate) {
            // want to keep the best individuals so that the population does not deteriorate
            var numElites = (int)(population.Length * rate);
            return population.OrderByDescending(individual => individual.Score).Take(numElites).ToArray();
        }

        private Rectangle[] GetReproductions(Rectangle[] population, float rate) {
            var numReproductions = (int)(population.Length * rate);
            var reproductionPool = new Rectangle[numReproductions];
            for (var j = 0; j < numReproductions; j++) {
                var parent1 = Select(population);
                var parent2 = Select(population);
                var child = Reproduce(parent1, parent2);
                reproductionPool[j] = child;
            }

            return reproductionPool;
        }

        private Rectangle[] GetMutated(Rectangle[] population, float rate) {
            var numMutations = (int)(population.Length * rate);
            var mutationPool = new Rectangle[numMutations];
            for (var j = 0; j < numMutations; j++) {
                var parent = Select(population);
                var child = Mutate(parent);
                mutationPool[j] = child;
            }

            return mutationPool;
        }

        private void SanityChecks() {
            // I was crazy once, the put me in a room, a rubber room, a rubber room with rats, I hate rats.
            Debug.Assert(MutationRate + ReproductionRate + ReproductionAndMutationRate + ElitismRate < 1);
            // check all the methods are set
            Debug.Assert(Create != null);
            Debug.Assert(Select != null);
            Debug.Assert(Mutate != null);
            Debug.Assert(Reproduce != null);
            Debug.Assert(Fitness != null);

            var rectangle = new Rectangle(new Vector2(0.5f, 0.5f), 1, 1);
            Debug.Assert(rectangle.Contains(new Vector2(0.5f, 0.5f)));
            // on the edge is considered okay
            Debug.Assert(!rectangle.Contains(new Vector2(0.0f, 0.0f)));
            Debug.Assert(!rectangle.Contains(new Vector2(1.0f, 1.0f)));
            Debug.Assert(rectangle.Contains(new Vector2(1.0f - Epsilon, 1.0f - Epsilon)));

            // make sure the guaranteed correct rectangle is okay
            var point = new Vector2(0.5f, 0.5f);
            var rect = new Rectangle(point, 0, 0);
            // should be on the edge so okay
            Debug.Assert(!rect.Contains(point));
        }
    }

    public class MaxEmptyRectangle {
        static Random random = new Random();

        public static void Main() {
            var startTime = Stopwatch.StartNew();
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            using var outp = new StreamWriter("points.out");
            var (seconds, clouds) = ParseInput(input);

            // I tried to implement a grid search to optimize the hyperparameters, but it failed :(
            //GridSearch(clouds);

            // setup the genetic algorithm
            MreGeneticAlgorithm algo = new MreGeneticAlgorithm(500, 100);
            algo.Creator(200, RandomRectangleInCircle);
            algo.Selector(RouletteSelect);
            algo.Mutator(0.6f, CoinFlipGaussianMutate);
            algo.Reproducer(0.1f, 0.1f, HeuristicCrossover);
            algo.FitnessScore(Fitness);
#if DEBUG       
            for (var i = 0; i < clouds.Length; i++) {
                var cloud = clouds[i];
                Directory.CreateDirectory($"./{i}");
                BobRoss.DrawCloud(cloud, $"./{i}/cloud.png");
            }
#endif

            // remove some time to be safe and for warmup
            var reserveTime = 0.3 + (DateTime.Now - Process.GetCurrentProcess().StartTime).TotalSeconds;
            var actualSeconds = seconds - reserveTime;
            Debug.Assert(actualSeconds > 0);
#if DEBUG
            Console.WriteLine($"Actual seconds: {actualSeconds}");
#endif

            var bestRectangles = algo.Solve(clouds, actualSeconds);
            var output = "";
            for (var i = 0; i < clouds.Length; i++) {
                var best = bestRectangles[i];
                output += best.Output() + "\n";
            }

            outp.Write(output);
            outp.Close();
#if DEBUG
            Console.WriteLine($"Total time: {startTime.Elapsed.TotalSeconds} seconds");
            for (var i = 0; i < clouds.Length; i++) {
                var cloud = clouds[i];
                var best = bestRectangles[i];
                Console.WriteLine($"Best area for cloud {i}: {best.Area}");
                BobRoss.DrawCloudWithPopulation(cloud, new[] { best }, $"./{i}/best.png");
            }
#endif
        }

        public static float Fitness(Cloud cloud, Rectangle rectangle) {
            // The fitness function has 3 levels of fitness:
            // 1. If the rectangle is outside the bounds of the unit square, it is given a fitness of 0-1 depending on
            //    how many corners are outside the bounds
            // 2. If the rectangle is in the bounds of the unit square, but contains points, it is given a fitness of
            //    1-3 depending on how many points it contains and the area of the rectangle
            // 3. If the rectangle is in the bounds of the unit square and contains no points, it is given a fitness of
            //    3-4 depending on the area of the rectangle

            var (a, b, c, d) = rectangle.CornerPoints;
            var numCornersOutOfBounds = 0;
            if (!IsPointInBounds(a)) numCornersOutOfBounds++;
            if (!IsPointInBounds(b)) numCornersOutOfBounds++;
            if (!IsPointInBounds(c)) numCornersOutOfBounds++;
            if (!IsPointInBounds(d)) numCornersOutOfBounds++;

            if (numCornersOutOfBounds > 0) {
                return numCornersOutOfBounds / 4.0f;
            }

            var inside = cloud.NumPointsInside(rectangle);
            if (inside > 0) {
                return ((float)(cloud.Points.Length - inside) / cloud.Points.Length) + rectangle.Area + 1;
            }

            // want this to always be highest
            return rectangle.Area + 3;
        }

        // ------- Creation Methods -------

        public static Rectangle RandomRectangle(Cloud cloud) {
            // only want an angle between 0 and pi, i.e. 0 and 180 degrees
            var rad = NextFloat() * MathF.PI;
            var center = new Vector2(
                NextFloat() * (UpperBound - LowerBound) + LowerBound,
                NextFloat() * (UpperBound - LowerBound) + LowerBound
            );

            var width = NextFloat() * (UpperBound - LowerBound) + LowerBound;
            var height = NextFloat() * (UpperBound - LowerBound) + LowerBound;
            return new Rectangle(center, width, height, rad);
        }

        public static Rectangle RandomRectangleInCircle(Cloud cloud) {
            var rad = NextFloat() * MathF.PI;
            var center = new Vector2(
                NextFloat() * (UpperBound - LowerBound) + LowerBound,
                NextFloat() * (UpperBound - LowerBound) + LowerBound
            );

            // find the closest point to the center, including the bounds
            var shortestDistanceToAPoint = cloud.Points.Min(point => Vector2.Distance(point, center));
            var radius = MathF.Min(shortestDistanceToAPoint,
                MathF.Min(1 - center.X,
                    MathF.Min(1 - center.Y, MathF.Min(center.X, center.Y))));

            // use good old pythagoras to calculate the width and height of the square
            var width = MathF.Sqrt(2) * radius;
            return new Rectangle(center, width, width, rad);
        }

        public static Rectangle RouletteSelect(Rectangle[] population) {
            // well, its roulette selection, what else is there to say? You spin the wheel and you get a rectangle
            var totalFitness = population.Sum(individual => individual.Score);
            var landedOn = NextFloat() * totalFitness;
            var offset = 0.0;
            var selected = 0;

            for (int i = 0; i < population.Length; i++) {
                offset += population[i].Score;
                if (landedOn <= offset) {
                    selected = i;
                    break;
                }
            }

            return population[selected];
        }

        public static Rectangle GaussianMutate(Rectangle rectangle, float stdDev = 0.025f) {
            // adds a random number from a gaussian distribution with mean 0 and stdDev stdDev to each parameter
            var xDiff = PickFromGaussian(stdDev: stdDev);
            var yDiff = PickFromGaussian(stdDev: stdDev);
            var widthDiff = PickFromGaussian(stdDev: stdDev);
            var heightDiff = PickFromGaussian(stdDev: stdDev);

            var angleRadDiff = PickFromGaussian(stdDev: stdDev);
            return new Rectangle(
                new Vector2(rectangle.Center.X + xDiff, rectangle.Center.Y + yDiff),
                rectangle.Width + widthDiff,
                rectangle.Height + heightDiff,
                rectangle.AngleRad + angleRadDiff
            );
        }

        public static Rectangle ShiftedGaussianMutate(Rectangle rectangle, float stdDev = 0.05f) {
            var xDiff = PickFromGaussian(stdDev: stdDev);
            var yDiff = PickFromGaussian(stdDev: stdDev);

            // lets slightly bias the width and height to become larger
            var widthDiff = PickFromGaussian(mean: stdDev, stdDev: stdDev);
            var heightDiff = PickFromGaussian(mean: stdDev, stdDev: stdDev);

            var angleRadDiff = PickFromGaussian(stdDev: stdDev);
            return new Rectangle(
                new Vector2(rectangle.Center.X + xDiff, rectangle.Center.Y + yDiff),
                rectangle.Width + widthDiff,
                rectangle.Height + heightDiff,
                rectangle.AngleRad + angleRadDiff
            );
        }


        public static Rectangle CoinFlipGaussianMutate(Rectangle rectangle, float stdDev = 0.05f) {
            var xDiff = PickFromGaussian(stdDev: stdDev);
            var yDiff = PickFromGaussian(stdDev: stdDev);
            // throw a coin to decide if we want to change the width or height
            var coinFlip = NextFloat();
            var widthDiff = 0.0f;
            var heightDiff = 0.0f;
            if (coinFlip < 0.5f) {
                // again slightly bias the width and height to become larger
                widthDiff = PickFromGaussian(mean: stdDev, stdDev: stdDev);
            }
            else {
                heightDiff = PickFromGaussian(mean: stdDev, stdDev: stdDev);
            }

            // throw a coin to decide if we want to rotate
            coinFlip = NextFloat();
            var angleRadDiff = 0.0f;
            if (coinFlip < 0.5f) {
                angleRadDiff = PickFromGaussian(stdDev: stdDev);
            }

            return new Rectangle(
                new Vector2(rectangle.Center.X + xDiff, rectangle.Center.Y + yDiff),
                rectangle.Width + widthDiff,
                rectangle.Height + heightDiff,
                rectangle.AngleRad + angleRadDiff
            );
        }

        public static Rectangle UniformCrossover(Rectangle parent1, Rectangle parent2) {
            // for each parameter, we throw a coin to decide which parent to take the value from
            var xCoin = NextFloat();
            var yCoin = NextFloat();
            var widthCoin = NextFloat();
            var heightCoin = NextFloat();
            var angleCoin = NextFloat();

            var x = xCoin > 0.5 ? parent1.Center.X : parent2.Center.X;
            var y = yCoin > 0.5 ? parent1.Center.Y : parent2.Center.Y;
            var width = widthCoin > 0.5 ? parent1.Width : parent2.Width;
            var height = heightCoin > 0.5 ? parent1.Height : parent2.Height;
            var angle = angleCoin > 0.5 ? parent1.AngleRad : parent2.AngleRad;

            return new Rectangle(new Vector2(x, y), width, height, angle);
        }

        public static Rectangle HeuristicCrossover(Rectangle parent1, Rectangle parent2) {
            // From http://www.tomaszgwiazda.com/heuristicX.htm
            var centerWeight = NextFloat();
            var widthWeight = NextFloat();
            var heightWeight = NextFloat();
            var angleWeight = NextFloat();

            return new Rectangle(
                parent1.Center * centerWeight + parent2.Center * (1 - centerWeight),
                parent1.Width * widthWeight + parent2.Width * (1 - widthWeight),
                parent1.Height * heightWeight + parent2.Height * (1 - heightWeight),
                parent1.AngleRad * angleWeight + parent2.AngleRad * (1 - angleWeight)
            );
        }

        public static float PickFromGaussian(float mean = 0, float stdDev = 0.1f) {
            // Box-Muller transform
            float u1 = 1 - NextFloat();
            float u2 = 1 - NextFloat();
            float randStdNormal = MathF.Sqrt(-2.0f * MathF.Log(u1)) * MathF.Sin(2.0f * MathF.PI * u2);
            float randNormal = mean + stdDev * randStdNormal;
            return randNormal;
        }

        public static float NextFloat() {
            // returns a random float between 0 and 1, I dont know if this is numerically stable, but it works
            return (float)random.NextDouble();
        }

        public static bool IsRectangleInBounds(Rectangle rectangle) {
            var (a, b, c, d) = rectangle.CornerPoints;
            return IsPointInBounds(a) && IsPointInBounds(b) && IsPointInBounds(c) && IsPointInBounds(d);
        }

        public static bool IsPointInBounds(Vector2 point) {
            return point.X >= LowerBound && point.X <= UpperBound &&
                   point.Y >= LowerBound && point.Y <= UpperBound;
        }


        public static (float, Cloud[]) ParseInput(IEnumerator<string> inp) {
            var seconds = float.Parse(Next(inp));
            var numClouds = int.Parse(Next(inp));
            var clouds = new Cloud[numClouds];
            for (var i = 0; i < numClouds; i++) {
                var numPoints = int.Parse(Next(inp));
                var points = new Vector2[numPoints];
                for (var j = 0; j < numPoints; j++) {
                    var coords = Next(inp).Split(",");
                    points[j] = new Vector2(float.Parse(coords[0]), float.Parse(coords[1]));
                }

                clouds[i] = new Cloud(points);
            }

            return (seconds, clouds);
        }

        public static readonly IEnumerator<string> input =
            File.ReadLines("points.in").SelectMany(line => line.Split(' '))
                .GetEnumerator();

        public static string Next(IEnumerator<string> inp) {
            if (!inp.MoveNext()) throw new Exception();
            return inp.Current;
        }

        /*
        public static void GridSearch(Cloud[] clouds) {
            // possible hyperparameters and methods
            var creationMethods = new CreationMethod[] {
                GenerateRandomRectangle
            };
            var selectionMethods = new SelectionMethod[] {
                RouletteSelect,
            };
            var mutateMethods = new MutationMethod[] {
                GaussianMutate,
                ShiftedGaussianMutate,
                CoinFlipGaussianMutate,
            };
            var reproductionMethods = new ReproductionMethod[] {
                UniformCrossover,
                HeuristicCrossover,
                HeuristicCrossoverSingleWeight
            };
            var fitnessMethods = new FitnessMethod[] {
                Fitness
            };
            var populationSizes = new int[] {
                10,
                50,
                100,
                200,
                300,
                500
            };
            var maxEpochs = new int[] {
                50,
                100,
                150,
                200,
                250,
                300,
                500
            };
            var convergenceThresholds = new int[] {
                10,
                20,
                30,
                40,
                50,
                100
            };
            // rates need to add up to 0.8 because we always have 0.1 for elitism and 0.1 for new individuals
            var rates = new (float, float, float)[] {
                (0.8f, 0.0f, 0.0f),
                (0.0f, 0.8f, 0.0f),
                (0.0f, 0.0f, 0.8f),
                (0.4f, 0.4f, 0.0f),
                (0.4f, 0.0f, 0.4f),
                (0.0f, 0.4f, 0.4f),
                (0.2f, 0.2f, 0.2f),
            };

            var standardDeviations = new float[] {
                0.01f,
                0.025f,
                0.05f,
                0.1f,
            };

            var iterations = 100;
            var results = new List<(MREGeneticAlgorithm, int, float[])>();
            foreach (var maxEpoch in maxEpochs) {
                foreach (var threshold in convergenceThresholds) {
                    var algo = new MREGeneticAlgorithm(maxEpoch, threshold);
                    foreach (var rate in rates) {
                        foreach (var populationSize in populationSizes) {
                            foreach (var create in creationMethods) {
                                algo.Creator(populationSize, create);
                                foreach (var fitness in fitnessMethods) {
                                    algo.FitnessScore(fitness);
                                    foreach (var select in selectionMethods) {
                                        algo.Selector(select);
                                        foreach (var stdDev in standardDeviations) {
                                            foreach (var mutate in mutateMethods) {
                                                algo.Mutator(rate.Item1, mutate);
                                                foreach (var reproduce in reproductionMethods) {
                                                    algo.Reproducer(rate.Item2, rate.Item3, reproduce);
                                                    for (var i = 0; i < iterations; i++) {
                                                        var bestRectangles = algo.Solve(clouds, 25);
                                                        var areas = new float[clouds.Length];
                                                        for (var j = 0; j < clouds.Length; j++) {
                                                            areas[j] = bestRectangles[j].Area;
                                                        }

                                                        results.Add((algo, i, areas));
                                                    }

                                                    Console.WriteLine($"Finished algo {results.Count / iterations}");
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            Console.WriteLine($"Results: {results.Count}");
        }
        */
    }

    public class Cloud {
        public Vector2[] Points { get; }

        public Cloud(Vector2[] points) {
            Points = points;
        }

        public int NumPointsInside(Rectangle rectangle) {
            // fast version of Split which is used in the fitness function
            var inside = 0;
            foreach (var point in Points) {
                if (rectangle.Contains(point)) {
                    inside++;
                }
            }

            return inside;
        }

        public (Vector2[] inside, Vector2[] outside) Split(Rectangle rectangle) {
            // slow, just used for BobRoss
            var inside = new List<Vector2>();
            var outside = new List<Vector2>();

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
        public Vector2 Center { get; }
        public float Width { get; }
        public float Height { get; }
        public float AngleRad { get; }
        public float Area => Width * Height;
        public float Score { get; set; }
        public (Vector2, Vector2, Vector2, Vector2) CornerPoints { get; }

        public Rectangle(Vector2 center, float width, float height, float angleRad = 0) {
            Center = center;
            Width = width;
            Height = height;
            AngleRad = angleRad % MathF.PI;
            CornerPoints = GetCornerPoints();
        }

        private (Vector2 a, Vector2 b, Vector2 c, Vector2 d) GetCornerPoints() {
            var halfWidth = Width / 2;
            var halfHeight = Height / 2;

            // Calculate the rotation matrix components
            var cosTheta = MathF.Cos(AngleRad);
            var sinTheta = MathF.Sin(AngleRad);

            // Calculate the coordinates of the four corners, anti-clockwise order
            var aX = Center.X + (halfWidth * cosTheta) - (halfHeight * sinTheta);
            var aY = Center.Y + (halfWidth * sinTheta) + (halfHeight * cosTheta);
            var a = new Vector2(aX, aY);

            var bX = Center.X - (halfWidth * cosTheta) - (halfHeight * sinTheta);
            var bY = Center.Y - (halfWidth * sinTheta) + (halfHeight * cosTheta);
            var b = new Vector2(bX, bY);

            var cX = Center.X - (halfWidth * cosTheta) + (halfHeight * sinTheta);
            var cY = Center.Y - (halfWidth * sinTheta) - (halfHeight * cosTheta);
            var c = new Vector2(cX, cY);

            var dX = Center.X + (halfWidth * cosTheta) + (halfHeight * sinTheta);
            var dY = Center.Y + (halfWidth * sinTheta) - (halfHeight * cosTheta);
            var d = new Vector2(dX, dY);

            return (a, b, c, d);
        }

        public bool Contains(Vector2 m) {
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

            return 0 < Vector2.Dot(am, ab) && Vector2.Dot(am, ab) < Vector2.Dot(ab, ab) &&
                   0 < Vector2.Dot(am, ad) && Vector2.Dot(am, ad) < Vector2.Dot(ad, ad);
        }

        private float AreaOfTriangle(Vector2 a, Vector2 b, Vector2 c) {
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
                $"(center: {Center}, width: {Width}, height: {Height}, angleRad: {AngleRad}, area: {Area}, fitness: {Score})";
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

            var currentBest = population.OrderBy(individual => individual.Score).Last();
            // order by score so that the best is drawn last
            population = population.OrderBy(individual => individual.Score).ToArray();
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
                canvas.DrawPoint((point.X * dim + border), (1 - point.Y) * dim + border, paint);
            }

            paint.Color = SKColors.Red;
            foreach (var point in inside) {
                canvas.DrawPoint((point.X * dim + border), (1 - point.Y) * dim + border, paint);
            }

            var fs = new SKFileWStream(path);
            bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
        }
    }
}