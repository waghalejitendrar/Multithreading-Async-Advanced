using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Demonstrates CancellationToken for cooperative task cancellation.
    /// </summary>
    class CancellationTokenExample
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== CancellationToken Usage ===\n");

            // 1. Basic cancellation
            Console.WriteLine("--- 1. Basic CancellationToken ---");
            await BasicCancellation();

            // 2. Cancel after timeout
            Console.WriteLine("\n--- 2. CancelAfter (Timeout) ---");
            await CancelAfterTimeout();

            // 3. Cancellation with Task.Run
            Console.WriteLine("\n--- 3. Cancellation with Task.Run ---");
            await CancelTaskRun();

            // 4. Linked cancellation tokens
            Console.WriteLine("\n--- 4. Linked CancellationTokens ---");
            await LinkedTokens();

            // 5. Cancellation callback
            Console.WriteLine("\n--- 5. Cancellation Callback (Register) ---");
            await CancellationCallback();

            // 6. Cancellation in Parallel.ForEach
            Console.WriteLine("\n--- 6. Cancellation in Parallel.ForEach ---");
            CancelParallelLoop();
        }

        // ============================================
        //  1. Basic Cancellation
        // ============================================
        static async Task BasicCancellation()
        {
            using var cts = new CancellationTokenSource();

            Task longTask = Task.Run(async () =>
            {
                for (int i = 1; i <= 20; i++)
                {
                    cts.Token.ThrowIfCancellationRequested(); // Check for cancellation
                    Console.WriteLine($"  Working... step {i}");
                    await Task.Delay(200, cts.Token);
                }
            }, cts.Token);

            await Task.Delay(1000); // Let it run for 1 second
            Console.WriteLine("  >> Requesting cancellation...");
            cts.Cancel();

            try
            {
                await longTask;
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("  Task was cancelled successfully!");
            }
        }

        // ============================================
        //  2. CancelAfter (auto-timeout)
        // ============================================
        static async Task CancelAfterTimeout()
        {
            using var cts = new CancellationTokenSource();
            cts.CancelAfter(TimeSpan.FromSeconds(1)); // Auto-cancel after 1s

            try
            {
                await SimulateLongOperation(cts.Token);
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("  Operation timed out and was cancelled!");
            }
        }

        static async Task SimulateLongOperation(CancellationToken token)
        {
            for (int i = 1; i <= 10; i++)
            {
                token.ThrowIfCancellationRequested();
                Console.WriteLine($"  Processing batch {i}/10...");
                await Task.Delay(300, token);
            }
        }

        // ============================================
        //  3. Cancellation with Task.Run
        // ============================================
        static async Task CancelTaskRun()
        {
            using var cts = new CancellationTokenSource();

            // Pass token to Task.Run so the task won't even start if already cancelled
            Task task = Task.Run(() =>
            {
                int count = 0;
                while (!cts.Token.IsCancellationRequested) // Polling approach
                {
                    count++;
                    Thread.SpinWait(1_000_000);
                }
                Console.WriteLine($"  Task stopped after {count} iterations (polling).");
            }, cts.Token);

            await Task.Delay(500);
            cts.Cancel();
            await task;
        }

        // ============================================
        //  4. Linked Tokens (cancel if ANY source cancels)
        // ============================================
        static async Task LinkedTokens()
        {
            using var userCts = new CancellationTokenSource();     // User cancellation
            using var timeoutCts = new CancellationTokenSource();  // Timeout cancellation

            // Linked token: cancelled if EITHER source cancels
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                userCts.Token, timeoutCts.Token);

            timeoutCts.CancelAfter(800); // Timeout after 800ms

            try
            {
                await Task.Run(async () =>
                {
                    for (int i = 1; i <= 10; i++)
                    {
                        linkedCts.Token.ThrowIfCancellationRequested();
                        Console.WriteLine($"  Step {i}...");
                        await Task.Delay(300, linkedCts.Token);
                    }
                }, linkedCts.Token);
            }
            catch (OperationCanceledException)
            {
                if (timeoutCts.IsCancellationRequested)
                    Console.WriteLine("  Cancelled due to TIMEOUT!");
                else if (userCts.IsCancellationRequested)
                    Console.WriteLine("  Cancelled by USER!");
            }
        }

        // ============================================
        //  5. Cancellation Callback
        // ============================================
        static async Task CancellationCallback()
        {
            using var cts = new CancellationTokenSource();

            // Register a callback that fires when cancelled
            cts.Token.Register(() =>
            {
                Console.WriteLine("  [Callback] Cleanup: releasing resources...");
                Console.WriteLine("  [Callback] Cleanup complete.");
            });

            Task task = Task.Run(async () =>
            {
                Console.WriteLine("  Task running...");
                await Task.Delay(5000, cts.Token);
            }, cts.Token);

            await Task.Delay(500);
            cts.Cancel(); // Triggers the registered callback

            try { await task; }
            catch (OperationCanceledException) { }
        }

        // ============================================
        //  6. Cancel Parallel.ForEach
        // ============================================
        static void CancelParallelLoop()
        {
            using var cts = new CancellationTokenSource();
            cts.CancelAfter(500);

            try
            {
                var options = new ParallelOptions
                {
                    CancellationToken = cts.Token,
                    MaxDegreeOfParallelism = 2
                };

                Parallel.ForEach(new int[] { 1, 2, 3, 4, 5, 6, 7, 8 }, options, item =>
                {
                    Console.WriteLine($"  Processing item {item}...");
                    Thread.Sleep(300);
                    options.CancellationToken.ThrowIfCancellationRequested();
                    Console.WriteLine($"  Item {item} done.");
                });
            }
            catch (OperationCanceledException)
            {
                Console.WriteLine("  Parallel loop was cancelled!");
            }
        }
    }
}
