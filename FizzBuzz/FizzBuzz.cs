//code by george.rowlands@students.fhnw.ch

using System.Diagnostics;
using System.Globalization;

class FizzBuzz {
    static readonly IEnumerator<string> inp = File.ReadLines("fizzbuzz.in").SelectMany(line => line.Split(' '))
        .GetEnumerator();

    static string Next() {
        if (!inp.MoveNext()) throw new Exception();
        return inp.Current;
    }

    static void Main() {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        var before = System.Diagnostics.Process.GetCurrentProcess().VirtualMemorySize64;
        Stopwatch stopwatch = new Stopwatch();

        stopwatch.Start();

        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        using var outp = new StreamWriter("fizzbuzz.out");

        var start = int.Parse(Next());
        var end = int.Parse(Next());

        for (int i = start; i <= end; i++) {
            bool divBy3 = i % 3 == 0;
            bool divBy5 = i % 5 == 0;

            if (divBy3 && divBy5) {
                outp.WriteLine("FizzBuzz");
            }
            else if (divBy3) {
                outp.WriteLine("Fizz");
            }
            else if (divBy5) {
                outp.WriteLine("Buzz");
            }
            else {
                outp.WriteLine(i);
            }
        }

        stopwatch.Stop();
        var after = System.Diagnostics.Process.GetCurrentProcess().VirtualMemorySize64;
        Console.WriteLine($"Elapsed Time is {stopwatch.ElapsedMilliseconds} ms");
        Console.WriteLine(
            $"Memory used is {(after - before)} Bytes, {(after - before) / 1024} KB, {(after - before) / 1024 / 1024} MB");
    }
}