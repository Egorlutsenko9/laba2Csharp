using System;
using System.Diagnostics;
using System.Text;
using System.Threading;

namespace Lab2ParallelCSharp;

internal class ArrayPart
{
    public int Start { get; }
    public int End { get; }

    public ArrayPart(int start, int end)
    {
        Start = start;
        End = end;
    }
}

internal class MinimumFinder
{
    private readonly int[] array;
    private readonly Thread[] threads;
    private readonly object minLock = new object();
    private readonly object finishLock = new object();

    private int globalMin = int.MaxValue;
    private int globalIndex = -1;
    private int finishedThreads = 0;

    public MinimumFinder(int[] array, int threadCount)
    {
        this.array = array;
        threads = new Thread[threadCount];
    }

    public (int value, int index) Find()
    {
        int threadCount = threads.Length;
        int baseSize = array.Length / threadCount;
        int remainder = array.Length % threadCount;

        int start = 0;

        for (int i = 0; i < threadCount; i++)
        {
            int currentSize = baseSize;

            if (i < remainder)
            {
                currentSize++;
            }

            int end = start + currentSize;

            ArrayPart part = new ArrayPart(start, end);

            threads[i] = new Thread(SearchInPart);
            threads[i].Name = $"Worker_{i + 1}";
            threads[i].Start(part);

            start = end;
        }

        lock (finishLock)
        {
            while (finishedThreads < threadCount)
            {
                Monitor.Wait(finishLock);
            }
        }

        return (globalMin, globalIndex);
    }

    private void SearchInPart(object? data)
    {
        if (data is not ArrayPart part)
        {
            return;
        }

        int localMin = array[part.Start];
        int localIndex = part.Start;

        for (int i = part.Start + 1; i < part.End; i++)
        {
            if (array[i] < localMin)
            {
                localMin = array[i];
                localIndex = i;
            }
        }

        Console.WriteLine(
            $"Потік {Thread.CurrentThread.Name}: індекси [{part.Start}..{part.End - 1}], локальний мінімум = {localMin}, індекс = {localIndex}"
        );

        lock (minLock)
        {
            if (localMin < globalMin)
            {
                globalMin = localMin;
                globalIndex = localIndex;
            }
        }

        lock (finishLock)
        {
            finishedThreads++;
            Monitor.Pulse(finishLock);
        }
    }
}

internal static class Program
{
    private const int ArraySize = 1_000_000;

    private static int ReadNumber(string text, int min, int max)
    {
        while (true)
        {
            Console.Write(text);
            string? input = Console.ReadLine();

            if (int.TryParse(input, out int value) && value >= min && value <= max)
            {
                return value;
            }

            Console.WriteLine($"Помилка. Введіть число від {min} до {max}.");
        }
    }

    private static int[] CreateArray()
    {
        int[] numbers = new int[ArraySize];
        Random random = new Random();

        for (int i = 0; i < numbers.Length; i++)
        {
            numbers[i] = random.Next(1, 100000);
        }

        int negativeIndex = random.Next(numbers.Length);
        int negativeValue = -random.Next(1, 1000);

        numbers[negativeIndex] = negativeValue;

        Console.WriteLine($"У масив додано від’ємний елемент: array[{negativeIndex}] = {negativeValue}");
        Console.WriteLine();

        return numbers;
    }

    private static (int value, int index) FindSequential(int[] array)
    {
        int min = array[0];
        int index = 0;

        for (int i = 1; i < array.Length; i++)
        {
            if (array[i] < min)
            {
                min = array[i];
                index = i;
            }
        }

        return (min, index);
    }

    private static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;

        Console.WriteLine("Лабораторна робота №2");
        Console.WriteLine("Тема: Засоби синхронізації потоків");
        Console.WriteLine("Мова програмування: C#");
        Console.WriteLine();

        int threadCount = ReadNumber("Введіть кількість потоків: ", 1, 64);

        Console.WriteLine();
        Console.WriteLine($"Розмір масиву: {ArraySize}");
        Console.WriteLine();

        int[] array = CreateArray();

        Stopwatch timer = Stopwatch.StartNew();
        var sequentialResult = FindSequential(array);
        timer.Stop();

        Console.WriteLine("--- Послідовний пошук ---");
        Console.WriteLine($"Мінімальний елемент = {sequentialResult.value}");
        Console.WriteLine($"Індекс мінімального елемента = {sequentialResult.index}");
        Console.WriteLine($"Час виконання = {timer.ElapsedMilliseconds} мс");
        Console.WriteLine();

        MinimumFinder finder = new MinimumFinder(array, threadCount);

        timer.Restart();
        var parallelResult = finder.Find();
        timer.Stop();

        Console.WriteLine();
        Console.WriteLine($"--- Паралельний пошук ({threadCount} потоків) ---");
        Console.WriteLine($"Мінімальний елемент = {parallelResult.value}");
        Console.WriteLine($"Індекс мінімального елемента = {parallelResult.index}");
        Console.WriteLine($"Час виконання = {timer.ElapsedMilliseconds} мс");

        Console.WriteLine();
        Console.WriteLine("Роботу програми завершено.");
    }
}