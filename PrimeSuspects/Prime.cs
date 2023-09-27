//code by george.rowlands@students.fhnw.ch

using System.Diagnostics;
using System.Globalization;

class Prime {
    static readonly IEnumerator<string> inp = File.ReadLines("prime.in").SelectMany(line => line.Split(' ')).GetEnumerator();
    static string Next() { if(!inp.MoveNext()) throw new Exception(); return inp.Current; }
    
    static void Main()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var before = System.Diagnostics.Process.GetCurrentProcess().VirtualMemorySize64;
        Stopwatch stopwatch = new Stopwatch();

        stopwatch.Start();

        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("prime.out");

        // will be in [2, 100'000] and lower < upper
        var lower = int.Parse(Next());
        var upper = int.Parse(Next());

        for (int i = lower; i <= upper; i++)
        {
            if (IsPrime(i))
            {
                outp.WriteLine(i);
            }
        }
        
        stopwatch.Stop();
        var after = System.Diagnostics.Process.GetCurrentProcess().VirtualMemorySize64;
        Console.WriteLine($"Elapsed Time is {stopwatch.ElapsedMilliseconds} ms");
        Console.WriteLine(
            $"Memory used is {(after - before)} Bytes, {(after - before) / 1024} KB, {(after - before) / 1024 / 1024} MB");
    }
    
    static bool IsPrime(int n)
    {
        if (n == 2 || n == 3)
            return true;

        if (n <= 1 || n % 2 == 0 || n % 3 == 0)
            return false;

        for (int i = 5; i * i <= n; i += 6)
        {
            if (n % i == 0 || n % (i + 2) == 0)
                return false;
        }

        return true;
    }
}