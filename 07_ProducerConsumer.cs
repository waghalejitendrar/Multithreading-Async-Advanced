using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;

namespace MultithreadingAdvanced
{
    /// <summary>
    /// Demonstrates the Producer-Consumer pattern using:
    /// 1. BlockingCollection<T> (recommended)
    /// 2. Manual implementation with Monitor.Wait/Pulse
    /// </summary>
    class ProducerConsumer
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Producer-Consumer Problem ===\n");

            // Approach 1: Using BlockingCollection (preferred)
            Console.WriteLine("--- Approach 1: BlockingCollection<T> ---");
            await BlockingCollectionApproach();

            // Approach 2: Manual with Monitor.Wait/Pulse
            Console.WriteLine("\n--- Approach 2: Manual with Monitor.Wait/Pulse ---");
            ManualWaitPulseApproach();

            // Approach 3: Multiple producers, multiple consumers
            Console.WriteLine("\n--- Approach 3: Multiple Producers & Consumers ---");
            await MultiProducerMultiConsumer();
        }

        // ============================================
        //  Approach 1: BlockingCollection<T>
        // ============================================
        static async Task BlockingCollectionApproach()
        {
            // Bounded capacity of 5 - producer blocks when full
            using var buffer = new BlockingCollection<int>(boundedCapacity: 5);

            Task producer = Task.Run(() =>
            {
                for (int i = 1; i <= 10; i++)
                {
                    buffer.Add(i);
                    Console.WriteLine($"  [Producer] Produced: {i}");
                    Thread.Sleep(100);
                }
                buffer.CompleteAdding(); // Signal no more items
                Console.WriteLine("  [Producer] Done producing.");
            });

            Task consumer = Task.Run(() =>
            {
                // GetConsumingEnumerable blocks until items available or completed
                foreach (int item in buffer.GetConsumingEnumerable())
                {
                    Console.WriteLine($"  [Consumer] Consumed: {item}");
                    Thread.Sleep(200); // Consumer is slower
                }
                Console.WriteLine("  [Consumer] Done consuming.");
            });

            await Task.WhenAll(producer, consumer);
        }

        // ============================================
        //  Approach 2: Manual with Monitor
        // ============================================
        static void ManualWaitPulseApproach()
        {
            const int BufferSize = 3;
            int[] buffer = new int[BufferSize];
            int count = 0;
            object syncLock = new object();
            bool producerDone = false;

            Thread producer = new Thread(() =>
            {
                for (int i = 1; i <= 8; i++)
                {
                    lock (syncLock)
                    {
                        while (count == BufferSize)
                        {
                            Console.WriteLine("  [Producer] Buffer full, waiting...");
                            Monitor.Wait(syncLock);
                        }
                        buffer[count++] = i;
                        Console.WriteLine($"  [Producer] Produced: {i} (buffer: {count}/{BufferSize})");
                        Monitor.PulseAll(syncLock);
                    }
                    Thread.Sleep(50);
                }
                lock (syncLock)
                {
                    producerDone = true;
                    Monitor.PulseAll(syncLock);
                }
                Console.WriteLine("  [Producer] Done.");
            });

            Thread consumer = new Thread(() =>
            {
                while (true)
                {
                    lock (syncLock)
                    {
                        while (count == 0)
                        {
                            if (producerDone)
                            {
                                Console.WriteLine("  [Consumer] Done.");
                                return;
                            }
                            Console.WriteLine("  [Consumer] Buffer empty, waiting...");
                            Monitor.Wait(syncLock);
                        }
                        int item = buffer[--count];
                        Console.WriteLine($"  [Consumer] Consumed: {item} (buffer: {count}/{BufferSize})");
                        Monitor.PulseAll(syncLock);
                    }
                    Thread.Sleep(150);
                }
            });

            producer.Start();
            consumer.Start();
            producer.Join();
            consumer.Join();
        }

        // ============================================
        //  Approach 3: Multiple Producers & Consumers
        // ============================================
        static async Task MultiProducerMultiConsumer()
        {
            using var buffer = new BlockingCollection<string>(boundedCapacity: 10);

            // 2 Producers
            Task[] producers = new Task[2];
            for (int p = 0; p < 2; p++)
            {
                int producerId = p + 1;
                producers[p] = Task.Run(() =>
                {
                    for (int i = 1; i <= 5; i++)
                    {
                        string item = $"P{producerId}-Item{i}";
                        buffer.Add(item);
                        Console.WriteLine($"  [Producer {producerId}] Produced: {item}");
                        Thread.Sleep(100);
                    }
                });
            }

            // 3 Consumers
            Task[] consumers = new Task[3];
            for (int c = 0; c < 3; c++)
            {
                int consumerId = c + 1;
                consumers[c] = Task.Run(() =>
                {
                    foreach (string item in buffer.GetConsumingEnumerable())
                    {
                        Console.WriteLine($"  [Consumer {consumerId}] Consumed: {item}");
                        Thread.Sleep(200);
                    }
                });
            }

            await Task.WhenAll(producers);
            buffer.CompleteAdding(); // Signal after all producers are done
            await Task.WhenAll(consumers);

            Console.WriteLine("  All producers and consumers finished!");
        }
    }
}
