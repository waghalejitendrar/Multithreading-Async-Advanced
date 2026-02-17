using System;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Demonstrates async/await for non-blocking asynchronous programming.
    /// </summary>
    class AsyncAwaitExample
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Async & Await Example ===\n");

            // 1. Basic async call
            Console.WriteLine("[Main] Calling async method...");
            string greeting = await GetGreetingAsync("World");
            Console.WriteLine($"[Main] Received: {greeting}\n");

            // 2. Running multiple async operations concurrently
            Console.WriteLine("[Main] Starting concurrent downloads...");
            Task<string> download1 = DownloadDataAsync("API-1", 2000);
            Task<string> download2 = DownloadDataAsync("API-2", 1000);
            Task<string> download3 = DownloadDataAsync("API-3", 1500);

            // Await all concurrently - total time ~2s, NOT 4.5s
            string[] results = await Task.WhenAll(download1, download2, download3);
            foreach (var result in results)
                Console.WriteLine($"  {result}");

            // 3. WhenAny - first to complete wins
            Console.WriteLine("\n[Main] Racing two tasks with WhenAny...");
            Task<string> fast = SimulateWorkAsync("Fast", 500);
            Task<string> slow = SimulateWorkAsync("Slow", 2000);

            Task<string> winner = await Task.WhenAny(fast, slow);
            Console.WriteLine($"  Winner: {winner.Result}");

            // 4. Async with exception handling
            Console.WriteLine("\n[Main] Demonstrating async exception handling...");
            try
            {
                await FaultyOperationAsync();
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"  Caught exception: {ex.Message}");
            }

            // 5. Sequential vs Concurrent comparison
            Console.WriteLine("\n[Main] Sequential vs Concurrent execution...");

            var sw = System.Diagnostics.Stopwatch.StartNew();
            await Task.Delay(500);
            await Task.Delay(500);
            sw.Stop();
            Console.WriteLine($"  Sequential (2 x 500ms): {sw.ElapsedMilliseconds}ms");

            sw.Restart();
            await Task.WhenAll(Task.Delay(500), Task.Delay(500));
            sw.Stop();
            Console.WriteLine($"  Concurrent  (2 x 500ms): {sw.ElapsedMilliseconds}ms");

            Console.WriteLine("\n[Main] All async operations completed.");
        }

        static async Task<string> GetGreetingAsync(string name)
        {
            await Task.Delay(1000); // Simulate async I/O
            return $"Hello, {name}! (from async method)";
        }

        static async Task<string> DownloadDataAsync(string source, int delayMs)
        {
            Console.WriteLine($"  [{source}] Starting download...");
            await Task.Delay(delayMs); // Simulate network call
            return $"[{source}] Completed in {delayMs}ms";
        }

        static async Task<string> SimulateWorkAsync(string name, int delayMs)
        {
            await Task.Delay(delayMs);
            return $"{name} finished in {delayMs}ms";
        }

        static async Task FaultyOperationAsync()
        {
            await Task.Delay(300);
            throw new InvalidOperationException("Something went wrong in async operation!");
        }
    }
}
