//code by george.rowlands@students.fhnw.ch

using System.Diagnostics;
using System.Globalization;

namespace Nonogram;

class Nonogram {
    private static readonly IEnumerator<string> lines = File.ReadLines("samples/nonogramThing.in").GetEnumerator();

    private const byte WHITE = 46; // .
    private const byte UNKNOWN = 63; // ?
    private const byte BLACK = 35; // #

    private static string Next() {
        if (!lines.MoveNext()) throw new Exception();
        return lines.Current;
    }

    public static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("nonogram.out");

        var stopwatch = Stopwatch.StartNew();

        // ! Read input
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
            // empty line in this case means 0 constraint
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
            // empty line in this case means 0 constraint
            if (line.Length == 0) {
                var zero = new int[1];
                zero[0] = 0;
                colConstraints[i] = new Constraint(zero);
            }
            else {
                colConstraints[i] = new Constraint(line.Split(' ').Select(int.Parse).ToArray());
            }
        }

        // ! Generate possible rows and columns
        var currentlyPossibleRows = new List<byte[]>[height];
        for (int i = 0; i < height; i++) {
            currentlyPossibleRows[i] = GeneratePossibleRowsOrColumns(rowConstraints[i], width);
        }

        var currentlyPossibleColumns = new List<byte[]>[width];
        for (int i = 0; i < width; i++) {
            currentlyPossibleColumns[i] = GeneratePossibleRowsOrColumns(colConstraints[i], height);
        }

        // ! Pre-solve
        var grid = GetEmptyGrid(height, width);
        // set some guaranteed black elements, so branches can be killed early
        PreSolve(grid, currentlyPossibleRows, currentlyPossibleColumns, rowConstraints, colConstraints);

        // order by number of possible rows
        // idea is to start with the row with the least possible rows
        // as we can then eliminate more possibilities faster. Same as when doing by hand. You always start with the 
        // row with the least possible rows.
        var rowOrder = currentlyPossibleRows.Select((possibleRows, index) => new { possibleRows, index })
            .OrderBy(x => x.possibleRows.Count).Select(x => x.index).ToArray();

        var colOrder = currentlyPossibleColumns.Select((possibleColumns, index) => new { possibleColumns, index })
            .OrderBy(x => x.possibleColumns.Count).Select(x => x.index).ToArray();

#if DEBUG
        Console.WriteLine("Starting to solve");
