//code by george.rowlands@students.fhnw.ch

using System.Globalization;

class Mosaic {
    static readonly IEnumerator<string> inp = File.ReadLines("mosaic.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("mosaic.out");

        // 1 <= n <= 10'000'000
        var area = int.Parse(Next());
        // 1 <= a <= b <= 1'000
        var a = int.Parse(Next());
        var b = int.Parse(Next());

        var tiles = new List<Tile>();
        for (int i = a; i <= b; i++) {
            // only allow square tiles
            tiles.Add(new Tile(i, i));
        }

        // looking at big tiles first is faster
        tiles = tiles.OrderByDescending(tile => tile.Width).ToList();

#if DEBUG
        foreach (var tile in tiles) {
            Console.WriteLine($"Tile: {tile.Height}x{tile.Width}");
        }
#endif

        // TODO generate these as we go => less space
        // dimensions can be done smarter just try all divisions and see if multplies to area
        var mosaicFields = GetMosaicFields(area);
#if DEBUG
        foreach (var mosaicField in mosaicFields) {
            Console.WriteLine($"Mosaic: {mosaicField.Height}x{mosaicField.Width}");
        }
#endif

        int numMosaics = GetUniqueMosaics(mosaicFields, tiles);
#if DEBUG
        Console.WriteLine(numMosaics);
#endif
        outp.Write(numMosaics);
    }

    static int GetUniqueMosaics(List<MosaicField> mosaicFields, List<Tile> tiles) {
        // if we only have 1x1 tiles, we can only have 2 unique mosaics per field
        // TODO this doesn't belong here
        if (tiles.All(tile => tile.Height == 1)) {
#if DEBUG
            Console.WriteLine("Only 1x1 tiles");
#endif
            return mosaicFields.Count * 2;
        }

        int uniqueMosaics = 0;
        foreach (var mosaicField in mosaicFields) {
#if DEBUG
            Console.WriteLine($"Starting Mosaic: {mosaicField.Height}x{mosaicField.Width}");
#endif
            /* Some pre-checks to speed up the algorithm */

            // if the field is smaller than the smallest tile, skip it
            // TODO this is slow just do it once and pass it if rly wanna do this
            if (mosaicField.Height < tiles.Min(tile => tile.Height) ||
                mosaicField.Width < tiles.Min(tile => tile.Width)) {
# if DEBUG
                Console.WriteLine("Field too small");
# endif
                continue;
            }

            // if the field is 1xZ and we have a tile of size 1x1, we know there are only 2 unique mosaics (1xZ and Zx1)
            // TODO this is slow
            if (mosaicField.Height == 1 && tiles.Any(tile => tile.Height == 1)) {
# if DEBUG
                Console.WriteLine("Field has height 1 and we have a 1x1 tile => 2 unique mosaics");
# endif
                uniqueMosaics += 2;
                continue;
            }

            /* End of pre-checks */

            var result = GetUniqueMosaicsHelper(mosaicField, tiles, 0, 0);
            // count square only once
            if (mosaicField.Width == mosaicField.Height) {
                uniqueMosaics += result;
#if DEBUG
                Console.WriteLine($"Found {result} mosaics");
#endif
            }
            else {
                // count non square twice
                uniqueMosaics += 2 * result;
#if DEBUG
                Console.WriteLine($"Found {result} mosaics");
#endif
            }
        }

        return uniqueMosaics;
    }

