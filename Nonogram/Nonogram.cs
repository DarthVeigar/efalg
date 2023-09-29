//code by george.rowlands@students.fhnw.ch

using System.Globalization;

namespace Nonogram;

class Nonogram {
    private static readonly IEnumerator<string> lines = File.ReadLines("nonogram.in").GetEnumerator();
    
    private const char WHITE = '0';
    private const char BLACK = '1';

    private static string Next() {
        if (!lines.MoveNext()) throw new Exception();
        return lines.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("fizzbuzz.out");

        var dimensions = Next().Split(' ');
        var height = int.Parse(dimensions[0]);
        var width = int.Parse(dimensions[1]) - 2;

        Console.WriteLine($"Height: {height}, Width: {width}");
        
        // init grid
        var grid = new char[height, width];
        for (int i = 0; i < height; i++) {
            for (int j = 0; j < width; j++) {
                grid[i, j] = WHITE;
            }
        }
        
        // read constraints    
        var rowConstraints = new int[height][];
        var colConstraints = new int[width][];
        Next(); // blank line
        for (int i = 0; i < width; i++) {
            colConstraints[i] = Next().Split(' ').Select(int.Parse).ToArray();
        }
        Next(); // blank line
        for (int i = 0; i < height; i++) {
            rowConstraints[i] = Next().Split(' ').Select(int.Parse).ToArray();
        }

        PrintGrid(grid);
        PrintConstraints(rowConstraints);
        PrintConstraints(colConstraints);
    }
    
    private static IList<char[]> GenerateFittingRows(int[] constraint, int width) {
        return null;
    }
    
    private static bool BreaksColumnConstraint(char[,] grid,int[] constraint, int column) {
        return false;
    }

    private static void PrintGrid(char[,] grid) {
        for (int i = 0; i < grid.GetLength(0); i++) {
            for (int j = 0; j < grid.GetLength(1); j++) {
                Console.Write(grid[i, j]);
            }

            Console.WriteLine();
        }
    }

    private static void PrintConstraints(int[][] constraints) {
        foreach (var constraint in constraints) {
            Console.Write("[");
            foreach (var i in constraint) {
                Console.Write(i + " ");
            }

            Console.Write("]");
            Console.WriteLine();
        }
    }
}