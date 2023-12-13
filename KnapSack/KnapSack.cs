using System.Diagnostics;

namespace KnapSack;

class KnapSack {
    public class Item {
        public int Weight { get; set; }
        public int Value { get; set; }
    }

    public static Item[] items = new Item[] {
        new Item { Weight = 1, Value = 1 },
        new Item { Weight = 1, Value = 2 },
        new Item { Weight = 2, Value = 2 },
        new Item { Weight = 4, Value = 10 },
        new Item { Weight = 12, Value = 4 },
    };

    static void Main(string[] args) {
        var n = 20;
        var memo = new int[n+1];
        memo[0] = 0;
        for (int i = 1; i < memo.Length; i++) {
            memo[i] = -1;
        }
        Console.WriteLine("KnapSack");
        Console.WriteLine("--------");
        var sw = new Stopwatch();
        sw.Start();
        var maxValue = MaxValueOfContainer(n);
        sw.Stop();
        var time = sw.ElapsedMilliseconds;
        Console.WriteLine($"MaxValueOfContainer({n}) = {maxValue} after {time} ms");
        sw.Restart(); 
        var maxValueMemo = MaxValueOfContainerMemo(n, memo);
        sw.Stop();
        var memoTime = sw.ElapsedMilliseconds;
        Console.WriteLine($"MaxValueOfContainerMemo({n}, memo) = {maxValueMemo} after {memoTime} ms");
        sw.Restart();
        var maxValueTable = MaxValueOfContainerTable(n);
        sw.Stop();
        var tableTime = sw.ElapsedMilliseconds;
        Console.WriteLine($"MaxValueOfContainerTable({n}) = {maxValueTable} after {tableTime} ms");
    }

    static int MaxValueOfContainer(int capacity) {
        var maxValue = 0;
        // if no items fit in the container we will return 0
        foreach (var i in items) {
            if (capacity >= i.Weight) {
                var valueWithItem = i.Value + MaxValueOfContainer(capacity - i.Weight);
                if (valueWithItem > maxValue) maxValue = valueWithItem;
            }
        }

        return maxValue;
    }

    static int MaxValueOfContainerMemo(int capacity, int[] memo) {
        if (memo[capacity] != -1) return memo[capacity];

        foreach (var i in items) {
            if (capacity >= i.Weight) {
                var valueWithItem = i.Value + MaxValueOfContainerMemo(capacity - i.Weight, memo);
                if (valueWithItem > memo[capacity]) {
                    memo[capacity] = valueWithItem;
                }
            }
        }

        return memo[capacity];
    }
    
    static int MaxValueOfContainerTable(int capacity) {
        var table = new int[capacity + 1];
        table[0] = 0;
        for (int i = 1; i < table.Length; i++) {
            foreach (var item in items) {
                if (i >= item.Weight) {
                    var valueWithItem = item.Value + table[i - item.Weight];
                    if (valueWithItem > table[i]) {
                        table[i] = valueWithItem;
                    }
                }
            }
        }
        return table[capacity];
    }
}