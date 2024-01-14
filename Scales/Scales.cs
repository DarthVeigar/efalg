using System.Globalization;

class Scales {
    static readonly IEnumerator<string> inp = File.ReadLines("scales.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    static List<(int, int)> weights = new List<(int, int)>();
    static HashSet<int> achievedWeights = new HashSet<int>();

    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("scales.out");

        var numTypes = int.Parse(Next());
        var limit = int.Parse(Next());

        for (var i = 0; i < numTypes; i++) {
            var k = int.Parse(Next());
            var weight = int.Parse(Next());
            weights.Add((k, weight));
        }

        achievedWeights.Add(0);
        weights = weights.OrderBy(w => w.Item2).ToList();
        var added = new HashSet<int>();
        foreach (var (k, weight) in weights) {
            var prevWeights = achievedWeights;
            for (var j = 0; j < k; j++) {
                var currentWeight = weight * (j + 1);
                var contains = added.Contains(currentWeight);
                
                // the idea is that if I am adding the same number as before then I only need to add it to the weights that were just added
                var newWeights = new HashSet<int>();
                foreach (var achievedWeight in prevWeights) {
                    // the idea is that if ive already added 2x2 then I dont need to add 4 to some of the weights
                    if(contains && achievedWeight <= currentWeight) continue;
                    var diff = achievedWeight + weight;
                    newWeights.Add(diff);
                    diff = Math.Abs(achievedWeight - weight);
                    newWeights.Add(diff);
                }
                // the idea is that for example 0 might come again and again so I only need to process it once
                newWeights = newWeights.Except(achievedWeights).ToHashSet();
                achievedWeights.UnionWith(newWeights);
                prevWeights = newWeights;
            }
        }

#if DEBUG
        Console.WriteLine("Result:");
#endif
        achievedWeights.Remove(0);
        var count = 0;
        // maybe use binary search
        foreach (var achievedWeight in achievedWeights) {
            if (achievedWeight <= limit) {
                count++;
            }
        }
#if DEBUG
        Console.WriteLine(count);
#endif
        outp.Write(count);
    }
}