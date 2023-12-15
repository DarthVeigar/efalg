//code by george.rowlands@students.fhnw.ch

using System.Collections;
using System.Diagnostics;
using System.Globalization;
using StreamWriter = System.IO.StreamWriter;

class Tetris {
    static readonly IEnumerator<string> inp = File.ReadLines("tetris.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    const int FIELD_WIDTH = 3;
    const int PLACEMENT_HEIGHT = 4;
    const int PLACEMENT_WIDTH = 3;
    const char EMPTY = '.';
    const char FILLED = '#';

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("tetris.out");

        (var pieces, var instructions) = ParseInput();
        var heights = new int[FIELD_WIDTH];

        var memo = new Dictionary<(int,int,int,int), int>();

        int MinHeight(int[] heights, int intructionIndex) {
            if (intructionIndex > instructions.Length - 1) {
                return heights.Max();
            }

            //var hash = GetHash(heights, intructionIndex);
            var hash = (heights[0], heights[1], heights[2], intructionIndex);
            
            if (memo.ContainsKey(hash)) {
                return memo[hash];
            }

            var instruction = instructions[intructionIndex];
            var piece = pieces[instruction];

            foreach (var placement in piece.Placements) {
                var previousHeights = CopyArray(heights);
                heights = PlacePiece(placement, heights);
                var result = MinHeight(heights, intructionIndex + 1);
                
                if (!memo.ContainsKey(hash)) {
                    memo.Add(hash, result);
                }
                else {
                    memo[hash] = Math.Min(memo[hash], result);
                }

                // backtrack
                heights = previousHeights;
            }

            return memo[hash];
        }

        var minHeight = MinHeight(heights, 0);
#if DEBUG
        Console.WriteLine(minHeight);
#endif
        outp.Write(minHeight);
    }

    static int[] PlacePiece(Placement placement, int[] heights) {
        var loadedHeights = new int[PLACEMENT_WIDTH];
        for (var x = 0; x < PLACEMENT_WIDTH; x++) {
            loadedHeights[x] += heights[x] + placement.Load[x];
        }
#if DEBUG
        Console.WriteLine($"Heights: {string.Join(" ", heights)}");
        Console.WriteLine($"Placing:");
        for (var y = 0; y < PLACEMENT_HEIGHT; y++) {
            for (var x = 0; x < PLACEMENT_WIDTH; x++) {
                Console.Write(placement.Grid[y][x]);
            }

            Console.WriteLine();
        }

        Console.WriteLine($"LoadedHeights: {string.Join(" ", loadedHeights)}");
#endif

        var addHeight = heights.Min();
        // try and add at this height otherwise add at the next height
        var canAdd = false;
        while (!canAdd) {
            var acceptedColumns = 0;
            for (var x = 0; x < PLACEMENT_WIDTH; x++) {
                // if this is the case for all we can add at this height
                if (addHeight + placement.HeightProfileAbove[x] >= loadedHeights[x] || placement.Load[x] == 0) {
                    acceptedColumns++;
                }
                else {
                    //Console.WriteLine($"Cannot add at height {addHeight} because of column {x}");
                }
            }

            if (acceptedColumns == PLACEMENT_WIDTH) {
                canAdd = true;
            }
            else {
                addHeight++;
            }
        }

        var newHeights = CopyArray(heights);
        for (var x = 0; x < PLACEMENT_WIDTH; x++) {
            if (placement.HeightProfileAbove[x] > 0) {
                newHeights[x] = addHeight + placement.HeightProfileAbove[x];
            }
        }
#if DEBUG
        Console.WriteLine($"Adding at height: {addHeight}");
        Console.WriteLine($"NewHeights: {string.Join(" ", newHeights)}");
#endif

        return newHeights;
    }

    class Piece {
        public List<Placement> Placements = new List<Placement>();
    }

    static string GetHash(int[] height, int instrucitonIndex) {
        return string.Join(";", height) + ";" + instrucitonIndex;
    }

