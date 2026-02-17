using System;
using System.Threading;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Demonstrates creating and using threads with the Thread class.
    /// </summary>
    class ThreadBasics
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Creating Threads using Thread Class ===\n");

            // 1. Thread with a named method
            Thread t1 = new Thread(PrintNumbers);
            t1.Name = "NumberThread";
            t1.Start();

            // 2. Thread with a lambda expression
            Thread t2 = new Thread(() =>
            {
                for (int i = 0; i < 5; i++)
                {
                    Console.WriteLine($"[Lambda Thread] Count: {i}");
                    Thread.Sleep(300);
                }
            });
            t2.Name = "LambdaThread";
            t2.Start();

            // 3. Thread with parameter (ParameterizedThreadStart)
            Thread t3 = new Thread(PrintMessage);
            t3.Start("Hello from parameterized thread!");

            // 4. Background thread vs Foreground thread
            Thread bgThread = new Thread(() =>
            {
                Console.WriteLine("[Background Thread] Started (will die with main thread)");
                Thread.Sleep(500);
                Console.WriteLine("[Background Thread] Finished");
            });
            bgThread.IsBackground = true;
            bgThread.Start();

            // 5. Thread priority
            Thread highPriority = new Thread(() =>
            {
                Console.WriteLine($"[High Priority] Running with priority: {Thread.CurrentThread.Priority}");
            });
            highPriority.Priority = ThreadPriority.Highest;
            highPriority.Start();

            // Wait for foreground threads to complete
            t1.Join();
            t2.Join();
            t3.Join();
            highPriority.Join();

            Console.WriteLine($"\n[Main Thread ID: {Thread.CurrentThread.ManagedThreadId}] All threads completed.");
        }

        static void PrintNumbers()
        {
            for (int i = 1; i <= 5; i++)
            {
                Console.WriteLine($"[{Thread.CurrentThread.Name} | ID: {Thread.CurrentThread.ManagedThreadId}] Number: {i}");
                Thread.Sleep(200);
            }
        }

        static void PrintMessage(object? message)
        {
            Console.WriteLine($"[Thread ID: {Thread.CurrentThread.ManagedThreadId}] {message}");
        }
    }
}
