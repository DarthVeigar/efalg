//code by george.rowlands@students.fhnw.ch

using System.Diagnostics;
using System.Globalization;

namespace Nonogram;

class Nonogram {
    private static readonly IEnumerator<string> lines = File.ReadLines("samples/nonogramSledge.in").GetEnumerator();

    private const char WHITE = '.';
    private const char UNKNOWN = '?';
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
        var allPossibleRows = new List<char[]>[height];
        for (int i = 0; i < height; i++) {
            allPossibleRows[i] = GeneratePossibleRows(rowConstraints[i], width);
        }

#if DEBUG
        Console.WriteLine("Generated all possible rows");
        for (int row = 0; row < height; row++) {
            Console.WriteLine($"Row {row}: constraints: {string.Join(" ", rowConstraints[row].Values)}");
            foreach (var possibleRow in allPossibleRows[row]) {
                Console.WriteLine(possibleRow);
            }
        }
#endif

        var allPossibleColumns = new List<char[]>[width];
        for (int i = 0; i < width; i++) {
            allPossibleColumns[i] = GeneratePossibleColumns(colConstraints[i], height);
        }

#if DEBUG
        Console.WriteLine("Generated all possible cols");
        for (int col = 0; col < width; col++) {
            Console.WriteLine($"Column {col}: constraints: {string.Join(" ", colConstraints[col].Values)}");
            foreach (var possibleColumn in allPossibleColumns[col]) {
                Console.WriteLine(possibleColumn);
            }
        }
#endif

        var grid = GetEmptyGrid(height, width);

        var currentlyPossibleRows = new List<char[]>[height];
        for (int i = 0; i < height; i++) {
            currentlyPossibleRows[i] = new List<char[]>(allPossibleRows[i]);
        }

        var currentlyPossibleColumns = new List<char[]>[width];
        for (int i = 0; i < width; i++) {
            currentlyPossibleColumns[i] = new List<char[]>(allPossibleColumns[i]);
        }

        // set some guaranteed black fields, so branches can be killed early
        PreSolve(grid, currentlyPossibleRows, currentlyPossibleColumns, rowConstraints, colConstraints);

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
               Console.WriteLine("Starting to solve");
#endif

        var solutions = new List<char[][]>();

        SolveNonogram(solutions, allPossibleRows, allPossibleColumns, currentlyPossibleRows, currentlyPossibleColumns,
            rowOrder, colOrder, rowConstraints,
            colConstraints, grid, 0, 0);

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

