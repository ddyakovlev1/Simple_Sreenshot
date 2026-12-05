using System;
using System.Collections.Generic;
using System.Reflection;

namespace SimpleScreenshot.Tests
{
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute
    {
    }

    public static class Assert
    {
        public static void Equal<T>(T expected, T actual)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new Exception("Expected: " + expected + ", actual: " + actual);
        }

        public static void True(bool condition, string message = null)
        {
            if (!condition)
                throw new Exception(message ?? "Expected true");
        }

        public static void Throws<T>(Action action) where T : Exception
        {
            try
            {
                action();
            }
            catch (T)
            {
                return;
            }
            throw new Exception("Expected exception " + typeof(T).Name);
        }
    }

    public static class TestRunner
    {
        [STAThread]
        public static int Main()
        {
            int passed = 0;
            int failed = 0;

            foreach (Type type in Assembly.GetExecutingAssembly().GetTypes())
            {
                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Static))
                {
                    if (method.GetCustomAttributes(typeof(TestAttribute), false).Length == 0)
                        continue;

                    try
                    {
                        method.Invoke(null, null);
                        passed++;
                        Console.WriteLine("PASS " + type.Name + "." + method.Name);
                    }
                    catch (Exception ex)
                    {
                        Exception inner = ex.InnerException ?? ex;
                        failed++;
                        Console.WriteLine("FAIL " + type.Name + "." + method.Name + ": " + inner.Message);
                    }
                }
            }

            Console.WriteLine(passed + " passed, " + failed + " failed");
            return failed == 0 ? 0 : 1;
        }
    }
}