#endif

        var solutions = new List<byte[][]>();
        SolveNonogram(solutions, currentlyPossibleRows, currentlyPossibleColumns,
            rowOrder, colOrder,
            grid, 0, 0);


        // ! Output results
        stopwatch.Stop();
        Console.WriteLine($"Took {stopwatch.ElapsedMilliseconds} ms");

        if (solutions.Count == 0) {
            Console.WriteLine("No solutions found");
            outp.WriteLine();
        }
        else {
            Console.WriteLine($"Found {solutions.Count} solutions:");
            foreach (var solution in solutions) {
                PrintGrid(solution);
                Console.WriteLine();
                for (int row = 0; row < solution.Length; row++) {
                    for (int col = 0; col < solution[0].Length; col++) {
                        outp.Write((char)solution[row][col]);
                    }
                }
                outp.WriteLine();
            }
        }
    }

    private static void PreSolve(byte[][] grid, List<byte[]>[] currentlyPossibleRows,
        List<byte[]>[] currentlyPossibleColumns,
        Constraint[] rowConstraints, Constraint[] colConstraints) {
        int elementsSet = 0;
        // Set black elements that are in the same place for all possible rows, i.e., intersection for rows
        for (int row = 0; row < grid.Length; row++) {
            bool isSameForAll = true;

            for (int col = 0; col < grid[0].Length; col++) {
                byte element = grid[row][col];
                // already set it from a previous call
                if (element != UNKNOWN) {
                    break;
                }
                else {
                    element = currentlyPossibleRows[row][0][col];
                }

                foreach (var possibleRow in currentlyPossibleRows[row]) {
                    if (possibleRow[col] != element) {
                        isSameForAll = false;
                        break;
                    }
                }

                if (isSameForAll) {
                    grid[row][col] = element;
                    elementsSet++;
                }

                isSameForAll = true;
            }
        }

        // same for columns
        for (int row = 0; row < grid.Length; row++) {
            bool isSameForAll = true;

            for (int col = 0; col < grid[0].Length; col++) {
                byte element = grid[row][col];
                // already set it from a previous call
                if (element != UNKNOWN) {
                    break;
                }
                else {
                    element = currentlyPossibleColumns[col][0][row];
                }

                foreach (var possibleColumn in currentlyPossibleColumns[col]) {
                    if (possibleColumn[row] != element) {
                        isSameForAll = false;
                        break;
                    }
                }

                if (isSameForAll) {
                    grid[row][col] = element;
                    elementsSet++;
                }

                isSameForAll = true;
            }
        }

        // if a black element is touching a wall, then we can complete that block
        // Unfortunately, this will do it even if the block is already complete
        for (int row = 0; row < grid.Length; row++) {
            var isFullRow = rowConstraints[row].First == grid[0].Length;
            // left wall
            if (grid[row][0] == BLACK) {
                for (int i = 0; i < rowConstraints[row].First; i++) {
                    grid[row][i] = BLACK;
                }

                // set the guaranteed white element after the complete block if there is space
                if (!isFullRow) {
                    grid[row][rowConstraints[row].First] = WHITE;
                }
            }

            // right wall
            if (grid[row][grid[0].Length - 1] == BLACK) {
                for (int i = grid[0].Length - 1; i >= grid[0].Length - rowConstraints[row].Last; i--) {
                    grid[row][i] = BLACK;
                }

                if (!isFullRow) {
                    grid[row][grid[0].Length - (rowConstraints[row].Last + 1)] = WHITE;
                }
            }
        }

        for (int col = 0; col < grid[0].Length; col++) {
            var isFullCol = colConstraints[col].First == grid.Length;
            // top wall
            if (grid[0][col] == BLACK) {
                for (int i = 0; i < colConstraints[col].First; i++) {
                    grid[i][col] = BLACK;
                }

                if (!isFullCol) {
                    grid[colConstraints[col].First][col] = WHITE;
                }
            }

            // bottom wall
            if (grid[grid.Length - 1][col] == BLACK) {
                for (int i = grid.Length - 1; i >= grid.Length - colConstraints[col].Last; i--) {
                    grid[i][col] = BLACK;
                }

                if (!isFullCol) {
                    grid[grid.Length - (colConstraints[col].Last + 1)][col] = WHITE;
                }
            }
        }

        // remove all rows and columns that are not possible anymore
        int rowsRemoved = RemoveImpossibleRows(grid, currentlyPossibleRows).Sum(x => x.Count);
        int colsRemoved = RemoveImpossibleColumns(grid, currentlyPossibleColumns).Sum(x => x.Count);

#if DEBUG
        Console.WriteLine($"Set {elementsSet} elements");
        Console.WriteLine($"Removed {rowsRemoved} rows");
        Console.WriteLine($"Removed {colsRemoved} columns");
        PrintGrid(grid);
#endif
        // Since we have made some changes maybe we can set more guaranteed elements
        if (elementsSet > 0 || rowsRemoved > 0 || colsRemoved > 0) {
            PreSolve(grid, currentlyPossibleRows, currentlyPossibleColumns, rowConstraints, colConstraints);
        }
    }

    private static void SolveNonogram(List<byte[][]> solutions,
        List<byte[]>[] currentlyPossibleRows,
        List<byte[]>[] currentlyPossibleColumns,
        int[] rowOrder,
        int[] colOrder,
        byte[][] grid,
        int solvedRows,
        int solvedCols,
        bool justSolvedRow = false
    ) {
        if (justSolvedRow && !AreColumnsValid(grid, currentlyPossibleColumns)) {
            return;
        }

        if (!justSolvedRow && !AreRowsValid(grid, currentlyPossibleRows)) {
            return;
        }

        // if we have solved all rows and columns and the grid is still valid then we have a solution
        if (solvedRows == grid.Length || solvedCols == grid[0].Length) {
#if DEBUG
            PrintGrid(grid);
            Console.WriteLine("Found solution");
#endif
            var copyOfGrid = new byte[grid.Length][];
            for (int i = 0; i < grid.Length; i++) {
                copyOfGrid[i] = (byte[])grid[i].Clone();
            }

            solutions.Add(copyOfGrid);
            return;
        }

        // do we next solve a row or a column? Which has less possibilities?
        var workingRow = rowOrder[solvedRows];
        var workingCol = colOrder[solvedCols];
        // This is after a while no longer true, as we have removed some rows and columns
        // but still a reasonable heuristic, reordering or priority queue is not worth it
        var solvingRow = currentlyPossibleRows[workingRow].Count >= currentlyPossibleColumns[workingCol].Count;

        if (solvingRow) {
            foreach (var possibleRow in currentlyPossibleRows[workingRow]) {
                // set the row
                var rowBefore = grid[workingRow];
                grid[workingRow] = possibleRow;

                // This is slow but was worth a try
                //var removedCols = RemoveImpossibleColumns(grid, currentlyPossibleColumns);

                SolveNonogram(solutions, currentlyPossibleRows,
                    currentlyPossibleColumns, rowOrder, colOrder,
                    grid, solvedRows + 1, solvedCols, solvingRow);

                // backtrack
                grid[workingRow] = rowBefore;
                //AddBackRemovedColumns(currentlyPossibleColumns, removedCols);
            }
        }
        else {
            foreach (var possibleCol in currentlyPossibleColumns[workingCol]) {
                var columnBefore = new byte[grid.Length];
                for (int i = 0; i < grid.Length; i++) {
                    columnBefore[i] = grid[i][workingCol]; // remember
                    grid[i][workingCol] = possibleCol[i]; // set
                }

                //var removedRows = RemoveImpossibleRows(grid, currentlyPossibleRows);

                SolveNonogram(solutions, currentlyPossibleRows,
                    currentlyPossibleColumns, rowOrder, colOrder,
                    grid, solvedRows, solvedCols + 1, solvingRow);

                // backtrack
                for (int i = 0; i < grid.Length; i++) {
                    grid[i][workingCol] = columnBefore[i];
                }
                //AddBackRemovedRows(currentlyPossibleRows, removedRows);
            }
        }
    }

    private static bool AreColumnsValid(byte[][] grid, List<byte[]>[] allPossibleColumns) {
        for (int col = 0; col < grid[0].Length; col++) {
            if (!IsColumnValid(grid, allPossibleColumns[col], col)) {
                return false;
            }
        }

        return true;
    }

    private static bool IsColumnValid(byte[][] grid, List<byte[]> allPossibleColumn, int col) {
        // It is valid if there is at least one possible column that matches
        foreach (byte[] possibleColumn in allPossibleColumn) {
            bool matching = true;
            for (int i = 0; i < grid.Length; i++) {
                byte element = grid[i][col];
                byte otherElement = possibleColumn[i];

                if (element == BLACK && otherElement != BLACK) {
                    matching = false;
                    break;
                }
                else if (element == WHITE && otherElement != WHITE) {
                    matching = false;
                    break;
                }
            }

            if (matching) {
                return true;
            }
        }

        return false;
    }

    private static bool AreRowsValid(byte[][] grid, List<byte[]>[] allPossibleRows) {
        for (int row = 0; row < grid.Length; row++) {
            if (!IsRowValid(grid, allPossibleRows[row], row)) {
                return false;
            }
        }

        return true;
    }

    private static bool IsRowValid(byte[][] grid, List<byte[]> allPossibleRow, int row) {
        foreach (byte[] possibleRow in allPossibleRow) {
            bool matching = true;
            for (int i = 0; i < grid[0].Length; i++) {
                byte element = grid[row][i];
                byte otherElement = possibleRow[i];

                if (element == BLACK && otherElement != BLACK) {
                    matching = false;
                    break;
                }
                else if (element == WHITE && otherElement != WHITE) {
                    matching = false;
                    break;
                }
            }

            if (matching) {
                return true;
            }
        }

        return false;
    }


    private static List<byte[]>[] RemoveImpossibleRows(byte[][] grid, List<byte[]>[] currentlyPossibleRows) {
        var removedRows = new List<byte[]>[currentlyPossibleRows.Length];
        for (int row = 0; row < currentlyPossibleRows.Length; row++) {
            removedRows[row] = new List<byte[]>();
            for (int i = currentlyPossibleRows[row].Count - 1; i >= 0; i--) {
                var possibleRow = currentlyPossibleRows[row][i];
                for (int col = 0; col < grid[0].Length; col++) {
                    if (grid[row][col] != UNKNOWN && possibleRow[col] != grid[row][col]) {
                        removedRows[row].Add(possibleRow);
                        currentlyPossibleRows[row].RemoveAt(i);
                        break;
                    }
                }
            }
        }

        return removedRows;
    }

    private static void AddBackRemovedRows(List<byte[]>[] rows, List<byte[]>[] removedRows) {
        for (int i = 0; i < removedRows.Length; i++) {
            rows[i].AddRange(removedRows[i]);
        }
    }

    private static List<byte[]>[] RemoveImpossibleColumns(byte[][] grid, List<byte[]>[] currentlyPossibleColumns) {
        var removedColumns = new List<byte[]>[currentlyPossibleColumns.Length];
        for (int col = 0; col < currentlyPossibleColumns.Length; col++) {
            removedColumns[col] = new List<byte[]>();
            for (int i = currentlyPossibleColumns[col].Count - 1; i >= 0; i--) {
                var possibleColumn = currentlyPossibleColumns[col][i];
                for (int row = 0; row < grid.Length; row++) {
                    if (grid[row][col] != UNKNOWN && possibleColumn[row] != grid[row][col]) {
                        removedColumns[col].Add(possibleColumn);
                        currentlyPossibleColumns[col].RemoveAt(i);
                        break;
                    }
                }
            }
        }

        return removedColumns;
    }

    private static void AddBackRemovedColumns(List<byte[]>[] columns, List<byte[]>[] removedColumns) {
        for (int i = 0; i < removedColumns.Length; i++) {
            columns[i].AddRange(removedColumns[i]);
        }
    }

    private static List<byte[]> GeneratePossibleRowsOrColumns(Constraint constraint, int size) {
        byte[] rowOrColumn = new byte[size];
        for (int i = 0; i < size; i++) {
            rowOrColumn[i] = WHITE;
        }

        List<byte[]> possibleRowsOrColumns = new List<byte[]>();

        // quick and hacky way to handle 0 constraints
        if (constraint.Sum == 0) {
            possibleRowsOrColumns.Add(rowOrColumn);
            return possibleRowsOrColumns;
        }

        GeneratePossibleRowsOrColumnsHelper(possibleRowsOrColumns, rowOrColumn, constraint, 0, 0);

        return possibleRowsOrColumns;
    }

    private static void GeneratePossibleRowsOrColumnsHelper(List<byte[]> possibleRowsOrColumns, byte[] rowOrColumn,
        Constraint constraint,
        int position, int blockIndex) {
        // Base case, all blocks have been placed
        if (blockIndex == constraint.Length) {
            var copyOfRowOrColumn = (byte[])rowOrColumn.Clone();
            possibleRowsOrColumns.Add(copyOfRowOrColumn);
            return;
        }

        // Try to place the current block at all positions
        int size = rowOrColumn.Length - constraint.Values[blockIndex] + 1;
        for (int currentPosition = position; currentPosition < size; currentPosition++) {
            if (blockIndex < constraint.Length) {
                int blockSize = constraint.Values[blockIndex];
                if (CanPlaceBlock(rowOrColumn, currentPosition, blockSize)) {
                    // Place the block
                    for (int i = 0; i < blockSize; i++) {
                        rowOrColumn[currentPosition + i] = BLACK;
                    }

                    GeneratePossibleRowsOrColumnsHelper(possibleRowsOrColumns, rowOrColumn, constraint,
                        currentPosition + blockSize + 1,
                        blockIndex + 1);

                    // Remove the block
                    for (int i = 0; i < blockSize; i++) {
                        rowOrColumn[currentPosition + i] = WHITE;
                    }
                }
            }
        }
    }

    private static bool CanPlaceBlock(byte[] rowOrColumn, int position, int blockSize) {
        // Check if there is space for the block
        int size = rowOrColumn.Length;
        if (position + blockSize > size)
            return false;

        // Check if a block is already there
        for (int i = 0; i < blockSize; i++) {
            if (rowOrColumn[position + i] != WHITE)
                return false;
        }

        return true;
    }


    private static byte[][] GetEmptyGrid(int height, int width) {
        var grid = new byte[height][];
        for (int i = 0; i < height; i++) {
            grid[i] = new byte[width];
            for (int j = 0; j < width; j++) {
                grid[i][j] = UNKNOWN;
            }
        }

        return grid;
    }

    private static void PrintRow(byte[][] grid, int row) {
        for (int i = 0; i < grid[0].Length; i++) {
            Console.Write((char)grid[row][i]);
        }
        
        Console.WriteLine();
    }

    private static void PrintGrid(byte[][] grid) {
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