    private static void PreSolve(char[][] grid, List<char[]>[] allPossibleRows, List<char[]>[] allPossibleColumns,
        Constraint[] rowConstraints, Constraint[] colConstraints) {
        // If there is only one possible row for a row, then we can set that row
        for (int row = 0; row < grid.Length; row++) {
            if (allPossibleRows[row].Count == 1) {
                grid[row] = allPossibleRows[row][0];
            }
        }

        // same for columns
        for (int col = 0; col < grid[0].Length; col++) {
            if (allPossibleColumns[col].Count == 1) {
                for (int row = 0; row < grid.Length; row++) {
                    grid[row][col] = allPossibleColumns[col][0][row];
                }
            }
        }

        int fieldsSet = 0;
        // Set black fields that are in the same place for all possible rows, i.e., intersection for rows
        for (int row = 0; row < grid.Length; row++) {
            bool isSameForAll = true;

            for (int col = 0; col < grid[0].Length; col++) {
                char element = grid[row][col];
                // already set it from a previous call
                if (element != UNKNOWN) {
                    break;
                }
                else {
                    element = allPossibleRows[row][0][col];
                }

                foreach (var possibleRow in allPossibleRows[row]) {
                    if (possibleRow[col] != element) {
                        isSameForAll = false;
                        break;
                    }
                }

                if (isSameForAll) {
                    grid[row][col] = element;
                    fieldsSet++;
                }

                isSameForAll = true;
            }
        }

        // same for columns
        for (int row = 0; row < grid.Length; row++) {
            bool isSameForAll = true;

            for (int col = 0; col < grid[0].Length; col++) {
                char element = grid[row][col];
                // already set it from a previous call
                if (element != UNKNOWN) {
                    break;
                }
                else {
                    element = allPossibleColumns[col][0][row];
                }

                foreach (var possibleColumn in allPossibleColumns[col]) {
                    if (possibleColumn[row] != element) {
                        isSameForAll = false;
                        break;
                    }
                }

                if (isSameForAll) {
                    grid[row][col] = element;
                    fieldsSet++;
                }

                isSameForAll = true;
            }
        }

        // if a black field is touching a wall, then we can complete that block
        for (int row = 0; row < grid.Length; row++) {
            var isFullRow = rowConstraints[row].First == grid[0].Length;
            // left wall
            if (grid[row][0] == BLACK) {
                for (int i = 0; i < rowConstraints[row].First; i++) {
                    grid[row][i] = BLACK;
                }

                // set the guaranteed white field after the complete block if there is space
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
        int rowsRemoved = 0;
        int colsRemoved = 0;
        for (int row = 0; row < grid.Length; row++) {
            for (int col = 0; col < grid[0].Length; col++) {
                var element = grid[row][col];
                if (grid[row][col] != UNKNOWN) {
                    for (int i = allPossibleRows[row].Count - 1; i >= 0; i--) {
                        if (allPossibleRows[row][i][col] != element) {
                            allPossibleRows[row].RemoveAt(i);
                            rowsRemoved++;
                        }
                    }

                    for (int i = allPossibleColumns[col].Count - 1; i >= 0; i--) {
                        if (allPossibleColumns[col][i][row] != element) {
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
        // Since we have made some changes maybe we can set more guaranteed fields
        if (fieldsSet > 0 || rowsRemoved > 0 || colsRemoved > 0) {
            PreSolve(grid, allPossibleRows, allPossibleColumns, rowConstraints, colConstraints);
        }
    }

    private static void SolveNonogram(List<char[][]> solutions,
        List<char[]>[] allPossibleRows,
        List<char[]>[] allPossibleColumns,
        List<char[]>[] currentlyPossibleRows,
        List<char[]>[] currentlyPossibleColumns,
        int[] rowOrder,
        int[] colOrder,
        Constraint[] rowConstraints,
        Constraint[] colConstraints,
        char[][] grid,
        int solvedRows,
        int solvedCols,
        bool justSolvedRow = false
    ) {
        if (justSolvedRow && !AreColumnsValid(grid, colConstraints, allPossibleColumns)) {
            return;
        }

        if (!justSolvedRow && !AreRowsValid(grid, rowConstraints, allPossibleRows)) {
            return;
        }

        // if we have solved all rows and columns and the grid is still valid then we have a solution
        if (solvedRows == grid.Length || solvedCols == grid[0].Length) {
            PrintGrid(grid);
            Console.WriteLine("Found solution");
            var copyOfGrid = new char[grid.Length][];
            for (int i = 0; i < grid.Length; i++) {
                copyOfGrid[i] = (char[])grid[i].Clone();
            }

            solutions.Add(copyOfGrid);
            return;
        }

        // do we next solve a row or a column? Which has less possibilities?
        // already solved all rows, so we can only solve columns
        var workingRow = rowOrder[solvedRows];
        var workingCol = colOrder[solvedCols];
        var solvingRow = allPossibleRows[workingRow].Count >= allPossibleColumns[workingCol].Count;

        if (solvingRow) {
            foreach (var possibleRow in currentlyPossibleRows[workingRow]) {
                // set the row
                var rowBefore = grid[workingRow];
                grid[workingRow] = possibleRow;

                var removedCols = RemoveImpossibleColumns(grid, currentlyPossibleColumns);

                SolveNonogram(solutions, allPossibleRows, allPossibleColumns, currentlyPossibleRows,
                    currentlyPossibleColumns, rowOrder, colOrder, rowConstraints,
                    colConstraints, grid, solvedRows + 1, solvedCols, solvingRow);

                // backtrack
                grid[workingRow] = rowBefore;
                AddBackRemovedColumns(currentlyPossibleColumns, removedCols);
            }
        }
        else {
            // same as for rows
            foreach (var possibleCol in currentlyPossibleColumns[workingCol]) {
                var colBefore = new char[grid.Length];
                for (int i = 0; i < grid.Length; i++) { 
                    colBefore[i] = grid[i][workingCol]; // remember
                    grid[i][workingCol] = possibleCol[i]; // set
                }

                var removedRows = RemoveImpossibleRows(grid, currentlyPossibleRows);

                SolveNonogram(solutions, allPossibleRows, allPossibleColumns, currentlyPossibleRows,
                    currentlyPossibleColumns, rowOrder, colOrder, rowConstraints,
                    colConstraints, grid, solvedRows, solvedCols + 1, solvingRow);

                // backtrack
                for (int i = 0; i < grid.Length; i++) {
                    grid[i][workingCol] = colBefore[i];
                }
                AddBackRemovedRows(currentlyPossibleRows, removedRows);
            }
        }
    }

    private static bool AreColumnsValid(char[][] grid, Constraint[] colConstraints, List<char[]>[] allPossibleColumns) {
        for (int col = 0; col < grid[0].Length; col++) {
            if (!IsColumnValid(grid, colConstraints[col], allPossibleColumns[col], col)) {
                return false;
            }
        }

        return true;
    }

    private static bool IsColumnValid(char[][] grid, Constraint constraint, List<char[]> allPossibleColumn, int col) {
        char[] givenColumn = new char[grid.Length];
        for (int i = 0; i < grid.Length; i++) {
            givenColumn[i] = grid[i][col];
        }

        foreach (char[] possibleColumn in allPossibleColumn) {
            bool matching = true;
            for (int i = 0; i < givenColumn.Length; i++) {
                char cell = givenColumn[i];
                char possibleCell = possibleColumn[i];

                if (cell == BLACK && possibleCell != BLACK) {
                    matching = false;
                    break;
                }
                else if (cell == WHITE && possibleCell != WHITE) {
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

    private static bool AreRowsValid(char[][] grid, Constraint[] rowConstraints, List<char[]>[] allPossibleRows) {
        for (int row = 0; row < grid.Length; row++) {
            if (!IsRowValid(grid, rowConstraints[row], allPossibleRows[row], row)) {
                return false;
            }
        }

        return true;
    }

    private static bool IsRowValid(char[][] grid, Constraint constraint, List<char[]> allPossibleRow, int row) {
        char[] givenRow = grid[row];
        foreach (char[] possibleRow in allPossibleRow) {
            bool matching = true;
            for (int i = 0; i < givenRow.Length; i++) {
                char cell = givenRow[i];
                char possibleCell = possibleRow[i];

                if (cell == BLACK && possibleCell != BLACK) {
                    matching = false;
                    break;
                }
                else if (cell == WHITE && possibleCell != WHITE) {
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


    private static List<char[]>[] RemoveImpossibleRows(char[][] grid, List<char[]>[] allPossibleRows) {
        var removedRows = new List<char[]>[allPossibleRows.Length];
        for (int row = 0; row < allPossibleRows.Length; row++) {
            removedRows[row] = new List<char[]>();
            for (int i = allPossibleRows[row].Count - 1; i >= 0; i--) {
                var possibleRow = allPossibleRows[row][i];
                for (int col = 0; col < grid[0].Length; col++) {
                    if (grid[row][col] != UNKNOWN && possibleRow[col] != grid[row][col]) {
                        removedRows[row].Add(possibleRow);
                        allPossibleRows[row].RemoveAt(i);
                        break;
                    }
                }
            }
        }

        return removedRows;
    }

    private static void AddBackRemovedRows(List<char[]>[] allPossibleRows, List<char[]>[] removedRows) {
        for (int i = 0; i < removedRows.Length; i++) {
            allPossibleRows[i].AddRange(removedRows[i]);
        }
    }

    private static List<char[]>[] RemoveImpossibleColumns(char[][] grid, List<char[]>[] allPossibleColumns) {
        var removedCols = new List<char[]>[allPossibleColumns.Length];
        for (int col = 0; col < allPossibleColumns.Length; col++) {
            removedCols[col] = new List<char[]>();
            for (int i = allPossibleColumns[col].Count - 1; i >= 0; i--) {
                var possibleColumn = allPossibleColumns[col][i];
                for (int row = 0; row < grid.Length; row++) {
                    if (grid[row][col] != UNKNOWN && possibleColumn[row] != grid[row][col]) {
                        removedCols[col].Add(possibleColumn);
                        allPossibleColumns[col].RemoveAt(i);
                        break;
                    }
                }
            }
        }

        return removedCols;
    }

    private static void AddBackRemovedColumns(List<char[]>[] allPossibleColumns, List<char[]>[] removedCols) {
        for (int i = 0; i < removedCols.Length; i++) {
            allPossibleColumns[i].AddRange(removedCols[i]);
        }
    }

    private static List<char[]> GeneratePossibleRows(Constraint constraint, int width) {
        char[] row = new char[width];
        for (int i = 0; i < width; i++) {
            row[i] = WHITE;
        }

        List<char[]> possibleRows = new List<char[]>();

        // quick and hacky way to handle 0 constraints
        if (constraint.Sum == 0) {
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
        if (constraint.Sum == 0) {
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

    private static char[][] GetEmptyGrid(int height, int width) {
        var grid = new char[height][];
        for (int i = 0; i < height; i++) {
            grid[i] = new char[width];
            for (int j = 0; j < width; j++) {
                grid[i][j] = UNKNOWN;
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