    class Placement {
        // what are the heights from the groundline if we look at it from above
        public int[] HeightProfileAbove;

        // what are the heights from the groundline if we look at it from below
        public int[] HeightProfileBelow;

        public int[] Load = new int[PLACEMENT_WIDTH];

        public char[][] Grid;


        public Placement(char[][] grid) {
            Grid = grid;
            HeightProfileAbove = GetProfileFromAbove(grid);
            HeightProfileBelow = GetProfileFromBelow(grid);
            for (int i = 0; i < Load.Length; i++) {
                Load[i] = HeightProfileAbove[i] - HeightProfileBelow[i];
            }
        }

        private int[] GetProfileFromBelow(char[][] grid) {
            var heightProfileFromBelow = new int[PLACEMENT_WIDTH];
            for (var x = 0; x < PLACEMENT_WIDTH; x++) {
                for (var y = PLACEMENT_HEIGHT - 1; y >= 0; y--) {
                    if (grid[y][x] == FILLED) {
                        heightProfileFromBelow[x] = PLACEMENT_HEIGHT - y - 1;
                        break;
                    }
                }
            }

            return heightProfileFromBelow;
        }

        private int[] GetProfileFromAbove(char[][] grid) {
            var heightProfileFromAbove = new int[PLACEMENT_WIDTH];
            for (var x = 0; x < PLACEMENT_WIDTH; x++) {
                for (var y = 0; y < PLACEMENT_HEIGHT; y++) {
                    if (grid[y][x] == FILLED) {
                        heightProfileFromAbove[x] = PLACEMENT_HEIGHT - y;
                        break;
                    }
                }
            }

            return heightProfileFromAbove;
        }
    }


    static (Dictionary<char, Piece>, char[]) ParseInput() {
        var numPieces = int.Parse(Next());
        var pieces = new Dictionary<char, Piece>();
        for (var i = 0; i < numPieces; i++) {
            var key = Next()[0];
            var numRotations = int.Parse(Next());

            var piece = new Piece();
            for (var j = 0; j < numRotations; j++) {
                var grid = new char[PLACEMENT_HEIGHT][];
                for (var k = 0; k < PLACEMENT_HEIGHT; k++) {
                    var tokens = Next().ToCharArray();
                    Debug.Assert(tokens.Length == PLACEMENT_WIDTH);
                    grid[k] = tokens;
                }

                piece.Placements.Add(new Placement(grid));

                Next(); // empty line
            }

            pieces.Add(key, piece);
        }

        var instructions = Next().ToCharArray();

#if DEBUG
        foreach (var instruction in instructions) {
            Console.Write(instruction + " ");
        }

        Console.WriteLine();
        Console.WriteLine($"NumPieces: {numPieces}");
        foreach (var piece in pieces) {
            Console.WriteLine(piece.Key + ":");
            foreach (var placement in piece.Value.Placements) {
                Console.Write("Load: ");
                foreach (var load in placement.Load) {
                    Console.Write(load + " ");
                }

                Console.WriteLine();
                Console.Write("HeightProfileAbove: ");
                foreach (var height in placement.HeightProfileAbove) {
                    Console.Write(height + " ");
                }

                Console.WriteLine();
                Console.Write("HeightProfileBelow: ");
                foreach (var height in placement.HeightProfileBelow) {
                    Console.Write(height + " ");
                }

                Console.WriteLine();

                for (var y = 0; y < PLACEMENT_HEIGHT; y++) {
                    for (var x = 0; x < PLACEMENT_WIDTH; x++) {
                        Console.Write(placement.Grid[y][x]);
                    }

                    Console.WriteLine();
                }

                Console.WriteLine();
            }
        }
#endif
        return (pieces, instructions);
    }

    static int[] CopyArray(int[] array) {
        var copy = new int[array.Length];
        for (var i = 0; i < array.Length; i++) {
            copy[i] = array[i];
        }

        return copy;
    }
}