using System;
using System.Threading;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Compares lock vs Monitor for thread synchronization.
    /// lock is syntactic sugar for Monitor.Enter/Exit with try-finally.
    /// Monitor additionally provides Wait/Pulse for signaling.
    /// </summary>
    class LockVsMonitor
    {
        private static readonly object _lockObj = new object();
        private static int _counter = 0;

        static void Main(string[] args)
        {
            Console.WriteLine("=== Lock vs Monitor Example ===\n");

            // ---- USING LOCK ----
            Console.WriteLine("--- Using lock (syntactic sugar for Monitor) ---");
            _counter = 0;
            Task[] lockTasks = new Task[5];
            for (int i = 0; i < 5; i++)
            {
                int id = i + 1;
                lockTasks[i] = Task.Run(() => IncrementWithLock(id));
            }
            Task.WaitAll(lockTasks);
            Console.WriteLine($"  Final counter (lock): {_counter}\n");

            // ---- USING MONITOR ----
            Console.WriteLine("--- Using Monitor.Enter / Monitor.Exit ---");
            _counter = 0;
            Task[] monitorTasks = new Task[5];
            for (int i = 0; i < 5; i++)
            {
                int id = i + 1;
                monitorTasks[i] = Task.Run(() => IncrementWithMonitor(id));
            }
            Task.WaitAll(monitorTasks);
            Console.WriteLine($"  Final counter (Monitor): {_counter}\n");

            // ---- MONITOR.TRYTENTER WITH TIMEOUT ----
            Console.WriteLine("--- Monitor.TryEnter with Timeout ---");
            DemoTryEnter();

            // ---- MONITOR WAIT/PULSE (signaling) ----
            Console.WriteLine("\n--- Monitor.Wait / Pulse (Producer-Consumer signaling) ---");
            DemoWaitPulse();

            // ---- KEY DIFFERENCES ----
            Console.WriteLine("\n=== Key Differences ===");
            Console.WriteLine("| Feature          | lock                     | Monitor                     |");
            Console.WriteLine("|------------------|--------------------------|-----------------------------|");
            Console.WriteLine("| Syntax           | Simple block             | Manual Enter/Exit           |");
            Console.WriteLine("| Try-Finally      | Automatic                | Must write manually         |");
            Console.WriteLine("| Timeout          | Not supported            | TryEnter(obj, timeout)      |");
            Console.WriteLine("| Signaling        | Not supported            | Wait() / Pulse() / PulseAll |");
            Console.WriteLine("| Under the hood   | Uses Monitor internally  | The actual primitive         |");
        }

        static void IncrementWithLock(int taskId)
        {
            for (int i = 0; i < 1000; i++)
            {
                lock (_lockObj) // Compiler converts this to Monitor.Enter/Exit
                {
                    _counter++;
                }
            }
            Console.WriteLine($"  Task {taskId} finished (lock)");
        }

        static void IncrementWithMonitor(int taskId)
        {
            for (int i = 0; i < 1000; i++)
            {
                bool lockTaken = false;
                try
                {
                    Monitor.Enter(_lockObj, ref lockTaken);
                    _counter++;
                }
                finally
                {
                    if (lockTaken) Monitor.Exit(_lockObj);
                }
            }
            Console.WriteLine($"  Task {taskId} finished (Monitor)");
        }

        static void DemoTryEnter()
        {
            object resource = new object();

            // Thread 1 holds the lock for 2 seconds
            Task holder = Task.Run(() =>
            {
                lock (resource)
                {
                    Console.WriteLine("  [Holder] Acquired lock, holding for 2s...");
                    Thread.Sleep(2000);
                    Console.WriteLine("  [Holder] Released lock");
                }
            });

            Thread.Sleep(100); // Ensure holder acquires first

            // Thread 2 tries to acquire with a 500ms timeout
            Task waiter = Task.Run(() =>
            {
                bool acquired = Monitor.TryEnter(resource, TimeSpan.FromMilliseconds(500));
                if (acquired)
                {
                    try { Console.WriteLine("  [Waiter] Got the lock!"); }
                    finally { Monitor.Exit(resource); }
                }
                else
                {
                    Console.WriteLine("  [Waiter] Timeout! Could not acquire lock in 500ms.");
                }
            });

            Task.WaitAll(holder, waiter);
        }

        static void DemoWaitPulse()
        {
            object signal = new object();
            bool dataReady = false;
            string? data = null;

            // Consumer: waits for signal
            Task consumer = Task.Run(() =>
            {
                lock (signal)
                {
                    while (!dataReady)
                    {
                        Console.WriteLine("  [Consumer] Waiting for data...");
                        Monitor.Wait(signal); // Releases lock and waits
                    }
                    Console.WriteLine($"  [Consumer] Received: {data}");
                }
            });

            Thread.Sleep(500); // Let consumer start waiting

            // Producer: produces data and signals
            Task producer = Task.Run(() =>
            {
                lock (signal)
                {
                    data = "Important Message!";
                    dataReady = true;
                    Console.WriteLine("  [Producer] Data produced, pulsing consumer...");
                    Monitor.Pulse(signal); // Wake up one waiting thread
                }
            });

            Task.WaitAll(consumer, producer);
        }
    }
}
