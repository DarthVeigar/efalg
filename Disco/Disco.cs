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

    static int minSteps = -1;


    static void Main(string[] args) {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using (var outp = new StreamWriter("disco.out")) {
            var w = int.Parse(Next());
            var h = int.Parse(Next());
            var grid = new bool[w, h];

            for (var y = 0; y < h; y++) {
                char[] line = Next().ToCharArray();
                for (var x = 0; x < w; x++) {
                    grid[x, y] = line[x] == '1';
                }
            }

            CountSteps(grid, new bool[w, h], w, h, 0);

            if (minSteps == int.MaxValue) {
                outp.WriteLine("IMPOSSIBLE");
                Console.WriteLine("IMPOSSIBLE");
            }
            else {
                outp.WriteLine(minSteps);
                Console.WriteLine(minSteps);
            }
        }
    }

    private static void CountSteps(bool[,] _field, bool[,] _steppedOn, int _w, int _h, int _steps) {
        // TODO swap x and y order
        // TODO can be done much simpler then backtracking
        
        // check if all tiles are lit
        // TODO instead of checking all tiles keep track of how many are lit and update when step
        bool allLights = true;
        for (var y = 0; y < _h; y++) {
            for (var x = 0; x < _w; x++) {
                if (!_field[x, y]) {
                    allLights = false;
                }
            }
        }

        if (allLights) {
            Console.WriteLine("Found solution with " + _steps + " steps");
            if (minSteps == BigInteger.Parse("-1") || _steps < minSteps)
                minSteps = _steps;
            return;
        }
        // TODO look at upper bound of steps and if it is higher than minSteps then return

        // pick next step
        // TODO dont' need to look at fields before the current field as jumping order doesn't matter
        for (var y = 0; y < _h; y++) {
            for (var x = 0; x < _w; x++) {
                if (!_steppedOn[x, y]) {
                    // make copies of the current state
                    // TODO dont need copy can just redo it (step back on it)
                    var steppedOnCopy = new bool[_w, _h];
                    var fieldCopy = new bool[_w, _h];
                    for (var cy = 0; cy < _h; cy++) {
                        for (var cx = 0; cx < _w; cx++) {
                            steppedOnCopy[cx, cy] = _steppedOn[cx, cy];
                            fieldCopy[cx, cy] = _field[cx, cy];
                        }
                    }

                    // step on field (x,y)
                    _steppedOn[x, y] = true;
                    _field[x, y] = !_field[x, y];
                    // TODO use padding to avoid if
                    if (x > 0)
                        _field[x - 1, y] = !_field[x - 1, y];
                    if (y > 0)
                        _field[x, y - 1] = !_field[x, y - 1];
                    if (x + 1 < _w)
                        _field[x + 1, y] = !_field[x + 1, y];
                    if (y + 1 < _h)
                        _field[x, y + 1] = !_field[x, y + 1];

                    // continue the search, perform more steps
                    CountSteps(_field, _steppedOn, _w, _h, _steps + 1);

                    // restore from copy made above
                    for (var cy = 0; cy < _h; cy++) {
                        for (var cx = 0; cx < _w; cx++) {
                            _steppedOn[cx, cy] = steppedOnCopy[cx, cy];
                            _field[cx, cy] = fieldCopy[cx, cy];
                        }
                    }
                }
            }
        }
    }
}