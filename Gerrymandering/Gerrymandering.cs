using System.Diagnostics;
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

    const float Scale = 0.05f;

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;

        var numDistricts = 10;
        var map = ReadMap(numDistricts);

        Console.WriteLine($"Districts should have about {map.Cells.Count / numDistricts} cells");
        Console.WriteLine($"Number of red cells: {map.Cells.Count(c => c.RedVotes > c.BlueVotes)}");
        Console.WriteLine($"Number of blue cells: {map.Cells.Count(c => c.BlueVotes > c.RedVotes)}");
        Console.WriteLine($"Number of tied cells: {map.Cells.Count(c => c.BlueVotes == c.RedVotes)}");

        var model = GetDistrictGerrymanderModel(map, numDistricts, true);

        model.Optimize();

        //model.ComputeIIS();
        //model.Write("model.ilp");

        if (model.Status == GRB.Status.OPTIMAL) {
            OutputResults(model, numDistricts, map);
        }

        ExportMapImage(map);
        ExportDistrictsMap(map);
    }

    private static GRBModel GetDistrictGerrymanderModel(Map map, int numDistricts, bool inFavorOfRed) {
        var env = new GRBEnv();
        var model = new GRBModel(env);

        //TODO scale the data as getting Warning: Model contains large matrix coefficients

        var numCells = map.Cells.Count;
        var cells = map.Cells;

        //!--------------# District Variables Per Cell----------------
        var cellBelongsToDistrict = new GRBVar[numCells, numDistricts];
        for (int i = 0; i < numCells; i++) {
            var cellDistrictsSum = new GRBLinExpr();
            for (int district = 0; district < numDistricts; district++) {
                cellBelongsToDistrict[i, district] = model.AddVar(0, 1, 0, GRB.BINARY,
                    $"var_cell_{cells[i].X}_{cells[i].Y}_belongs_to_district_{district}");
                cellDistrictsSum += cellBelongsToDistrict[i, district];
            }

            // all district variables for a cell must sum to 1, a cell can only be in one district
            model.AddConstr(cellDistrictsSum == 1, $"constr_cell_only_has_one_district_{cells[i].X}_{cells[i].Y}");
            //model.AddConstr(cellDistrictsSum >= 1, $"constr_cell_only_has_one_district_{x}_{y}_larger");
            //model.AddConstr(cellDistrictsSum <= 1, $"constr_cell_only_has_one_district_{x}_{y}_smaller");
        }

        //!--------------Size Constraint----------------
        var districtSizeVars = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int i = 0; i < numCells; i++) {
                sum += cellBelongsToDistrict[i, district];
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

        //!--------------Compactness Constraint----------------
        /*
        // the centroids are placed in a grid pattern, random would also be possible with some additional constraints?
        var centroids = GetCentroids(map.NumDistricts, map.Width, map.Height);
        var distanceToCentroidVars = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int y = 0; y < map.Height; y++) {
                for (int x = 0; x < map.Width; x++) {
                    sum += districtVars[y, x, district] * (Math.Abs(x - centroids[district].Item1) + Math.Abs(y - centroids[district].Item2));
                }
            }

            distanceToCentroidVars[district] = sum;
        }
        */

        // TODO minimize distance to centroid

        // TODO an objective to minimize totalVotes differences between the districts

        //!--------------District Vote Difference Variables (xVotes-yVotes)----------------
        var districtVotesDiff = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int i = 0; i < numCells; i++) {
                if (inFavorOfRed) {
                    sum += cellBelongsToDistrict[i, district] * cells[i].RedMinusBlue;
                }
                else {
                    sum += cellBelongsToDistrict[i, district] * cells[i].BlueMinusRed;
                }
            }

            districtVotesDiff[district] = sum;
        }

        var winnerVotesPerDistrict = new GRBLinExpr[numDistricts];
        var loserVotesPerDistrict = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var winnerVotes = new GRBLinExpr();
            var loserVotes = new GRBLinExpr();
            for (int i = 0; i < numCells; i++) {
                if (inFavorOfRed) {
                    winnerVotes += cellBelongsToDistrict[i, district] * cells[i].RedVotes;
                    loserVotes += cellBelongsToDistrict[i, district] * cells[i].BlueVotes;
                }
                else {
                    winnerVotes += cellBelongsToDistrict[i, district] * cells[i].BlueVotes;
                    loserVotes += cellBelongsToDistrict[i, district] * cells[i].RedVotes;
                }
            }

            winnerVotesPerDistrict[district] = winnerVotes;
            loserVotesPerDistrict[district] = loserVotes;
        }

        //!--------------District Result Variables X or Y Won----------------
        var bigM = map.Cells.Sum(c => c.TotalVotes);
        //var bigM = int.MaxValue;
        Console.WriteLine($"Big M: {bigM}");

        var districtWins = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            // will be 1 if district is won, 0 otherwise
            var win = model.AddVar(0, 1, 0, GRB.BINARY, $"var_district_{district}_win");
            districtWins[district] = win;
            model.AddConstr(districtVotesDiff[district] >= 1 - bigM * (1 - win), $"constr_bigM1_{district}");
            model.AddConstr(districtVotesDiff[district] <= (1 - 1)+ bigM * win, $"constr_bigM2_{district}");
            // model.AddConstr(
            //     winnerVotesPerDistrict[district] >= loserVotesPerDistrict[district] + 1 - bigM * (1 - win),
            //     $"constr_bigM1_{district}");
            // model.AddConstr(
            //     winnerVotesPerDistrict[district] <= loserVotesPerDistrict[district] + (1 - 1) + bigM * win,
            //     $"constr_bigM2_{district}");
        }

        //!--------------# Won Districts----------------
        var districtsWon = new GRBLinExpr();
        for (int district = 0; district < numDistricts; district++) {
            districtsWon += districtWins[district];
        }

        // have to win more than half of the districts
        //model.AddConstr(districtsWon >= numDistricts / 2 + 1, "have_to_win");

        // win by one district
        //model.AddConstr(stateResult == numDistricts / 2 + 1, "win_by_one");

        // TODO win each district just barely, multiple objectives, make it interesting

        model.SetObjective(districtsWon, GRB.MAXIMIZE);

        return model;
    }

    private static List<(int, int)> GetCentroids(int mapNumDistricts, int mapWidth, int mapHeight) {
        var centeroids = new List<(int, int)>();
        var numCentroidsPerRow = (int)Math.Ceiling(Math.Sqrt(mapNumDistricts));
        var numCentroidsPerColumn = (int)Math.Ceiling(mapNumDistricts / (double)numCentroidsPerRow);
        var centroidWidth = mapWidth / numCentroidsPerRow;
        var centroidHeight = mapHeight / numCentroidsPerColumn;

        // we handle the last last row differently, hence - 1
        for (int y = 0; y < numCentroidsPerColumn - 1; y++) {
            for (int x = 0; x < numCentroidsPerRow; x++) {
                var centroidX = x * centroidWidth + centroidWidth / 2;
                var centroidY = y * centroidHeight + centroidHeight / 2;
                centeroids.Add((centroidX, centroidY));
            }
        }

        // last row, not perfect but good enough
        var centroidsInLastRow = mapNumDistricts % numCentroidsPerRow;
        var centroidWidthInLastRow = mapWidth / centroidsInLastRow;
        for (int x = 0; x < centroidsInLastRow; x++) {
            var centroidX = x * centroidWidthInLastRow + centroidWidthInLastRow / 2;
            var centroidY = (numCentroidsPerColumn - 1) * centroidHeight + centroidHeight / 2;
            centeroids.Add((centroidX, centroidY));
        }

        return centeroids;
    }

    private static Map ReadMap(int numDistricts) {
        var width = int.Parse(Next(blueInput));
        var height = int.Parse(Next(blueInput));
        // skip map dimensions
        Next(redInput);
        Next(redInput);

        var map = new Map(width, height, numDistricts);

        for (int y = 0; y < map.Height; y++) {
            for (int x = 0; x < map.Width; x++) {
                var blueVotes = int.Parse(Next(blueInput));
                var redVotes = int.Parse(Next(redInput));
                // skip the zero cells as they are water and not part of the map
                if (blueVotes != 0 && redVotes != 0) {
                    map.Cells.Add(new Cell(blueVotes, redVotes, x, y));
                }
            }
        }

        return map;
    }

    private static void OutputResults(GRBModel model, int numDistricts, Map map) {
        Console.WriteLine($"Optimal solution found by winning {model.ObjVal}/{numDistricts} districts");
        var allVars = model.GetVars();

        // output which districts won
        for (int district = 0; district < numDistricts; district++) {
            var win = allVars.First(v => v.VarName == $"var_district_{district}_win");
            if (win.X > 0.5) {
                Console.WriteLine($"District {district} won");
            }
            else {
                Console.WriteLine($"District {district} lost");
            }
        }

        // output which cells belong to which district
        var cellVars = allVars.Where(v => v.VarName.StartsWith("var_cell_")).ToList();
        foreach (var cellVar in cellVars) {
            var tokens = cellVar.VarName.Split('_');
            var x = int.Parse(tokens[2]);
            var y = int.Parse(tokens[3]);
            var district = int.Parse(tokens[7]);
            if (cellVar.X > 0.5) {
                map.Cells.First(c => c.X == x && c.Y == y).District = district;
                map.Districts[district].Cells.Add(map.Cells.First(c => c.X == x && c.Y == y));
            }
        }
        

        // output the vote difference for each district
        for (int district = 0; district < numDistricts; district++) {
            Console.WriteLine(
                $"District {district} with {map.Districts[district].Size} cells has {map.Districts[district].RedVotes} " +
                $"red votes and {map.Districts[district].BlueVotes} " +
                $"blue votes and red minus blue of {map.Districts[district].RedMinusBlue}"
            );
        }
    }

    static void ExportMapImage(Map map) {
        var width = map.Width;
        var height = map.Height;
        var cellSize = 10;

        var bitmap = new SKBitmap(width * cellSize, height * cellSize);
        var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Aqua);

        var paint = new SKPaint();
        paint.StrokeWidth = 1;

        foreach (var cell in map.Cells) {
            if (cell.RedVotes >= cell.BlueVotes) {
                paint.Color = SKColors.Red;
            }
            else {
                paint.Color = SKColors.Blue;
            }

            canvas.DrawRect(cell.X * cellSize, cell.Y * cellSize, cellSize, cellSize, paint);
        }

        var fs = new SKFileWStream("map.png");
        bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
    }

    static void ExportDistrictsMap(Map map) {
        var width = map.Width;
        var height = map.Height;
        var cellSize = 10;

        var bitmap = new SKBitmap(width * cellSize, height * cellSize);
        var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Aqua);

        var numDistricts = map.NumDistricts;
        var districtColors = new SKColor[numDistricts];
        for (int i = 0; i < numDistricts; i++) {
            districtColors[i] = SKColor.FromHsl(i * 360f / numDistricts, 100, 50);
        }

        var paint = new SKPaint();
        paint.StrokeWidth = 1;

        // draw districts
        foreach (var cell in map.Cells) {
            paint.Color = districtColors[cell.District];
            canvas.DrawRect(cell.X * cellSize, cell.Y * cellSize, cellSize, cellSize, paint);
        }

        // draw centroids
        var centroids = GetCentroids(map.NumDistricts, map.Width, map.Height);
        for (int i = 0; i < centroids.Count; i++) {
            var centroid = centroids[i];
            paint.Color = SKColors.Black;
            canvas.DrawRect(centroid.Item1 * cellSize, centroid.Item2 * cellSize, cellSize, cellSize, paint);
        }

        var fs = new SKFileWStream("districtMap.png");
        bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
    }

    class Map {
        public int Width { get; }
        public int Height { get; }
        public List<Cell> Cells { get; }
        public int NumDistricts { get; }
        public District[] Districts { get; }

        public Map(int width, int height, int numDistricts) {
            Width = width;
            Height = height;
            Cells = new List<Cell>();
            NumDistricts = numDistricts;
            Districts = new District[numDistricts];
            for (int i = 0; i < numDistricts; i++) {
                Districts[i] = new District();
            }
        }
    }

    class District {
        public List<Cell> Cells { get; }
        public int BlueVotes => Cells.Sum(c => c.BlueVotes);
        public int RedVotes => Cells.Sum(c => c.RedVotes);
        public int RedMinusBlue => RedVotes - BlueVotes;
        public int BlueMinusRed => BlueVotes - RedVotes;
        public int TotalVotes => RedVotes + BlueVotes;
        public int Size => Cells.Count;

        public District() {
            Cells = new List<Cell>();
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