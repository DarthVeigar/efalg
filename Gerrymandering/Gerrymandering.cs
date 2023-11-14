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

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;

        var numDistricts = 10;
        var map = ReadMap(numDistricts);
        
        Console.WriteLine($"Districts should have about {map.Cells.Length / numDistricts} cells each");
        Console.WriteLine($"Number of red cells: {map.Cells.Cast<Cell>().Count(c => c.RedVotes > c.BlueVotes)}");
        Console.WriteLine($"Number of blue cells: {map.Cells.Cast<Cell>().Count(c => c.BlueVotes > c.RedVotes)}");
        Console.WriteLine($"Number of tied cells: {map.Cells.Cast<Cell>().Count(c => c.BlueVotes == c.RedVotes)}");
        
        var model = GetDistrictGerrymanderModel(map, numDistricts, true);
        
        model.Optimize();

        if (model.Status == GRB.Status.OPTIMAL) {
            Console.WriteLine($"Optimal solution found by winning {model.ObjVal}/{numDistricts} districts");

            var allVars = model.GetVars();
            // ! parse district wins
            var districtWins = allVars.Where(v => v.VarName.StartsWith("var_district_")).ToArray();
            foreach (var districtWin in districtWins) {
                // extract x and y from var name, sketchy but works
                var tokens = districtWin.VarName.Split('_');
                var district = int.Parse(tokens[2]);
                if (districtWin.X > 0.5) {
                    Console.WriteLine($"District {district} won");
                }
            }
            
            // ! parse district cells
            var districtVars = allVars.Where(v => v.VarName.StartsWith("var_cell_")).ToArray();
            foreach (var cellVar in districtVars) {
                // extract x and y from var name, sketchy but works
                var tokens = cellVar.VarName.Split('_');
                var x = int.Parse(tokens[2]);
                var y = int.Parse(tokens[3]);
                var district = int.Parse(tokens[6]);
                if (cellVar.X > 0.5) {
                    map.Cells[y, x].District = district;
                    map.Districts[district].Cells.Add(map.Cells[y, x]);
                }
            }

            for(int i = 0; i < numDistricts; i++) {
                Console.WriteLine($"District {i} has {map.Districts[i].Size} cells, {map.Districts[i].RedVotes} red votes, {map.Districts[i].BlueVotes} blue votes, {map.Districts[i].RedMinusBlue} red minus blue, {map.Districts[i].BlueMinusRed} blue minus red");
            }
        }
        
        ExportMapImage(map, false);
    }
    
    private static GRBModel GetDistrictGerrymanderModel(Map map, int numDistricts, bool inFavorOfRed) {
        var env = new GRBEnv();
        var model = new GRBModel(env);

        // numDisctrict variables for each cell so a cell can only be in one district
        var districtVars = new GRBVar[map.Height, map.Width, numDistricts];
        var cellSumVars = new GRBLinExpr[map.Height, map.Width];
        for (int y = 0; y < map.Height; y++) {
            for (int x = 0; x < map.Width; x++) {
                var sum = new GRBLinExpr();
                for (int district = 0; district < numDistricts; district++) {
                    var districtCellVar = model.AddVar(0, 1, 0, GRB.BINARY, $"var_cell_{x}_{y}_in_district_{district}");
                    districtVars[y, x, district] = districtCellVar;
                    sum += districtCellVar;
                }

                cellSumVars[y, x] = sum;
            }
        }
        
        Debug.Assert(districtVars.Length == map.Height * map.Width * numDistricts, 
            "correct number of variables created");

        // all district variables for a cell must sum to 1
        for (int y = 0; y < map.Height; y++) {
            for (int x = 0; x < map.Width; x++) {
                model.AddConstr(cellSumVars[y, x] == 1, $"constr_cell_only_has_one_district_{x}_{y}");
            }
        }
        
        /*
        // Same size constraints, size = numCells
        var districtSizeVars = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int y = 0; y < map.Height; y++) {
                for (int x = 0; x < map.Width; x++) {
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
        */
        
        // TODO could have an additional objective to minimize totalvotes difference

        // TODO compactness constraints, cells must be adjacent, but also want to avoid just pairs

        // TODO maximize winning districts
        var districtResults = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            var sum = new GRBLinExpr();
            for (int y = 0; y < map.Height; y++) {
                for (int x = 0; x < map.Width; x++) {
                    if (inFavorOfRed)
                        sum += districtVars[y, x, district] * map.Cells[y, x].RedMinusBlue;
                    else
                        sum += districtVars[y, x, district] * map.Cells[y, x].BlueMinusRed;
                }
            }

            districtResults[district] = sum;
        }

        // will be 1 if district is won, 0 otherwise
        var districtWins = new GRBLinExpr[numDistricts];
        for (int district = 0; district < numDistricts; district++) {
            // want this but in using LP prob. a big M but if possible want to avoid that
            // absolute value of all blue votes minus all red votes, same as sum of all blue minus red votes
            var bigM = map.Cells.Cast<Cell>().Sum(c => Math.Abs(c.BlueMinusRed));
            Console.WriteLine($"Big M for district {district}: {bigM}");
            var win = model.AddVar(0, 1, 0, GRB.BINARY, $"var_district_{district}_win");
            districtWins[district] = win;
            // this wants quadratic constraints but should never come to that because win is binary
            model.AddConstr(districtResults[district] >= 1 + bigM * (1 - win), $"constr_bigM1_{district}");
            model.AddConstr(districtResults[district] <= 1 + bigM * win, $"constr_bigM2_{district}");
        }

        var stateResult = new GRBLinExpr();
        for (int district = 0; district < numDistricts; district++) {
            stateResult += districtWins[district];
        }
        
        model.AddConstr(stateResult >= numDistricts / 2 + 1, "have_to_win");
        
        // win by one district
        //model.AddConstr(stateResult == numDistricts / 2 + 1, "win_by_one");
        
        // TODO win each district just barely, multiple objectives

        model.SetObjective(stateResult, GRB.MAXIMIZE);
        
        return model;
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
                map.Cells[y, x] = new Cell(
                    int.Parse(Next(blueInput)),
                    int.Parse(Next(redInput)),
                    x,
                    y
                );
            }
        }

        return map;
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
        public int NumDistricts { get; }
        public District[] Districts { get; }

        public Map(int width, int height, int numDistricts) {
            Width = width;
            Height = height;
            Cells = new Cell[height, width];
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