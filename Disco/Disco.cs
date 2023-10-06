//code by george.rowlands@students.fhnw.ch

using System.Globalization;
using System.Numerics;

class Disco {
    static readonly IEnumerator<string> inp = File.ReadLines("disco.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    // TODO is -1 better or int.MaxValue
    static int minSteps = -1;


    static void Main(string[] args) {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using (var outp = new StreamWriter("disco.out")) {
            var w = int.Parse(Next());
            var h = int.Parse(Next());
            var grid = new bool[h, w];

            int initiallyOn = 0;
            for (var y = 0; y < h; y++) {
                char[] line = Next().ToCharArray();
                for (var x = 0; x < w; x++) {
                    if (line[x] == '1') {
                        grid[y, x] = true;
                        initiallyOn++;
                    }
                }
            }

            DiscoFloor floor = new DiscoFloor(grid, initiallyOn);

            CountSteps(floor,0, 0, 0);

            if (minSteps == -1) {
                outp.WriteLine("IMPOSSIBLE");
#if DEBUG
                Console.WriteLine("IMPOSSIBLE");
#endif
            }
            else {
                outp.WriteLine(minSteps);
#if DEBUG
                Console.WriteLine(minSteps);
#endif
            }
        }
    }

    private static void CountSteps(DiscoFloor floor,int numSteps, int prevY,
        int prevX) {
        // TODO can be done much simpler then backtracking

        // look at upper bound of steps and if it is higher than minSteps then return
        if (numSteps >= minSteps && minSteps != -1)
            return;

        // TODO instead of checking all tiles keep track of how many are lit and update when step
        if (AllTilesOn(floor)) {
            if (minSteps == -1 || numSteps < minSteps)
                minSteps = numSteps;
            return;
        }

        // pick next step
        // TODO dont' need to look at fields before the current field as jumping order doesn't matter
        for (var y = prevY; y < floor.Height; y++) {
            for (var x = prevX; x < floor.Width; x++) {
                // find a field that hasn't been stepped on yet
                if (!floor.Visited[y, x]) {
                    // step on it
                    StepOn(floor, x, y);
                    floor.Visited[y, x] = true;

                    CountSteps(floor, numSteps + 1, y, x);

                    // to restore we can just step on it again
                    StepOn(floor, x, y);
                    floor.Visited[y, x] = false;
                }
            }
        }
    }

    private static void StepOn(DiscoFloor floor, int x, int y) {
        // TODO use padding to avoid if
        // left
        if (x > 0)
            floor.TilesOn += SwapTile(floor, x - 1, y);
        // right
        if (x < floor.Width - 1)
            floor.TilesOn += SwapTile(floor, x + 1, y);
        // top
        if (y > 0)
            floor.TilesOn += SwapTile(floor, x, y - 1);
        // bottom
        if (y < floor.Height - 1)
            floor.TilesOn += SwapTile(floor, x, y + 1);
        // center
        floor.TilesOn += SwapTile(floor, x, y);
    }
    
    private static int SwapTile(DiscoFloor floor, int x, int y) {
        floor.Grid[y,x] = !floor.Grid[y, x];
        // return 1 is now on and -1 if now off
        return floor.Grid[y, x] ? 1 : -1;
    }

    private static bool AllTilesOn(DiscoFloor floor) {
        return floor.TilesOn == floor.NumTiles;
        /*
        for (var y = 0; y < grid.GetLength(0); y++) {
            for (var x = 0; x < grid.GetLength(1); x++) {
                if (!grid[y, x])
                    return false;
            }
        }

        return true;
        */
    }

    class DiscoFloor {
        public bool[,] Grid;
        public int Width;
        public int Height;
        public int NumTiles => Width * Height;
        
        public bool[,] Visited;
        public int TilesOn;
        
        public DiscoFloor(bool[,] grid, int initiallyOn) {
            Grid = grid;
            Width = Grid.GetLength(1);
            Height = Grid.GetLength(0);
            Visited = new bool[Height, Width];
            TilesOn = initiallyOn;
        }
    }
}