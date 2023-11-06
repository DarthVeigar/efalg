using System.Globalization;
using Gurobi;
using SkiaSharp;

namespace Gerrymandering;

class Gerrymandering {
    static readonly IEnumerator<string> blueInput = File.ReadLines("democrats.txt").SelectMany(line => line.Split(' '))
        .GetEnumerator();
    
    static readonly IEnumerator<string> redInput = File.ReadLines("republicans.txt").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next(IEnumerator<string> inp) {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        
        using var env = new GRBEnv();
        using var model = new GRBModel(env);
        
        // ! read input
        var mapX = int.Parse(Next(blueInput));
        var mapY = int.Parse(Next(blueInput));
        
        Console.WriteLine($"Map: {mapX}x{mapY}");
        
        var blueVotes = new int[mapY, mapX];

        for (int y = 0; y < mapY; y++) {
            for (int x = 0; x < mapX; x++) {
                blueVotes[y, x] = int.Parse(Next(blueInput));
            }
        }
        
        // skip map dimensions
        Next(redInput);
        Next(redInput);
        
        var redVotes = new int[mapY, mapX];
        
        for (int y = 0; y < mapY; y++) {
            for (int x = 0; x < mapX; x++) {
                redVotes[y, x] = int.Parse(Next(redInput));
            }
        }
        
        // red votes minus blue votes, so the difference in favor of red
        var redDiff = new int[mapY, mapX];
        
        for (int y = 0; y < mapY; y++) {
            for (int x = 0; x < mapX; x++) {
                redDiff[y, x] = redVotes[y, x] - blueVotes[y, x];
            }
        }
        
        ExportMapImage(redDiff, true);
    }
    
    static void ExportMapImage(int[,] votes, bool inFavorOfRed) {
        var width = votes.GetLength(1);
        var height = votes.GetLength(0);
        var cellSize = 10;
        
        var bitmap = new SKBitmap(width*cellSize, height*cellSize);
        var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Black);

        var paint = new SKPaint() {
            Color = SKColors.LawnGreen,
            StrokeWidth = 1
        };
        
        for (int y = 0; y < height; y++) {
            for (int x = 0; x < width; x++) {

                var value = votes[y, x];
                if (inFavorOfRed) value = -value;
                
                var color = SKColors.Black;
                if (value > 0) color = SKColors.Red;
                if (value < 0) color = SKColors.Blue;
                paint.Color = color;
                
                canvas.DrawRect(x*cellSize, y*cellSize, cellSize, cellSize, paint);
            }
        }

        var fs = new SKFileWStream("map.png");
        bitmap.Encode(fs, SKEncodedImageFormat.Png, 100);
        
    }

    static void ExportMap(int[,] votes) {
        for (int y = 0; y < votes.GetLength(0); y++) {
            for (int x = 0; x < votes.GetLength(1); x++) {
                Console.Write($"{votes[y, x]} ");
            }
            Console.WriteLine();
        }
    }
}