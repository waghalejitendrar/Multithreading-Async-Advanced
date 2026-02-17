using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Demonstrates Parallel.For, Parallel.ForEach, and Parallel.Invoke for data parallelism.
    /// </summary>
    class ParallelForExample
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Parallel.For / ForEach / Invoke Examples ===\n");

            // 1. Parallel.For - process array elements in parallel
            Console.WriteLine("--- Parallel.For ---");
            int[] numbers = new int[10];
            Parallel.For(0, 10, i =>
            {
                numbers[i] = i * i;
                Console.WriteLine($"  i={i}, i²={numbers[i]}, Thread: {Thread.CurrentThread.ManagedThreadId}");
            });
            Console.WriteLine($"  Results: [{string.Join(", ", numbers)}]\n");

            // 2. Parallel.ForEach - process a collection in parallel
            Console.WriteLine("--- Parallel.ForEach ---");
            string[] cities = { "New York", "London", "Tokyo", "Paris", "Mumbai", "Sydney" };
            Parallel.ForEach(cities, city =>
            {
                // Simulate fetching weather data
                Thread.Sleep(500);
                Console.WriteLine($"  Weather for {city}: {new Random().Next(15, 35)}°C (Thread: {Thread.CurrentThread.ManagedThreadId})");
            });

            // 3. Parallel.For with ParallelOptions (max degree of parallelism)
            Console.WriteLine("\n--- Parallel.For with MaxDegreeOfParallelism = 2 ---");
            var options = new ParallelOptions { MaxDegreeOfParallelism = 2 };
            Parallel.For(0, 6, options, i =>
            {
                Console.WriteLine($"  Task {i} on Thread {Thread.CurrentThread.ManagedThreadId}");
                Thread.Sleep(300);
            });

            // 4. Parallel.Invoke - run multiple actions in parallel
            Console.WriteLine("\n--- Parallel.Invoke ---");
            Parallel.Invoke(
                () => { Thread.Sleep(1000); Console.WriteLine($"  Action 1 done (Thread {Thread.CurrentThread.ManagedThreadId})"); },
                () => { Thread.Sleep(800);  Console.WriteLine($"  Action 2 done (Thread {Thread.CurrentThread.ManagedThreadId})"); },
                () => { Thread.Sleep(600);  Console.WriteLine($"  Action 3 done (Thread {Thread.CurrentThread.ManagedThreadId})"); }
            );

            // 5. Parallel.For with thread-local state for aggregation
            Console.WriteLine("\n--- Parallel.For with Thread-Local State (Sum 1 to 1000) ---");
            long totalSum = 0;
            Parallel.For(1, 1001,
                () => 0L,                              // localInit: each thread starts with 0
                (i, state, localSum) => localSum + i,  // body: add to local sum
                localSum =>                            // localFinally: merge local sum into total
                {
                    Interlocked.Add(ref totalSum, localSum);
                }
            );
            Console.WriteLine($"  Parallel Sum = {totalSum}");
            Console.WriteLine($"  Expected     = {Enumerable.Range(1, 1000).Sum()}");

            // 6. Performance comparison: Sequential vs Parallel
            Console.WriteLine("\n--- Performance: Sequential vs Parallel ---");
            int count = 20;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < count; i++) HeavyWork(i);
            sw.Stop();
            Console.WriteLine($"  Sequential: {sw.ElapsedMilliseconds}ms");

            sw.Restart();
            Parallel.For(0, count, i => HeavyWork(i));
            sw.Stop();
            Console.WriteLine($"  Parallel:   {sw.ElapsedMilliseconds}ms");
        }

        static void HeavyWork(int n)
        {
            // Simulate CPU-bound work
            double result = 0;
            for (int i = 0; i < 1_000_000; i++)
                result += Math.Sqrt(i + n);
        }
    }
}
