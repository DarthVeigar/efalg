using System.Globalization;
using Gurobi;
using SkiaSharp;

namespace Gerrymandering;

class Gerrymandering {
    static readonly IEnumerator<string> blueInput = File.ReadLines("democrats.txt").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static readonly IEnumerator<string> redInput = File.ReadLines("republicans.txt").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next(IEnumerator<string> inp) {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;

        using var env = new GRBEnv();
        using var model = new GRBModel(env);

        // ! read input from democrats.txt and republicans.txt
        var mapX = int.Parse(Next(blueInput));
        var mapY = int.Parse(Next(blueInput));
        // skip map dimensions
        Next(redInput);
        Next(redInput);

        var map = new Map(mapX, mapY);

        for (int y = 0; y < mapY; y++) {
            for (int x = 0; x < mapX; x++) {
                map.Cells[y, x] = new Cell(
                    int.Parse(Next(blueInput)),
                    int.Parse(Next(redInput)),
                    x,
                    y
                );
            }
        }

        // TODO district constraints
        int numDistricts = 10;

        // numDisctrict variables for each cell so a cell can only be in one district
        var districtVars = new GRBVar[mapY, mapX, numDistricts];
        var cellSumVars = new GRBLinExpr[mapY, mapX];
        for (int y = 0; y < mapY; y++) {
            for (int x = 0; x < mapX; x++) {
                var sum = new GRBLinExpr();
                for (int district = 0; district < numDistricts; district++) {
                    districtVars[y, x, district] = model.AddVar(0, 1, 0, GRB.BINARY, $"var_cell_{x}_{y}_{district}");
                    sum.Add(districtVars[y, x, district]);
                }

                cellSumVars[y, x] = sum;
            }
        }

        // all district variables for a cell must sum to 1
        for (int y = 0; y < mapY; y++) {
            for (int x = 0; x < mapX; x++) {
                model.AddConstr(cellSumVars[y, x] == 1, $"constr_cell_only_has_one_district_{x}_{y}");
            }
        }


        // Same size constraints, size = numCells
        var districtSizeVars = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int y = 0; y < mapY; y++) {
                for (int x = 0; x < mapX; x++) {
                    sum.Add(districtVars[y, x, district]);
                }
            }

            districtSizeVars[district] = sum;
        }

        // district sizes must be within X of each other
        var maxDistrictDiff = 5;
        for (int district = 0; district < numDistricts; district++) {
            for (int otherDistrict = district + 1; otherDistrict < numDistricts; otherDistrict++) {
                // need to have two constraints because of the absolute value
                model.AddConstr(districtSizeVars[district] - districtSizeVars[otherDistrict] <= maxDistrictDiff,
                    $"constr_district_{district}_minus_{otherDistrict}_smaller_than_{maxDistrictDiff}");
                model.AddConstr(districtSizeVars[otherDistrict] - districtSizeVars[district] <= maxDistrictDiff,
                    $"constr_district_{otherDistrict}_minus_{district}_smaller_than_{maxDistrictDiff}");
            }
        }
        // TODO could have an additional objective to minimize totalvotes difference

        // TODO compactness constraints, cells must be adjacent

        // TODO maximize winning districts
        var districtResults = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int y = 0; y < mapY; y++) {
                for (int x = 0; x < mapX; x++) {
                    sum.Add(districtVars[y, x, district] * map.Cells[y, x].RedMinusBlue);
                }
            }

            districtResults[district] = sum;
        }

        var districtTotalVotes = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int y = 0; y < mapY; y++) {
                for (int x = 0; x < mapX; x++) {
                    sum.Add(districtVars[y, x, district] * map.Cells[y, x].TotalVotes);
                }
            }

            districtTotalVotes[district] = sum;
        }

        // will be 1 if district is won, 0 otherwise
        var districtWins = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            // want this but in using LP prob. a big M but if possible want to avoid that
            // absolute value of districtResults should do it
            var bigM = districtTotalVotes[district];
            var win = model.AddVar(0, 1, 0, GRB.BINARY, $"var_district_{district}_win");
            districtWins[district] = win;
            // this wants quadratic constraints but should never come to that because win is binary
            model.AddConstr(districtResults[district] >= 1 + bigM * (1 - win), $"constr_bigM1_{district}");
            model.AddConstr(districtResults[district] <= 1 + bigM * win, $"constr_bigM2_{district}");
        }

        var stateResult = new GRBLinExpr();
        for (int district = 0; district < numDistricts; district++) {
            stateResult.Add(districtWins[district]);
        }

        model.SetObjective(stateResult, GRB.MAXIMIZE);

        // TODO maximize winning districts with a minimum margin, to make it exciting
        
        model.Optimize();

//output result
        if (model.Status == GRB.Status.OPTIMAL) {
            Console.WriteLine($"Optimal solution found, {stateResult.Value} districts won");
            for (int district = 0; district < numDistricts; district++) {
                var votingResult = districtResults[district].Value > 0 ? "won" : "lost";
                Console.WriteLine($"District {district} {votingResult} with {districtResults[district].Value} votes");
            }
        }
        else if (model.Status == GRB.Status.INFEASIBLE)
            Console.WriteLine("Model is infeasible");
        else if (model.Status == GRB.Status.UNBOUNDED)
            Console.WriteLine("Model is unbounded");
        else
            Console.WriteLine("Optimization ended with status " + model.Status);

        ExportMapImage(map, false);
    }

    static void ExportMapImage(Map map, bool inFavorOfRed) {
        var width = map.Width;
        var height = map.Height;
        var cellSize = 10;

        var bitmap = new SKBitmap(width * cellSize, height * cellSize);
        var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Black);

        var paint = new SKPaint() {
            StrokeWidth = 1
        };

        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {
                var value = map.Cells[y, x].BlueMinusRed;
                if (inFavorOfRed) value = -value;

                var color = SKColors.Black;
                if (value > 0) color = SKColors.Red;
                if (value < 0) color = SKColors.Blue;
                paint.Color = color;

                canvas.DrawRect(x * cellSize, y * cellSize, cellSize, cellSize, paint);
            }
        }

        var fs = new SKFileWStream("map.png");
        bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
    }

    class Map {
        public int Width { get; }
        public int Height { get; }
        public Cell[,] Cells { get; }

        public Map(int width, int height) {
            Width = width;
            Height = height;
            Cells = new Cell[height, width];
        }
    }

    class Cell {
        public int BlueVotes { get; set; }
        public int RedVotes { get; set; }
        public int RedMinusBlue => RedVotes - BlueVotes;
        public int BlueMinusRed => BlueVotes - RedVotes;
        public int TotalVotes => RedVotes + BlueVotes;
        public int X { get; }
        public int Y { get; }
        public int District { get; set; }

        public Cell(int blueVotes, int redVotes, int x, int y) {
            BlueVotes = blueVotes;
            RedVotes = redVotes;
            X = x;
            Y = y;
        }
    }
}