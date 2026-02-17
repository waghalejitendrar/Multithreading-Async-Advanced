using System;
using System.Threading;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Demonstrates race conditions and multiple ways to fix them.
    /// Race condition: Multiple threads access shared data without synchronization,
    /// leading to unpredictable results.
    /// </summary>
    class RaceConditionExample
    {
        private static int _unsafeCounter = 0;
        private static int _lockedCounter = 0;
        private static int _interlockedCounter = 0;
        private static readonly object _lock = new object();

        static void Main(string[] args)
        {
            Console.WriteLine("=== Race Condition Example ===\n");

            int numTasks = 10;
            int incrementsPerTask = 100_000;
            int expected = numTasks * incrementsPerTask;

            // ---- RACE CONDITION (BROKEN) ----
            Console.WriteLine("--- 1. RACE CONDITION (No Synchronization) ---");
            _unsafeCounter = 0;
            Task[] unsafeTasks = new Task[numTasks];
            for (int i = 0; i < numTasks; i++)
            {
                unsafeTasks[i] = Task.Run(() =>
                {
                    for (int j = 0; j < incrementsPerTask; j++)
                        _unsafeCounter++; // NOT atomic! Read-Modify-Write race
                });
            }
            Task.WaitAll(unsafeTasks);
            Console.WriteLine($"  Expected: {expected:N0}");
            Console.WriteLine($"  Actual:   {_unsafeCounter:N0}");
            Console.WriteLine($"  Lost:     {expected - _unsafeCounter:N0} increments! (BUG)\n");

            // ---- FIX 1: lock ----
            Console.WriteLine("--- 2. FIX with lock ---");
            _lockedCounter = 0;
            Task[] lockTasks = new Task[numTasks];
            for (int i = 0; i < numTasks; i++)
            {
                lockTasks[i] = Task.Run(() =>
                {
                    for (int j = 0; j < incrementsPerTask; j++)
                    {
                        lock (_lock)
                        {
                            _lockedCounter++;
                        }
                    }
                });
            }
            Task.WaitAll(lockTasks);
            Console.WriteLine($"  Expected: {expected:N0}");
            Console.WriteLine($"  Actual:   {_lockedCounter:N0}");
            Console.WriteLine($"  Correct:  {_lockedCounter == expected}\n");

            // ---- FIX 2: Interlocked ----
            Console.WriteLine("--- 3. FIX with Interlocked (Best for simple operations) ---");
            _interlockedCounter = 0;
            Task[] interlockedTasks = new Task[numTasks];
            for (int i = 0; i < numTasks; i++)
            {
                interlockedTasks[i] = Task.Run(() =>
                {
                    for (int j = 0; j < incrementsPerTask; j++)
                        Interlocked.Increment(ref _interlockedCounter); // Atomic!
                });
            }
            Task.WaitAll(interlockedTasks);
            Console.WriteLine($"  Expected: {expected:N0}");
            Console.WriteLine($"  Actual:   {_interlockedCounter:N0}");
            Console.WriteLine($"  Correct:  {_interlockedCounter == expected}\n");

            // ---- FIX 3: SemaphoreSlim ----
            Console.WriteLine("--- 4. FIX with SemaphoreSlim ---");
            RunSemaphoreFix(numTasks, incrementsPerTask, expected);

            // ---- FIX 4: ReaderWriterLockSlim ----
            Console.WriteLine("\n--- 5. FIX with ReaderWriterLockSlim ---");
            RunReaderWriterLockDemo();

            // ---- RACE CONDITION IN BANK ACCOUNT ----
            Console.WriteLine("\n--- 6. Real-World Example: Bank Account Race ---");
            BankAccountRaceDemo();
        }

        static void RunSemaphoreFix(int numTasks, int incrementsPerTask, int expected)
        {
            int counter = 0;
            using var semaphore = new SemaphoreSlim(1, 1); // Binary semaphore = mutex

            Task[] tasks = new Task[numTasks];
            for (int i = 0; i < numTasks; i++)
            {
                tasks[i] = Task.Run(() =>
                {
                    for (int j = 0; j < incrementsPerTask; j++)
                    {
                        semaphore.Wait();
                        try { counter++; }
                        finally { semaphore.Release(); }
                    }
                });
            }
            Task.WaitAll(tasks);
            Console.WriteLine($"  Expected: {expected:N0}");
            Console.WriteLine($"  Actual:   {counter:N0}");
            Console.WriteLine($"  Correct:  {counter == expected}");
        }

        static void RunReaderWriterLockDemo()
        {
            var rwLock = new ReaderWriterLockSlim();
            int sharedData = 0;

            // Multiple readers can read simultaneously
            Task[] readers = new Task[3];
            for (int i = 0; i < 3; i++)
            {
                int readerId = i + 1;
                readers[i] = Task.Run(() =>
                {
                    for (int j = 0; j < 3; j++)
                    {
                        rwLock.EnterReadLock();
                        try
                        {
                            Console.WriteLine($"  [Reader {readerId}] Read value: {sharedData}");
                            Thread.Sleep(50);
                        }
                        finally { rwLock.ExitReadLock(); }
                    }
                });
            }

            // Only one writer at a time, blocks all readers
            Task writer = Task.Run(() =>
            {
                for (int j = 1; j <= 3; j++)
                {
                    rwLock.EnterWriteLock();
                    try
                    {
                        sharedData = j * 10;
                        Console.WriteLine($"  [Writer] Wrote value: {sharedData}");
                        Thread.Sleep(100);
                    }
                    finally { rwLock.ExitWriteLock(); }
                }
            });

            Task.WaitAll(readers.Append(writer).ToArray());
            rwLock.Dispose();
        }

        static void BankAccountRaceDemo()
        {
            decimal balance = 1000m;
            object balanceLock = new object();

            Console.WriteLine($"  Initial balance: ${balance}");

            // Unsafe transfers (race condition)
            decimal unsafeBalance = 1000m;
            Task[] unsafeTasks = new Task[100];
            for (int i = 0; i < 100; i++)
            {
                unsafeTasks[i] = Task.Run(() =>
                {
                    // Withdraw 10 and deposit 10 — balance should stay 1000
                    decimal temp = unsafeBalance;
                    Thread.SpinWait(100); // Amplify race window
                    unsafeBalance = temp - 10;

                    temp = unsafeBalance;
                    Thread.SpinWait(100);
                    unsafeBalance = temp + 10;
                });
            }
            Task.WaitAll(unsafeTasks);
            Console.WriteLine($"  [Unsafe] Final balance: ${unsafeBalance} (expected $1,000)");

            // Safe transfers (with lock)
            decimal safeBalance = 1000m;
            Task[] safeTasks = new Task[100];
            for (int i = 0; i < 100; i++)
            {
                safeTasks[i] = Task.Run(() =>
                {
                    lock (balanceLock)
                    {
                        safeBalance -= 10;
                        safeBalance += 10;
                    }
                });
            }
            Task.WaitAll(safeTasks);
            Console.WriteLine($"  [Safe]   Final balance: ${safeBalance} (expected $1,000)");
        }
    }
}
