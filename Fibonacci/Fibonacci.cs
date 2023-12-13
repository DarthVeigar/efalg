using System.Diagnostics;

namespace Fibonacci;

class Fibonacci {
    static void Main() {
        var n = 50;
        var memo = new int[n + 1];
        // the base cases
        memo[0] = 0;
        memo[1] = 1;
        // init rest with -1
        for (int i = 2; i < memo.Length; i++) {
            memo[i] = -1;
        }

        Console.WriteLine("Fibonacci");
        Console.WriteLine("---------");
        var sw = new Stopwatch();
        for (int i = 0; i <= n; i++) {
            Console.WriteLine(i + ":");
            sw.Start();
            var recursive = fibRecursive(i);
            sw.Stop();
            var recursiveTime = sw.ElapsedMilliseconds;
            Console.WriteLine($"fibRecursive({i}) = {recursive} after {recursiveTime} ms");
            sw.Reset();
            sw.Start();
            var memoized = fibMemo(i, memo);
            sw.Stop();
            var memoizedTime = sw.ElapsedMilliseconds;
            Console.WriteLine($"fibMemo({i}, memo) = {memoized} after {memoizedTime} ms");
            sw.Reset();
            sw.Start();
            var table = fibTable(i);
            sw.Stop();
            var tableTime = sw.ElapsedMilliseconds;
            Console.WriteLine($"fibTable({i}) = {table} after {tableTime} ms");
        }
    }

    static int fibRecursive(int n) {
        if (n < 0) throw new System.ArgumentException("n must be >= 0");
        if (n <= 1) return n;
        return fibRecursive(n - 1) + fibRecursive(n - 2);
    }

    static int fibMemo(int n, int[] memo) {
        if (n < 0) throw new System.ArgumentException("n must be >= 0");
        if (memo.Length <= n) throw new System.ArgumentException("memo must be at least n + 1");
        if (memo[n] != -1) return memo[n];

        memo[n] = fibMemo(n - 1, memo) + fibMemo(n - 2, memo);
        return memo[n];
    }

    static int fibTable(int n) {
        if (n < 0) throw new System.ArgumentException("n must be >= 0");
        if (n <= 1) return n;

        int[] table = new int[n + 1];
        table[0] = 0;
        table[1] = 1;
        // Can be seen as calculating the memo first and then just returning the result
        for (int i = 2; i <= n; i++) {
            table[i] = table[i - 1] + table[i - 2];
        }

        return table[n];
    }
}