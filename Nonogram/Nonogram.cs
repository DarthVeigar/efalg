//code by george.rowlands@students.fhnw.ch

using System.Globalization;

namespace Nonogram;

class Nonogram {
    private static readonly IEnumerator<string> lines = File.ReadLines("nonogramSword.in").GetEnumerator();

    private const char WHITE = '.';
    private const char GRAY = '?';
    private const char BLACK = '#';

    private static string Next() {
        if (!lines.MoveNext()) throw new Exception();
        return lines.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("nonogramBug.out");

        var dimensions = Next().Split(' ');
        var width = int.Parse(dimensions[0]); // m
        var height = int.Parse(dimensions[1]) - 2; // n
#if DEBUG
        Console.WriteLine($"Height: {height}, Width: {width}");
#endif

        // read constraints    
        var rowConstraints = new Constraint[height];
        var colConstraints = new Constraint[width];
        Next(); // blank line
        for (int i = 0; i < height; i++) {
            rowConstraints[i] = new Constraint(Next().Split(' ').Select(int.Parse).ToArray());
        }

        Next(); // blank line
        for (int i = 0; i < width; i++) {
            colConstraints[i] = new Constraint(Next().Split(' ').Select(int.Parse).ToArray());
        }

        //TestBreaksColumnConstraint();
        //TestGeneratePossibleRows();

        // TODO depending on dimensions, solve row wise or column wise is faster, but not in all cases
        var allPossibleRows = new IList<char[]>[height];
        for (int i = 0; i < height; i++) {
            allPossibleRows[i] = GeneratePossibleRows(rowConstraints[i], width);
        }

        // order by number of possible rows
        // idea is to start with the row with the least possible rows
        // as we can then eliminate more possibilities faster. Same as when doing by hand. You always start with the 
        // row with the least possible rows.
        var rowOrder = allPossibleRows.Select((possibleRows, index) => new { possibleRows, index })
            .OrderBy(x => x.possibleRows.Count).Select(x => x.index).ToArray();

#if DEBUG
        Console.WriteLine($"Row order: {string.Join(" ", rowOrder)}");
#endif

#if DEBUG
        for (int row = 0; row < height; row++) {
            Console.WriteLine($"Row {row}: constraints: {string.Join(" ", rowConstraints[row])}");
            foreach (var possibleRow in allPossibleRows[row]) {
                Console.WriteLine(possibleRow);
            }
        }
#endif

        // TODO want to do some presolving so that some branches can be killed early

        var solutions = new List<char[][]>();
        SolveNonogramRowWise(solutions, allPossibleRows, rowOrder, colConstraints, height, width);

        if (solutions.Count == 0) {
            Console.WriteLine("No solutions found");
        }
        else {
            Console.WriteLine($"Found {solutions.Count} solutions:");
            foreach (var solution in solutions) {
                PrintGrid(solution);
                Console.WriteLine();
            }
        }
    }

    private static void SolveNonogramRowWise(IList<char[][]> solutions,
        IList<char[]>[] allPossibleRows,
        int[] rowOrder,
        Constraint[] colConstraints,
        int height,
        int width) {
        SolveNonogramRowWiseHelper(solutions, allPossibleRows, rowOrder, colConstraints, GetEmptyGrid(height, width),
            0);
    }

    private static void SolveNonogramRowWiseHelper(IList<char[][]> solutions,
        IList<char[]>[] allPossibleRows,
        int[] rowOrder,
        Constraint[] colConstraints,
        char[][] grid,
        int currentRow) {
        // check if we have broken any column constraints, does not need to be done for the first row
        if (currentRow > 0) {
            for (int i = 0; i < grid[0].Length; i++) {
                var previousWorkingRow = rowOrder[currentRow - 1];
                // only check columns that could be effected by the change
                if (grid[previousWorkingRow][i] == BLACK) {
                    if (BreaksColumnConstraint(grid, colConstraints[i], i)) {
#if DEBUG
                Console.WriteLine($"Column {i} breaks constraint: {string.Join(" ", colConstraints[i])}");
#endif
                        return;
                    }
                }
            }
        }

        // base case, we have gone through all rows
        if (currentRow == grid.GetLength(0)) {
            // deep copy the grid, as we are going to continue to modify it
            var copyOfGrid = new char[grid.Length][];
            for (int i = 0; i < grid.Length; i++) {
                copyOfGrid[i] = (char[])grid[i].Clone();
            }

            solutions.Add(copyOfGrid);
            return;
        }

        // the actual row we are working on, as we might have reordered the rows
        var workingRow = rowOrder[currentRow];
#if DEBUG
        Console.WriteLine($"Solving row {workingRow}");
        PrintGrid(grid);
#endif

        var possibleRows = allPossibleRows[workingRow];
        foreach (var possibleRow in possibleRows) {
            // set the current row to the possible row
            for (int i = 0; i < grid[0].Length; i++) {
                grid[workingRow][i] = possibleRow[i];
            }

            SolveNonogramRowWiseHelper(solutions, allPossibleRows, rowOrder, colConstraints, grid, currentRow + 1);
            // clear the row when backtracking
            for (int i = 0; i < grid[0].Length; i++) {
                grid[workingRow][i] = WHITE;
            }
        }
    }

    private static void TestGeneratePossibleRows() {
        Console.WriteLine("Testing GeneratePossibleRows");
        Constraint constraint = new Constraint(new[] { 2, 1 });
        int width = 5;
        var possibleRows = GeneratePossibleRows(constraint, width);
        Console.WriteLine($"Found {possibleRows.Count} possible rows:");
        foreach (var possibleRow in possibleRows) {
            Console.WriteLine(possibleRow);
        }
    }

