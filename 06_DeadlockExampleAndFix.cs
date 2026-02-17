using System;
using System.Threading;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Demonstrates a classic deadlock scenario and how to fix it.
    /// Deadlock: Two threads each hold one lock and wait for the other.
    /// Fix: Always acquire locks in the same order.
    /// </summary>
    class DeadlockExampleAndFix
    {
        private static readonly object LockA = new object();
        private static readonly object LockB = new object();

        static void Main(string[] args)
        {
            Console.WriteLine("=== Deadlock Example & Fix ===\n");

            // Uncomment to see deadlock (WARNING: program will hang!)
            // RunDeadlock();

            // Fixed version - consistent lock ordering
            RunFixed();
        }

        // ============================================
        //  DEADLOCK SCENARIO (DO NOT RUN IN PRODUCTION)
        // ============================================
        static void RunDeadlock()
        {
            Console.WriteLine("--- DEADLOCK SCENARIO (will hang!) ---");

            Task t1 = Task.Run(() =>
            {
                lock (LockA)
                {
                    Console.WriteLine("[Thread 1] Acquired LockA, waiting for LockB...");
                    Thread.Sleep(100); // Ensure Thread 2 grabs LockB
                    lock (LockB)       // <-- BLOCKED! Thread 2 holds LockB
                    {
                        Console.WriteLine("[Thread 1] Acquired both locks");
                    }
                }
            });

            Task t2 = Task.Run(() =>
            {
                lock (LockB)
                {
                    Console.WriteLine("[Thread 2] Acquired LockB, waiting for LockA...");
                    Thread.Sleep(100); // Ensure Thread 1 grabs LockA
                    lock (LockA)       // <-- BLOCKED! Thread 1 holds LockA
                    {
                        Console.WriteLine("[Thread 2] Acquired both locks");
                    }
                }
            });

            // This will never complete due to deadlock
            if (!Task.WaitAll(new[] { t1, t2 }, TimeSpan.FromSeconds(5)))
            {
                Console.WriteLine("\n  *** DEADLOCK DETECTED! Tasks did not complete in 5 seconds. ***");
                Console.WriteLine("  Thread 1 holds LockA, waits for LockB");
                Console.WriteLine("  Thread 2 holds LockB, waits for LockA");
                Console.WriteLine("  Neither can proceed → DEADLOCK!\n");
            }
        }

        // ============================================
        //  FIX 1: Consistent Lock Ordering
        // ============================================
        static void RunFixed()
        {
            Console.WriteLine("--- FIX 1: Consistent Lock Ordering ---");

            Task t1 = Task.Run(() =>
            {
                lock (LockA)           // Always acquire LockA first
                {
                    Console.WriteLine("[Thread 1] Acquired LockA");
                    Thread.Sleep(100);
                    lock (LockB)       // Then LockB
                    {
                        Console.WriteLine("[Thread 1] Acquired LockB → Done!");
                    }
                }
            });

            Task t2 = Task.Run(() =>
            {
                lock (LockA)           // Same order: LockA first
                {
                    Console.WriteLine("[Thread 2] Acquired LockA");
                    Thread.Sleep(100);
                    lock (LockB)       // Then LockB
                    {
                        Console.WriteLine("[Thread 2] Acquired LockB → Done!");
                    }
                }
            });

            Task.WaitAll(t1, t2);
            Console.WriteLine("  Both threads completed successfully!\n");

            // ============================================
            //  FIX 2: Monitor.TryEnter with Timeout
            // ============================================
            Console.WriteLine("--- FIX 2: Monitor.TryEnter with Timeout ---");

            object res1 = new object(), res2 = new object();

            Task t3 = Task.Run(() => TryAcquireBothLocks("Thread 3", res1, res2));
            Task t4 = Task.Run(() => TryAcquireBothLocks("Thread 4", res2, res1));

            Task.WaitAll(t3, t4);
            Console.WriteLine("  Timeout-based approach completed!\n");

            // ============================================
            //  FIX 3: Using SemaphoreSlim
            // ============================================
            Console.WriteLine("--- FIX 3: Using SemaphoreSlim ---");
            RunSemaphoreFix().Wait();
        }

        static void TryAcquireBothLocks(string name, object first, object second)
        {
            bool firstLocked = false, secondLocked = false;
            int retries = 3;

            while (retries-- > 0)
            {
                try
                {
                    firstLocked = Monitor.TryEnter(first, TimeSpan.FromMilliseconds(500));
                    if (!firstLocked)
                    {
                        Console.WriteLine($"  [{name}] Could not get first lock, retrying...");
                        continue;
                    }

                    secondLocked = Monitor.TryEnter(second, TimeSpan.FromMilliseconds(500));
                    if (!secondLocked)
                    {
                        Console.WriteLine($"  [{name}] Could not get second lock, backing off...");
                        Monitor.Exit(first);
                        firstLocked = false;
                        Thread.Sleep(new Random().Next(50, 200)); // Random backoff
                        continue;
                    }

                    Console.WriteLine($"  [{name}] Acquired both locks → Done!");
                    return;
                }
                finally
                {
                    if (secondLocked) Monitor.Exit(second);
                    if (firstLocked) Monitor.Exit(first);
                }
            }

            Console.WriteLine($"  [{name}] Failed after retries (no deadlock though!)");
        }

        static async Task RunSemaphoreFix()
        {
            SemaphoreSlim sem1 = new SemaphoreSlim(1, 1);
            SemaphoreSlim sem2 = new SemaphoreSlim(1, 1);

            // Both threads acquire in the same order
            Task t1 = Task.Run(async () =>
            {
                await sem1.WaitAsync();
                try
                {
                    await sem2.WaitAsync();
                    try
                    {
                        Console.WriteLine("  [Sem Thread 1] Acquired both semaphores → Done!");
                    }
                    finally { sem2.Release(); }
                }
                finally { sem1.Release(); }
            });

            Task t2 = Task.Run(async () =>
            {
                await sem1.WaitAsync();
                try
                {
                    await sem2.WaitAsync();
                    try
                    {
                        Console.WriteLine("  [Sem Thread 2] Acquired both semaphores → Done!");
                    }
                    finally { sem2.Release(); }
                }
                finally { sem1.Release(); }
            });

            await Task.WhenAll(t1, t2);
            Console.WriteLine("  SemaphoreSlim approach completed!");
        }
    }
}
