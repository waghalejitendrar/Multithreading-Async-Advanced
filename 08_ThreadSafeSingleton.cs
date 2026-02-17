using System;
using System.Threading;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Demonstrates multiple approaches to thread-safe Singleton pattern.
    /// </summary>
    class ThreadSafeSingleton
    {
        static void Main(string[] args)
        {
            Console.WriteLine("=== Thread-Safe Singleton Patterns ===\n");

            // Test each singleton from multiple threads
            Console.WriteLine("--- 1. Double-Check Locking Singleton ---");
            TestSingleton(() => DoubleCheckSingleton.Instance);

            Console.WriteLine("\n--- 2. Lazy<T> Singleton (Recommended) ---");
            TestSingleton(() => LazySingleton.Instance);

            Console.WriteLine("\n--- 3. Eager Initialization Singleton ---");
            TestSingleton(() => EagerSingleton.Instance);

            Console.WriteLine("\n--- 4. Nested Class (Bill Pugh) Singleton ---");
            TestSingleton(() => NestedClassSingleton.Instance);
        }

        static void TestSingleton<T>(Func<T> getInstance) where T : class
        {
            T[] instances = new T[10];
            Task[] tasks = new Task[10];

            for (int i = 0; i < 10; i++)
            {
                int index = i;
                tasks[i] = Task.Run(() =>
                {
                    instances[index] = getInstance();
                });
            }
            Task.WaitAll(tasks);

            // Verify all references are the same object
            bool allSame = true;
            for (int i = 1; i < instances.Length; i++)
            {
                if (!ReferenceEquals(instances[0], instances[i]))
                {
                    allSame = false;
                    break;
                }
            }
            Console.WriteLine($"  All 10 threads got same instance: {allSame}");
            Console.WriteLine($"  Instance HashCode: {instances[0]!.GetHashCode()}");
        }
    }

    // ============================================
    //  1. Double-Check Locking (Classic)
    // ============================================
    sealed class DoubleCheckSingleton
    {
        private static volatile DoubleCheckSingleton? _instance;
        private static readonly object _lock = new object();

        private DoubleCheckSingleton()
        {
            Console.WriteLine($"  [DoubleCheck] Constructor called on Thread {Thread.CurrentThread.ManagedThreadId}");
        }

        public static DoubleCheckSingleton Instance
        {
            get
            {
                if (_instance == null)             // First check (no lock)
                {
                    lock (_lock)
                    {
                        if (_instance == null)     // Second check (with lock)
                        {
                            _instance = new DoubleCheckSingleton();
                        }
                    }
                }
                return _instance;
            }
        }
    }

    // ============================================
    //  2. Lazy<T> (Recommended - simplest & safe)
    // ============================================
    sealed class LazySingleton
    {
        // LazyThreadSafetyMode.ExecutionAndPublication ensures only one thread creates the instance
        private static readonly Lazy<LazySingleton> _lazy =
            new Lazy<LazySingleton>(() =>
            {
                Console.WriteLine($"  [Lazy<T>] Constructor called on Thread {Thread.CurrentThread.ManagedThreadId}");
                return new LazySingleton();
            }, LazyThreadSafetyMode.ExecutionAndPublication);

        private LazySingleton() { }

        public static LazySingleton Instance => _lazy.Value;
    }

    // ============================================
    //  3. Eager Initialization (simple but no lazy loading)
    // ============================================
    sealed class EagerSingleton
    {
        // Static initializer runs once when the type is first accessed
        // CLR guarantees thread safety for static constructors
        private static readonly EagerSingleton _instance = new EagerSingleton();

        private EagerSingleton()
        {
            Console.WriteLine($"  [Eager] Constructor called on Thread {Thread.CurrentThread.ManagedThreadId}");
        }

        public static EagerSingleton Instance => _instance;
    }

    // ============================================
    //  4. Nested Class / Bill Pugh Singleton
    // ============================================
    sealed class NestedClassSingleton
    {
        private NestedClassSingleton()
        {
            Console.WriteLine($"  [Nested] Constructor called on Thread {Thread.CurrentThread.ManagedThreadId}");
        }

        // Nested class is not loaded until Instance is accessed → lazy!
        // Static constructor of nested class is thread-safe by CLR guarantee
        public static NestedClassSingleton Instance => Holder._instance;

        private static class Holder
        {
            internal static readonly NestedClassSingleton _instance = new NestedClassSingleton();
        }
    }
}
