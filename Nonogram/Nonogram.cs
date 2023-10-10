//code by george.rowlands@students.fhnw.ch

using System.Diagnostics;
using System.Globalization;

namespace Nonogram;

class Nonogram {
    private static readonly IEnumerator<string> lines = File.ReadLines("samples/nonogramSwordZero.in").GetEnumerator();

    private const char WHITE = '.';
    private const char GRAY = '?';
    private const char BLACK = '#';

    private static string Next() {
        if (!lines.MoveNext()) throw new Exception();
        return lines.Current;
    }

    public static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("nonogram.out");

        var stopwatch = Stopwatch.StartNew();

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
            var line = Next();
            // empty line in this case means 0
            if (line.Length == 0) {
                var zero = new int[1];
                zero[0] = 0;
                rowConstraints[i] = new Constraint(zero);
            }
            else {
                rowConstraints[i] = new Constraint(line.Split(' ').Select(int.Parse).ToArray());
            }
        }

        Next(); // blank line
        for (int i = 0; i < width; i++) {
            var line = Next();
            // empty line in this case means 0
            if (line.Length == 0) {
                var zero = new int[1];
                zero[0] = 0;
                colConstraints[i] = new Constraint(zero);
            }
            else {
                colConstraints[i] = new Constraint(line.Split(' ').Select(int.Parse).ToArray());
            }
        }

        //TestBreaksColumnConstraint();
        //TestGeneratePossibleRows();

        // TODO depending on dimensions, solve row wise or column wise is faster, but not in all cases
        var allPossibleRows = new IList<char[]>[height];
        for (int i = 0; i < height; i++) {
            allPossibleRows[i] = GeneratePossibleRows(rowConstraints[i], width);
        }

#if DEBUG
        Console.WriteLine("Generated all possible rows");
#endif

        var allPossibleColumns = new IList<char[]>[width];
        for (int i = 0; i < width; i++) {
            allPossibleColumns[i] = GeneratePossibleColumns(colConstraints[i], height);
        }

#if DEBUG
        Console.WriteLine("Generated all possible cols");
#endif

        var grid = GetEmptyGrid(height, width);

        int numRowsBefore = 0;

        // set some guaranteed black fields, so branches can be killed early
        PreSolve(grid, allPossibleRows, allPossibleColumns, rowConstraints, colConstraints);

        // order by number of possible rows
        // idea is to start with the row with the least possible rows
        // as we can then eliminate more possibilities faster. Same as when doing by hand. You always start with the 
        // row with the least possible rows.
        var rowOrder = allPossibleRows.Select((possibleRows, index) => new { possibleRows, index })
            .OrderBy(x => x.possibleRows.Count).Select(x => x.index).ToArray();

        var colOrder = allPossibleColumns.Select((possibleColumns, index) => new { possibleColumns, index })
            .OrderBy(x => x.possibleColumns.Count).Select(x => x.index).ToArray();

#if DEBUG
        Console.WriteLine($"Row order: {string.Join(" ", rowOrder)}");
        for (int row = 0; row < height; row++) {
            Console.WriteLine($"Row {row}: constraints: {string.Join(" ", rowConstraints[row].Values)}");
            foreach (var possibleRow in allPossibleRows[row]) {
                Console.WriteLine(possibleRow);
            }
        }

        Console.WriteLine($"Column order: {string.Join(" ", colOrder)}");
        for (int col = 0; col < width; col++) {
            Console.WriteLine($"Column {col}: constraints: {string.Join(" ", colConstraints[col].Values)}");
            foreach (var possibleColumn in allPossibleColumns[col]) {
                Console.WriteLine(possibleColumn);
            }
        }