    private static List<char[]> GeneratePossibleRows(Constraint constraint, int width) {
        char[] row = new char[width];
        for (int i = 0; i < width; i++) {
            row[i] = WHITE;
        }

        List<char[]> possibleRows = new List<char[]>();

        GeneratePossibleRowsHelper(possibleRows, row, constraint, 0, 0);

        return possibleRows;
    }

    private static void GeneratePossibleRowsHelper(List<char[]> possibleRows, char[] row, Constraint constraint,
        int position, int blockIndex) {
        // base case, all blocks have been placed
        if (blockIndex == constraint.Length) {
            var copyOfRow = (char[])row.Clone();
            possibleRows.Add(copyOfRow);
            return;
        }

        // Try to place the current block at all positions to the right
        for (int currentPosition = position;
             currentPosition <= row.Length - constraint.Values[blockIndex];
             currentPosition++) {
            if (blockIndex < constraint.Length) {
                int blockWidth = constraint.Values[blockIndex];
                if (CanPlaceBlock(row, currentPosition, blockWidth)) {
                    // place the block
                    for (int i = 0; i < blockWidth; i++) {
                        row[currentPosition + i] = BLACK;
                    }

                    GeneratePossibleRowsHelper(possibleRows, row, constraint, currentPosition + blockWidth + 1,
                        blockIndex + 1);

                    // remove the block
                    for (int i = 0; i < blockWidth; i++) {
                        row[currentPosition + i] = WHITE;
                    }
                }
            }
        }
    }

    private static bool CanPlaceBlock(char[] row, int position, int blockWidth) {
        // Check if there is space for the block
        if (position + blockWidth > row.Length)
            return false;

        // Check if a block is already there
        for (int i = 0; i < blockWidth; i++) {
            if (row[position + i] != WHITE)
                return false;
        }

        return true;
    }

    private static void TestBreaksColumnConstraint() {
        Console.WriteLine("Testing BreaksColumnConstraint");
        var grid = new char[][] {
            new char[] { '#', '#', '#', '.', '.' },
            new char[] { '.', '#', '#', '#', '.' },
            new char[] { '.', '.', '.', '#', '#' },
            new char[] { '#', '#', '.', '.', '#' },
            new char[] { '#', '.', '.', '#', '#' }
        };

        var constraint = new Constraint(new[] { 2, 1 });

        PrintConstraint(constraint);

        // Test the function with different columns
        for (int column = 0; column < grid.GetLength(1); column++) {
            bool result = BreaksColumnConstraint(grid, constraint, column);
            PrintColumn(grid, column);
            Console.WriteLine($"Column {column}: Constraint Broken = {result}");
        }
    }


    private static bool BreaksColumnConstraint(char[][] grid, Constraint constraint, int column) {
        int height = grid.GetLength(0);
        int requiredBlacks = constraint.Sum;
        int numBlacks = 0;
        // count blacks
        for (int i = 0; i < height; i++) {
            if (grid[i][column] == BLACK) {
                numBlacks++;
            }
        }

        bool inBlackBlock = false;
        int currentBlackBlockLength = 0;
        int currentBlock = 0;

        // TODO reordering this might be faster due to branch prediction

        // not all rows have been done yet, so still possible
        if (numBlacks < requiredBlacks) {
            return false;
        }

        // too many blacks, so broken
        if (numBlacks > requiredBlacks) {
            return true;
        }

        for (int i = 0; i < height; i++) {
            char currentElement = grid[i][column];
            if (currentElement == BLACK) {
                // starting a new black block
                if (!inBlackBlock) {
                    inBlackBlock = true;
                }

                currentBlackBlockLength++;
            }
            // black block just ended
            else if (currentElement == WHITE && inBlackBlock) {
                if (currentBlackBlockLength != constraint.Values[currentBlock]) {
                    return true;
                }

                inBlackBlock = false;
                currentBlackBlockLength = 0;
                currentBlock++;
            }
            // TODO is this really needed?
            // previous was already white
            else {
                inBlackBlock = false;
                currentBlackBlockLength = 0;
            }
        }

        // check if last block is correct
        if (inBlackBlock && currentBlackBlockLength != constraint.Values[currentBlock]) {
            return true;
        }

        return false;
    }

    private static char[][] GetEmptyGrid(int height, int width) {
        var grid = new char[height][];
        for (int i = 0; i < height; i++) {
            grid[i] = new char[width];
            for (int j = 0; j < width; j++) {
                grid[i][j] = WHITE;
            }
        }

        return grid;
    }

    private static void PrintRow(char[][] grid, int row) {
        for (int i = 0; i < grid[0].Length; i++) {
            Console.Write(grid[row][i]);
        }


        Console.WriteLine();
    }

    private static void PrintColumn(char[][] grid, int column) {
        for (int i = 0; i < grid.Length; i++) {
            Console.Write(grid[i][column] + " ");
        }

        Console.WriteLine();
    }

    private static void PrintGrid(char[][] grid) {
        for (int i = 0; i < grid.Length; i++) {
            PrintRow(grid, i);
        }
    }

    private static void PrintConstraint(Constraint constraint) {
        Console.Write("[");
        foreach (var i in constraint.Values) {
            Console.Write(i + " ");
        }

        Console.Write("]");
        Console.WriteLine();
    }

    private static void PrintConstraints(Constraint[] constraints) {
        foreach (var constraint in constraints) {
            PrintConstraint(constraint);
        }
    }
    
    private class Constraint {
        public int[] Values { get; }
        public int Sum { get; }
        public int Length { get; }

        public Constraint(int[] values) {
            Values = values;
            Sum = values.Sum();
            Length = values.Length;
        }
    }
}