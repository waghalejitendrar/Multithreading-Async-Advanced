using System;
using System.Threading;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Compares Thread vs Task - Task is higher-level, uses ThreadPool, and supports return values.
    /// </summary>
    class TaskVsThread
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Task vs Thread Comparison ===\n");

            // ---- THREAD ----
            Console.WriteLine("--- Using Thread ---");

            // Thread: No return value, manual management
            Thread thread = new Thread(() =>
            {
                Console.WriteLine($"  Thread ID: {Thread.CurrentThread.ManagedThreadId}, IsThreadPool: {Thread.CurrentThread.IsThreadPoolThread}");
                Thread.Sleep(1000);
                Console.WriteLine("  Thread work completed");
            });
            thread.Start();
            thread.Join(); // Blocking wait

            // ---- TASK ----
            Console.WriteLine("\n--- Using Task ---");

            // Task: Uses ThreadPool, supports async/await
            Task task = Task.Run(() =>
            {
                Console.WriteLine($"  Thread ID: {Thread.CurrentThread.ManagedThreadId}, IsThreadPool: {Thread.CurrentThread.IsThreadPoolThread}");
                Task.Delay(1000).Wait();
                Console.WriteLine("  Task work completed");
            });
            await task; // Non-blocking wait with async

            // ---- TASK WITH RETURN VALUE ----
            Console.WriteLine("\n--- Task with Return Value ---");

            Task<int> taskWithResult = Task.Run(() =>
            {
                int sum = 0;
                for (int i = 1; i <= 100; i++) sum += i;
                return sum;
            });
            int result = await taskWithResult;
            Console.WriteLine($"  Sum of 1-100 = {result}");

            // ---- TASK CONTINUATION ----
            Console.WriteLine("\n--- Task Continuation (ContinueWith) ---");

            await Task.Run(() =>
            {
                Console.WriteLine("  Step 1: Fetching data...");
                Task.Delay(500).Wait();
                return 42;
            })
            .ContinueWith(prevTask =>
            {
                Console.WriteLine($"  Step 2: Processing result = {prevTask.Result * 2}");
            });

            // ---- MULTIPLE TASKS ----
            Console.WriteLine("\n--- Running Multiple Tasks in Parallel ---");

            Task<string>[] tasks = new Task<string>[3];
            for (int i = 0; i < 3; i++)
            {
                int taskNum = i + 1;
                tasks[i] = Task.Run(async () =>
                {
                    await Task.Delay(taskNum * 300);
                    return $"Task {taskNum} done on Thread {Thread.CurrentThread.ManagedThreadId}";
                });
            }

            string[] results = await Task.WhenAll(tasks);
            foreach (var r in results)
                Console.WriteLine($"  {r}");

            // ---- KEY DIFFERENCES SUMMARY ----
            Console.WriteLine("\n=== Key Differences ===");
            Console.WriteLine("| Feature          | Thread                | Task                     |");
            Console.WriteLine("|------------------|-----------------------|--------------------------|");
            Console.WriteLine("| Abstraction      | Low-level             | High-level               |");
            Console.WriteLine("| Thread Pool      | No (new OS thread)    | Yes (reuses pool threads)|");
            Console.WriteLine("| Return Value     | Not supported         | Task<T> returns values   |");
            Console.WriteLine("| Exception        | Crashes thread        | Captured in Task         |");
            Console.WriteLine("| Cancellation     | Manual (Abort/flags)  | CancellationToken        |");
            Console.WriteLine("| Continuation     | Not built-in          | ContinueWith / await     |");
        }
    }
}