#endif

        var solutions = new List<char[][]>();
        SolveNonogramRowWise(solutions, allPossibleRows, rowOrder, colConstraints, grid, 0);

        stopwatch.Stop();
        Console.WriteLine($"Took {stopwatch.ElapsedMilliseconds} ms");

        if (solutions.Count == 0) {
            Console.WriteLine("No solutions found");
        }
        else {
            Console.WriteLine($"Found {solutions.Count} solutions:");
            foreach (var solution in solutions) {
                PrintGrid(solution);
                Console.WriteLine();
                for (int row = 0; row < solution.Length; row++) {
                    outp.Write(new string(solution[row]));
                }

                outp.WriteLine();
            }
        }
    }

    private static void PreSolve(char[][] grid, IList<char[]>[] allPossibleRows, IList<char[]>[] allPossibleColumns,
        Constraint[] rowConstraints, Constraint[] colConstraints) {
        int fieldsSet = 0;
        // Set black fields that are in the same place for all possible rows, i.e., intersection for rows
        for (int row = 0; row < grid.Length; row++) {
            bool isBlackForAll = true;

            for (int col = 0; col < grid[0].Length; col++) {
                // already set it so we can skip
                if (grid[row][col] == BLACK) {
                    break;
                }

                foreach (var possibleRow in allPossibleRows[row]) {
                    if (possibleRow[col] != BLACK) {
                        isBlackForAll = false;
                        break;
                    }
                }

                if (isBlackForAll) {
                    grid[row][col] = BLACK;
                    fieldsSet++;
                }

                isBlackForAll = true;

                foreach (var possibleCol in allPossibleColumns[col]) {
                    if (possibleCol[row] != BLACK) {
                        isBlackForAll = false;
                        break;
                    }
                }

                if (isBlackForAll) {
                    grid[row][col] = BLACK;
                    fieldsSet++;
                }

                isBlackForAll = true;
            }
        }

        // if a black field is touching a wall, then we can complete that block
        for (int row = 0; row < grid.Length; row++) {
            if (grid[row][0] == BLACK) {
                for (int i = 0; i < rowConstraints[row].First; i++) {
                    grid[row][i] = BLACK;
                }
            }

            if (grid[row][grid[0].Length - 1] == BLACK) {
                for (int i = grid[0].Length - 1; i >= grid[0].Length - rowConstraints[row].Last; i--) {
                    grid[row][i] = BLACK;
                }
            }
        }

        for (int col = 0; col < grid[0].Length; col++) {
            if (grid[0][col] == BLACK) {
                for (int i = 0; i < colConstraints[col].First; i++) {
                    grid[i][col] = BLACK;
                }
            }

            if (grid[grid.Length - 1][col] == BLACK) {
                for (int i = grid.Length - 1; i >= grid.Length - colConstraints[col].Last; i--) {
                    grid[i][col] = BLACK;
                }
            }
        }

        // remove all rows and columns that are not possible anymore
        int rowsRemoved = 0;
        int colsRemoved = 0;
        for (int row = 0; row < grid.Length; row++) {
            for (int col = 0; col < grid[0].Length; col++) {
                if (grid[row][col] == BLACK) {
                    for (int i = allPossibleRows[row].Count - 1; i >= 0; i--) {
                        if (allPossibleRows[row][i][col] != BLACK) {
                            allPossibleRows[row].RemoveAt(i);
                            rowsRemoved++;
                        }
                    }

                    for (int i = allPossibleColumns[col].Count - 1; i >= 0; i--) {
                        if (allPossibleColumns[col][i][row] != BLACK) {
                            allPossibleColumns[col].RemoveAt(i);
                            colsRemoved++;
                        }
                    }
                }
            }
        }

        Console.WriteLine($"Set {fieldsSet} fields");
        Console.WriteLine($"Removed {rowsRemoved} rows");
        Console.WriteLine($"Removed {colsRemoved} columns");
        PrintGrid(grid);
        // Since we have removed rows and columns maybe we can set more fields
        if (fieldsSet > 0 || rowsRemoved > 0 || colsRemoved > 0) {
            PreSolve(grid, allPossibleRows, allPossibleColumns, rowConstraints, colConstraints);
        }
    }

    private static void SolveNonogramRowWise(IList<char[][]> solutions,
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
                        Console.WriteLine(
                            $"Column {i} breaks constraint: {string.Join(" ", colConstraints[i].Values)}");
#endif
                        return;
                    }
                }
            }
        }

        // we have gone through all rows and know that no column constraints are broken
        if (currentRow == grid.GetLength(0)) {
            Console.WriteLine($"Found solution!");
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

        var possibleRows = allPossibleRows[workingRow];
        foreach (var possibleRow in possibleRows) {
            // set the current row to the possible row
            for (int i = 0; i < grid[0].Length; i++) {
                grid[workingRow][i] = possibleRow[i];
            }

#if DEBUG
            Console.WriteLine($"Solving row {workingRow}");
            PrintGrid(grid);
#endif

            SolveNonogramRowWise(solutions, allPossibleRows, rowOrder, colConstraints, grid, currentRow + 1);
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
        
        // quick and hacky way to handle 0 constraints
        if(constraint.Sum == 0) {
            possibleRows.Add(row);
            return possibleRows;
        }

        GeneratePossibleRowsHelper(possibleRows, row, constraint, 0, 0);

        return possibleRows;
    }

    private static void GeneratePossibleRowsHelper(List<char[]> possibleRows, char[] row, Constraint constraint,
        int position, int blockIndex) {
        // Base case, all blocks have been placed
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
                if (CanPlaceBlockInRow(row, currentPosition, blockWidth)) {
                    // Place the block
                    for (int i = 0; i < blockWidth; i++) {
                        row[currentPosition + i] = BLACK;
                    }

                    GeneratePossibleRowsHelper(possibleRows, row, constraint, currentPosition + blockWidth + 1,
                        blockIndex + 1);

                    // Remove the block
                    for (int i = 0; i < blockWidth; i++) {
                        row[currentPosition + i] = WHITE;
                    }
                }
            }
        }
    }

    private static bool CanPlaceBlockInRow(char[] row, int position, int blockWidth) {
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

    private static List<char[]> GeneratePossibleColumns(Constraint constraint, int height) {
        char[] column = new char[height];
        for (int i = 0; i < height; i++) {
            column[i] = WHITE;
        }

        List<char[]> possibleColumns = new List<char[]>();
        
        // quick and hacky way to handle 0 constraints
        if(constraint.Sum == 0) {
            possibleColumns.Add(column);
            return possibleColumns;
        }

        GeneratePossibleColumnsHelper(possibleColumns, column, constraint, 0, 0);

        return possibleColumns;
    }

    private static void GeneratePossibleColumnsHelper(List<char[]> possibleColumns, char[] column,
        Constraint constraint,
        int position, int blockIndex) {
        // Base case, all blocks have been placed
        if (blockIndex == constraint.Length) {
            var copyOfColumn = (char[])column.Clone();
            possibleColumns.Add(copyOfColumn);
            return;
        }

        // Try to place the current block at all positions to the bottom
        for (int currentPosition = position;
             currentPosition <= column.Length - constraint.Values[blockIndex];
             currentPosition++) {
            if (blockIndex < constraint.Length) {
                int blockHeight = constraint.Values[blockIndex];
                if (CanPlaceBlockInColumn(column, currentPosition, blockHeight)) {
                    // Place the block
                    for (int i = 0; i < blockHeight; i++) {
                        column[currentPosition + i] = BLACK;
                    }

                    GeneratePossibleColumnsHelper(possibleColumns, column, constraint,
                        currentPosition + blockHeight + 1,
                        blockIndex + 1);

                    // Remove the block
                    for (int i = 0; i < blockHeight; i++) {
                        column[currentPosition + i] = WHITE;
                    }
                }
            }
        }
    }

    private static bool CanPlaceBlockInColumn(char[] column, int position, int blockHeight) {
        // Check if there is space for the block
        if (position + blockHeight > column.Length)
            return false;

        // Check if a block is already there
        for (int i = 0; i < blockHeight; i++) {
            if (column[position + i] != WHITE)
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

        for (int column = 0; column < grid.GetLength(1); column++) {
            bool result = BreaksColumnConstraint(grid, constraint, column);
            PrintColumn(grid, column);
            Console.WriteLine($"Column {column}: Constraint Broken = {result}");
        }
    }


    private static bool BreaksColumnConstraint(char[][] grid, Constraint constraint, int column) {
        int height = grid.GetLength(0);
        int requiredBlacks = constraint.Sum; // precalculated now
        int numBlacks = 0;
        // count blacks
        for (int i = 0; i < height; i++) {
            // offset is always same so not too slow?
            if (grid[i][column] == BLACK) {
                numBlacks++;
            }
        }

        bool inBlackBlock = false;
        int currentBlackBlockLength = 0;
        int currentBlock = 0;

        // checking this first should be better for branch prediction, who knows
        if (numBlacks == requiredBlacks) {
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
        }
        else {
            // if to many blacks then has to be wrong if not enough yet then could still be correct
            return numBlacks > requiredBlacks;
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
        public int First => Values[0];
        public int Last => Values[Values.Length - 1];

        public Constraint(int[] values) {
            Values = values;
            Sum = values.Sum();
            Length = values.Length;
        }
    }
}