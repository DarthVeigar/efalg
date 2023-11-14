//code by george.rowlands@students.fhnw.ch

using System.Diagnostics;
using System.Globalization;

class Minesweeper {
    static readonly IEnumerator<string> inp = File.ReadLines("minesweeper.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    const char Mine = '*';
    const char Unknown = '?';
    private const char Empty = 'E';

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("minesweeper.out");

        // 1 <= W, H <= 100
        var w = int.Parse(Next());
        var h = int.Parse(Next());

        // field values are 0-8 or ? so char is fine
        var field = new char[h, w];
        for (var y = 0; y < h; y++) {
            var line = Next().ToCharArray();
            for (var x = 0; x < w; x++) {
                field[y, x] = line[x];
            }
        }
        
        var solutions = GetSolutionsFromUnknownTeam(field);
        PreSolve(field);

        PrintField(field);
        var unknownFields = GetAllUnknownFields(field);

        solutions += GetPossibleSolutions(field, unknownFields);
        Console.WriteLine($"solutions: {solutions}");
        outp.Write(solutions);
    }

    static int GetSolutionsFromUnknownTeam(char[,] field) {
        // if an unknown is surrounded by unknowns we can set it to empty and just add 2 solutions for it
        var unknowns = new List<(int, int)>();
        for (var y = 0; y < field.GetLength(0); y++) {
            for (var x = 0; x < field.GetLength(1); x++) {
                if (field[y, x] == Unknown) {
                    // is it surrounded by unknowns?
                    var surroundedByUnknowns = true;
                    for (var i = y - 1; i <= y + 1; i++) {
                        for (var j = x - 1; j <= x + 1; j++) {
                            // skip if out of bounds
                            if (i < 0 || i >= field.GetLength(0) || j < 0 || j >= field.GetLength(1)) continue;
                            // myself is not a neighbor
                            if (i == y && j == x) continue;
                            if (field[i, j] != Unknown) {
                                surroundedByUnknowns = false;
                            }
                        }
                    }
                    if (surroundedByUnknowns) {
                        unknowns.Add((x, y));
                    }
                }
            }
        }
        // set them to empty 
        var solutions = 1;
        foreach (var (x, y) in unknowns) {
            field[y, x] = Empty;
            solutions *= 2;
        }
        return solutions != 1 ? solutions : 0;
    }

    static int GetPossibleSolutions(char[,] field, List<(int, int)> unknownFields, int currentIndex = 0) {
        int solutions = 0;
        
        PreSolve(field);

        // are we done?
        if (unknownFields.Count == currentIndex) {
            if (IsSolved(field)) {
                //Console.WriteLine("solved");
                return 1;
            }

            return 0;
        }

        var (x, y) = unknownFields[currentIndex];
        field[y, x] = Mine;
        solutions += GetPossibleSolutions(field, unknownFields, currentIndex + 1);
        field[y, x] = Empty;
        solutions += GetPossibleSolutions(field, unknownFields, currentIndex + 1);
        field[y, x] = Unknown;

        return solutions;
    }
    
    private static void PreSolve(char[,] field) {  
        // if all number is satisfied set the unknowns in the neighborhood to empty
        for (var y = 0; y < field.GetLength(0); y++) {
            for (var x = 0; x < field.GetLength(1); x++) {
                if (field[y, x] >= '0' && field[y, x] <= '8') {
                    var surroundingMines = CountSurroundingMines(field, x, y);
                    if (surroundingMines == field[y, x] - '0') {
                        for (var i = y - 1; i <= y + 1; i++) {
                            for (var j = x - 1; j <= x + 1; j++) {
                                // skip if out of bounds
                                if (i < 0 || i >= field.GetLength(0) || j < 0 || j >= field.GetLength(1)) continue;
                                // myself is not a neighbor
                                if (i == y && j == x) continue;
                                if (field[i, j] == Unknown) {
                                    field[i, j] = Empty;
                                }
                            }
                        }
                    }
                    // if there are exactly the amount of unknowns as missing mines set them
                    else if (surroundingMines + CountUnknowns(field, x, y) == field[y, x] - '0') {
                        for (var i = y - 1; i <= y + 1; i++) {
                            for (var j = x - 1; j <= x + 1; j++) {
                                // skip if out of bounds
                                if (i < 0 || i >= field.GetLength(0) || j < 0 || j >= field.GetLength(1)) continue;
                                // myself is not a neighbor
                                if (i == y && j == x) continue;
                                if (field[i, j] == Unknown) {
                                    field[i, j] = Mine;
                                }
                            }
                        }
                    }
                    
                }
            }
        }
    }

    private static int CountUnknowns(char[,] field, int x, int y) {
        int count = 0;
        for (var i = y - 1; i <= y + 1; i++) {
            for (var j = x - 1; j <= x + 1; j++) {
                // skip if out of bounds
                if (i < 0 || i >= field.GetLength(0) || j < 0 || j >= field.GetLength(1)) continue;
                // myself is not a neighbor
                if (i == y && j == x) continue;
                if (field[i, j] == Unknown) {
                    count++;
                }
            }
        }

        return count;
    }

    private static bool IsSolved(char[,] field) {
        for (var y = 0; y < field.GetLength(0); y++) {
            for (var x = 0; x < field.GetLength(1); x++) {
                if (field[y, x] >= '0' && field[y, x] <= '8') {
                    var surroundingMines = CountSurroundingMines(field, x, y);
                    if (surroundingMines != field[y, x] - '0') {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    private static List<(int, int)> GetAllUnknownFields(char[,] field) {
        var unknownFields = new List<(int, int)>();
        for (var y = 0; y < field.GetLength(0); y++) {
            for (var x = 0; x < field.GetLength(1); x++) {
                if (field[y, x] == Unknown) {
                    unknownFields.Add((x, y));
                }
            }
        }

        return unknownFields;
    }

    private static bool IsMineValid(char[,] field, int mineX, int mineY) {
        // a mine is not valid if its neighbors neighbors have more mines than the number in their field
        for (var y = mineY - 1; y <= mineY + 1; y++) {
            for (var x = mineX - 1; x <= mineX + 1; x++) {
                // skip if out of bounds
                if (y < 0 || y >= field.GetLength(0) || x < 0 || x >= field.GetLength(1)) continue;
                // myself is not a neighbor
                if (y == mineY && x == mineX) continue;
                if (field[y, x] >= '0' && field[y, x] <= '8') {
                    var surroundingMines = CountSurroundingMines(field, x, y);
                    if (surroundingMines > field[y, x] - '0') {
                        return false;
                    }
                }
            }
        }

        return true;
    }

    private static int CountSurroundingMines(char[,] field, int x, int y) {
        var count = 0;
        for (var i = y - 1; i <= y + 1; i++) {
            for (var j = x - 1; j <= x + 1; j++) {
                // skip if out of bounds
                if (i < 0 || i >= field.GetLength(0) || j < 0 || j >= field.GetLength(1)) continue;
                // myself is not a neighbor
                if (i == y && j == x) continue;
                if (field[i, j] == Mine) count++;
            }
        }

        return count;
    }


    static void PrintField(char[,] field) {
        for (var y = 0; y < field.GetLength(0); y++) {
            for (var x = 0; x < field.GetLength(1); x++)
                Console.Write(field[y, x]);
            Console.WriteLine();
        }
    }
}