    static int GetUniqueMosaicsHelper(MosaicField mosaic, List<Tile> tiles, int x, int y) {
        if (IsComplete(mosaic)) {
#if DEBUG
            Console.WriteLine($"Mosaic complete");
#endif
            return 1;
        }

        int numMosaics = 0;

        // we need this flag for when coming back up the stack
        // if in a 3x2 mosaic we place a 2x2 tile in the first row
        // we need to skip the second row. but when coming back up the stack
        // these fields are still occupied as the tile is still placed
        bool skipped = false;

        foreach (var tile in tiles) {
            // already occupied from placing an earlier tile
            if (mosaic.Field[y][x] && !skipped) {
                skipped = true;
#if DEBUG
                Console.WriteLine("Skip");
#endif
                if (x == mosaic.Width - 1) {
#if DEBUG
                    Console.WriteLine("Next row -> Skip");
#endif
                    numMosaics += GetUniqueMosaicsHelper(mosaic, tiles, 0, y + 1);
                }
                else {
                    numMosaics += GetUniqueMosaicsHelper(mosaic, tiles, x + 1, y);
                }
            }
            else if (HasSpaceForTile(mosaic, tile, x, y)) {
#if DEBUG
                Console.WriteLine($"Has space for tile: {tile.Width}x{tile.Height} at {y},{x}");
#endif
                if (CanPlaceTile(mosaic, tile, x, y)) {
                    PlaceTile(mosaic, tile, x, y);
#if DEBUG
                    Console.WriteLine($"Placed tile: {tile.Width}x{tile.Height} at {y},{x}");
#endif

                    if (x + tile.Width == mosaic.Width) {
#if DEBUG
                        Console.WriteLine("Next row -> End");
#endif
                        numMosaics += GetUniqueMosaicsHelper(mosaic, tiles, 0, y + 1);
                    }
                    else {
                        numMosaics += GetUniqueMosaicsHelper(mosaic, tiles, x + 1, y);
                    }

                    RemoveTile(mosaic, tile, x, y);
#if DEBUG
                    Console.WriteLine($"Removed tile: {tile.Width}x{tile.Height} at {y},{x}");
#endif
                }
                else {
#if DEBUG
                    Console.WriteLine($"Cannot place tile: {tile.Width}x{tile.Height} at {y},{x}");
#endif
                }
            }
            else {
#if DEBUG
                Console.WriteLine($"No space for tile: {tile.Width}x{tile.Height} at {y},{x}");
#endif
            }
        }

        return numMosaics;
    }

    static bool IsComplete(MosaicField mosaic) {
        return mosaic.RemainingArea == 0;
        /*
        var field = mosaic.Field;
        for (int i = 0; i < field.Length; i++) {
            for (int j = 0; j < field[0].Length; j++) {
                if (!field[i][j]) {
                    return false;
                }
            }
        }

        return true;
        */
    }

    static bool HasSpaceForTile(MosaicField mosaic, Tile tile, int x, int y) {
        return !(x + tile.Width > mosaic.Width || y + tile.Height > mosaic.Height);
    }

    static bool CanPlaceTile(MosaicField mosaic, Tile tile, int x, int y) {
        var field = mosaic.Field;
        for (int i = 0; i < tile.Height; i++) {
            for (int j = 0; j < tile.Width; j++) {
                // already occupied
                if (field[y + i][x + j]) {
                    return false;
                }
            }
        }

        return true;
    }

    static void RemoveTile(MosaicField mosaic, Tile tile, int x, int y) {
        var field = mosaic.Field;
        mosaic.RemainingArea += tile.Area;
        for (int i = 0; i < tile.Height; i++) {
            for (int j = 0; j < tile.Width; j++) {
                field[y + i][x + j] = false;
            }
        }
    }

    static void PlaceTile(MosaicField mosaic, Tile tile, int x, int y) {
        var field = mosaic.Field;
        mosaic.RemainingArea -= tile.Area;
        for (int i = 0; i < tile.Height; i++) {
            for (int j = 0; j < tile.Width; j++) {
                field[y + i][x + j] = true;
            }
        }
    }

    static List<MosaicField> GetMosaicFields(int area) {
        List<MosaicField> mosaicFields = new List<MosaicField>();
        var square = Math.Sqrt(area);
        // we only want up to the square dimension
        for (int i = 1; i <= square; i++) {
            if (area % i == 0) {
                var divisor = i;
                var quotient = area / divisor;
                mosaicFields.Add(new MosaicField(quotient, divisor));
            }
        }

        return mosaicFields;
    }


    class Tile {
        public int Width;
        public int Height;
        public int Area => Width * Height;

        public Tile(int width, int height) {
            Width = width;
            Height = height;
        }
    }

    class MosaicField {
        public int Width;
        public int Height;
        public bool[][] Field;
        public int Area;
        public int RemainingArea;

        public MosaicField(int width, int height) {
            Width = width;
            Height = height;
            Area = Width * Height;
            RemainingArea = Area;
            Field = new bool[height][];
            for (int i = 0; i < height; i++) {
                Field[i] = new bool[width];
            }
        }
    }
}