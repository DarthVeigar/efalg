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

    // scale the data as getting Warning: Model contains large matrix coefficients
    const float Scaler = 0.001f; // this dose have and impact on performance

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
        var maxDistrictDiff = 1; // 0 is infeasible, suspicious
        for (int district = 0; district < numDistricts; district++) {
            for (int otherDistrict = district + 1; otherDistrict < numDistricts; otherDistrict++) {
                // need to have two constraints because of the absolute value
                model.AddConstr(districtSizeVars[district] - districtSizeVars[otherDistrict] <= maxDistrictDiff,
                    $"constr_district_{district}_minus_{otherDistrict}_smaller_than_{maxDistrictDiff}");
                model.AddConstr(districtSizeVars[otherDistrict] - districtSizeVars[district] <= maxDistrictDiff,
                    $"constr_district_{otherDistrict}_minus_{district}_smaller_than_{maxDistrictDiff}");
            }
        }
        
        // minimize district size difference with multiple objectives
  
        var districtSizeDiff = new GRBVar[numDistricts, numDistricts];
        var districtSizeDiffSum = new GRBLinExpr(); // need a quadratic expression for the square
        /*
  for (int district = 0; district < numDistricts; district++) {
      for (int otherDistrict = 0; otherDistrict < numDistricts; otherDistrict++) {
          // by using a variable that is conditioned I can void quadratic expressions
          var absDiff = model.AddVar(0, GRB.INFINITY, 0, GRB.CONTINUOUS,
              $"var_district_{district}_minus_{otherDistrict}_abs_diff");
          districtSizeDiff[district, otherDistrict] = absDiff;
          model.AddConstr(absDiff >= districtSizeVars[district] - districtSizeVars[otherDistrict],
              $"constr_district_{district}_minus_{otherDistrict}_abs_diff_greater_than_{districtSizeVars[district]}_{districtSizeVars[otherDistrict]}");
          model.AddConstr(absDiff >= districtSizeVars[otherDistrict] - districtSizeVars[district],
              $"constr_district_{otherDistrict}_minus_{district}_abs_diff_greater_than_{districtSizeVars[otherDistrict]}_{districtSizeVars[district]}");
          // it has to be positive, makes the sum easier
          model.AddConstr(absDiff >= 0, $"constr_district_{district}_minus_{otherDistrict}_abs_diff_positive");
          districtSizeDiffSum += absDiff;
      }
  }
  */

        //!--------------Compactness Constraint----------------
        // the centroids are placed in a grid pattern, random would also be possible with some additional constraints?
        //var centroids = GetGridCentroids(map.NumDistricts, map.Width, map.Height);
        var centroids = GetRandomCentroids(map.NumDistricts, map.Width, map.Height);
        var distanceToCentroids = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int i = 0; i < numCells; i++) {
                var cell = cells[i];
                var centroid = centroids[district];
                var distance = GetDistance(cell, centroid);
                sum += cellBelongsToDistrict[i, district] * distance * Scaler;
            }

            distanceToCentroids[district] = sum;
        }
        
        // lower then 5 seems to make it infeasible
        var maxDistanceToCentroid = 5;
        for (int district = 0; district < numDistricts; district++) {
            model.AddConstr(distanceToCentroids[district] <= maxDistanceToCentroid,
                $"constr_distance_to_centroid_smaller_than_{maxDistanceToCentroid}");
        }

        // TODO minimize distance to centroid, multiple objectives
        var distanceToCentroidSum = new GRBLinExpr();
        for (int district = 0; district < numDistricts; district++) {
            distanceToCentroidSum += distanceToCentroids[district];
        }

        //!--------------District Vote Difference Variables (xVotes-yVotes)----------------
        var districtVotesDiff = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int i = 0; i < numCells; i++) {
                if (inFavorOfRed) {
                    sum += cellBelongsToDistrict[i, district] * cells[i].RedMinusBlue * Scaler;
                }
                else {
                    sum += cellBelongsToDistrict[i, district] * cells[i].BlueMinusRed * Scaler;
                }
            }

            districtVotesDiff[district] = sum;
        }

        //!--------------District Result Variables X or Y Won----------------
        var bigM = map.Cells.Sum(c => c.TotalVotes) * Scaler;
        //var bigM = int.MaxValue;
        Console.WriteLine($"Big M: {bigM}");

        var districtWins = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            // will be 1 if district is won, 0 otherwise
            var win = model.AddVar(0, 1, 0, GRB.BINARY, $"var_district_{district}_win");
            districtWins[district] = win;
            model.AddConstr(districtVotesDiff[district] >= (1*Scaler) - bigM * (1 - win), $"constr_bigM1_{district}");
            model.AddConstr(districtVotesDiff[district] <= ((1 - 1)*Scaler) + bigM * win, $"constr_bigM2_{district}");
        }

        //!--------------# Won Districts----------------
        var districtsWon = new GRBLinExpr();
        for (int district = 0; district < numDistricts; district++) {
            districtsWon += districtWins[district];
        }

        // have to win more than half of the districts
        //model.AddConstr(districtsWon >= numDistricts / 2 + 1, "have_to_win");

        // TODO win each district just barely, multiple objectives, make it interesting
        
        // win by one district
        model.AddConstr(districtsWon == numDistricts / 2 + 1, "win_by_one");

        model.SetObjective(districtsWon, GRB.MAXIMIZE);
        // why cant I say minimize districtsWon and minimize districtSizeDiffSum?
        //model.SetObjectiveN(districtsWon, 0, 1, 1, 0, 0, "maximize_districts_won");
        //model.SetObjectiveN(districtSizeDiffSum, 1, 1, 1, 0, 0, "minimize_district_size_diff");
        
        /*
        var weightDistrictsWon = 5;
        var weightDistrictSizeDiff = 0;
        var weightDistanceToCentroid = 0;
        model.SetObjective(weightDistrictsWon * (numDistricts - districtsWon) 
                           + weightDistrictSizeDiff * districtSizeDiffSum
                + weightDistanceToCentroid * distanceToCentroidSum
            , GRB.MINIMIZE);
            */

        return model;
    }

    private static List<(int, int)> GetGridCentroids(int mapNumDistricts, int mapWidth, int mapHeight) {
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
    
    private static List<(int,int)> GetRandomCentroids(int mapNumDistricts, int mapWidth, int mapHeight, int seed = 11, int minDistance = 5) {
        var centeroids = new List<(int, int)>();
        // depending on the seed and minDistance/maxDistance the model can be infeasible
        var random = new Random(seed);
        for (int i = 0; i < mapNumDistricts; i++) {
            var x = random.Next(mapWidth);
            var y = random.Next(mapHeight);
            var centroid = (x, y);
            var tooClose = false;
            foreach (var otherCentroid in centeroids)
            {
                // to avoid centroids being too close together
                var distance = GetDistance(centroid, otherCentroid);
                if (distance < minDistance) {
                    tooClose = true;
                    break;
                }
            }

            if (tooClose) {
                i--;
            }
            else {
                centeroids.Add(centroid);
            }
        }

        return centeroids;
    }

    private static double GetDistance(Cell cell, (int, int) centroid) {
        return GetDistance((cell.X, cell.Y), centroid);
    }
    
    private static double GetDistance((int, int) pointA, (int, int) pointB) {
        return Math.Sqrt(Math.Pow(pointA.Item1 - pointB.Item1, 2) + Math.Pow(pointA.Item2 - pointB.Item2, 2));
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
        canvas.Clear(SKColors.White);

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
        canvas.Clear(SKColors.White);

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
        //var centroids = GetCentroids(map.NumDistricts, map.Width, map.Height);
        var centroids = GetRandomCentroids(map.NumDistricts, map.Width, map.Height);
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

    class District
    {
        public List<Cell> Cells { get; } = new List<Cell>();
        public int BlueVotes => Cells.Sum(c => c.BlueVotes);
        public int RedVotes => Cells.Sum(c => c.RedVotes);
        public int RedMinusBlue => RedVotes - BlueVotes;
        public int BlueMinusRed => BlueVotes - RedVotes;
        public int TotalVotes => RedVotes + BlueVotes;
        public int Size => Cells.Count;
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