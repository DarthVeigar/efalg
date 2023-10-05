//code by george.rowlands@students.fhnw.ch

using System.Globalization;
using System.Text;

namespace Nonogram;

class Nonogram {
    private static readonly IEnumerator<string> lines = File.ReadLines("nonogram.in").GetEnumerator();

    private const char WHITE = 'O'; // big o, not zero
    private const char BLACK = 'X';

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

        // TODO depending on dimensions, solve row wise or column wise is faster, but not in all cases

        var allPossibleRows = new IList<char[]>[height];
        for (int i = 0; i < height; i++) {
            allPossibleRows[i] = GeneratePossibleRows(rowConstraints[i], width);
        }

        // TODO want to order by number of possible rows, idea is to start with the row with the least possible rows
        // as we can then eliminate more possibilities faster. Same as when doing by hand. You always start with the 
        // row with the least possible rows.
        var possibleSolutions = SolveNonogramRowWise(allPossibleRows, colConstraints, height, width);

        Console.WriteLine($"Found {possibleSolutions.Count} solutions:");
        foreach (var solution in possibleSolutions) {
            PrintGrid(solution);
            Console.WriteLine();
        }

        TestBreaksColumnConstraint();
    }

    private static IList<char[,]> SolveNonogramRowWise(IList<char[]>[] allPossibleRows, int[][] colConstraints,
        int height, int width) {
        var possibleSolutions = new List<char[,]>();

        return possibleSolutions;
    }

    private static List<char[]> GeneratePossibleRows(int[] constraints, int width) {
        List<char[]> possibleRows = new List<char[]>();


        return possibleRows;
    }

    private static void TestBreaksColumnConstraint() {
        char[,] grid = new char[,] {
            { 'X', 'X', 'X', 'O', 'O' },
            { 'O', 'X', 'X', 'X', 'O' },
            { 'O', 'O', 'O', 'X', 'X' },
            { 'X', 'X', 'O', 'O', 'X' },
            { 'X', 'O', 'O', 'X', 'X' }
        };

        int[] constraint = { 2, 1 };
        
        PrintConstraint(constraint);

        // Test the function with different columns
        for (int column = 0; column < grid.GetLength(1); column++) {
            bool result = BreaksColumnConstraint(grid, constraint, column);
            PrintColumn(grid, column);
            Console.WriteLine($"Column {column}: Constraint Broken = {result}");
        }
    }


    private static bool BreaksColumnConstraint(char[,] grid, int[] constraint, int column) {
        int height = grid.GetLength(0);
        bool inBlackBlock = false;
        int currentBlackBlockLength = 0;
        int currentBlock = 0;

        int requiredBlacks = constraint.Sum();
        int numBlacks = 0;
        for (int i = 0; i < height; i++) {
            if (grid[i, column] == BLACK) {
                numBlacks++;
            }
        }

        // not all rows have been done yet, so still possible
        if (numBlacks < requiredBlacks) {
            return false;
        }

        // too many blacks, so broken
        if (numBlacks > requiredBlacks) {
            return true;
        }

        for (int i = 0; i < height; i++) {
            char currentElement = grid[i, column];
            if (currentElement == BLACK) {
                // starting a new black block
                if (!inBlackBlock) {
                    inBlackBlock = true;
                }

                currentBlackBlockLength++;
            }
            // black block just ended
            else if (currentElement == WHITE && inBlackBlock) {
                if (currentBlackBlockLength != constraint[currentBlock]) {
                    return true;
                }

                inBlackBlock = false;
                currentBlackBlockLength = 0;
                currentBlock++;
            }
            // previous was already white
            else {
                inBlackBlock = false;
                currentBlackBlockLength = 0;
            }
        }

        // check if last block is correct
        if (inBlackBlock && currentBlackBlockLength != constraint[currentBlock]) {
            return true;
        }

        return false;
    }

    private static char[,] GetEmptyGrid(int height, int width) {
        var grid = new char[height, width];
        for (int i = 0; i < height; i++) {
            for (int j = 0; j < width; j++) {
                grid[i, j] = WHITE;
            }
        }

        return grid;
    }

    private static void PrintRow(char[,] grid, int row) {
        for (int i = 0; i < grid.GetLength(1); i++) {
            Console.Write(grid[row, i] + " ");
        }

        Console.WriteLine();
    }

    private static void PrintColumn(char[,] grid, int column) {
        for (int i = 0; i < grid.GetLength(0); i++) {
            Console.Write(grid[i, column] + " ");
        }

        Console.WriteLine();
    }

    private static void PrintGrid(char[,] grid) {
        for (int i = 0; i < grid.GetLength(0); i++) {
            PrintRow(grid, i);
        }
    }

    private static void PrintConstraint(int[] constraints) {
        Console.Write("[");
        foreach (var i in constraints) {
            Console.Write(i + " ");
        }

        Console.Write("]");
        Console.WriteLine();
    }

    private static void PrintConstraints(int[][] constraints) {
        foreach (var constraint in constraints) {
            PrintConstraint(constraint);
        }
    }
}