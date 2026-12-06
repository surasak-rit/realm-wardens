// Minimal stand-in for the NUnit API used by Assets/Tests/EditMode, so tests run without NuGet.
// Inside Unity the real nunit.framework.dll is used instead (this folder is outside Assets/).
using System;
using System.Collections;
using System.Linq;
using System.Reflection;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Method)] public sealed class TestAttribute : Attribute { }

    public sealed class AssertionException : Exception { public AssertionException(string m) : base(m) { } }

    public static class Assert
    {
        static void Fail(string m) => throw new AssertionException(m);
        public static void AreEqual(object expected, object actual)
        {
            if (expected is IConvertible && actual is IConvertible && expected.GetType() != actual.GetType()
                && IsNumber(expected) && IsNumber(actual))
            { if (Convert.ToDecimal(expected) != Convert.ToDecimal(actual)) Fail($"Expected {expected} but was {actual}"); return; }
            if (!Equals(expected, actual)) Fail($"Expected {expected} but was {actual}");
        }
        public static void AreEqual(double expected, double actual, double delta)
        { if (Math.Abs(expected - actual) > delta) Fail($"Expected {expected} ±{delta} but was {actual}"); }
        public static void AreNotEqual(object a, object b) { if (Equals(a, b)) Fail($"Expected values to differ: {a}"); }
        public static void AreSame(object a, object b) { if (!ReferenceEquals(a, b)) Fail("Expected same instance"); }
        public static void IsTrue(bool c) { if (!c) Fail("Expected true"); }
        public static void IsFalse(bool c) { if (c) Fail("Expected false"); }
        public static void IsNull(object o) { if (o != null) Fail($"Expected null but was {o}"); }
        public static void IsNotNull(object o) { if (o == null) Fail("Expected not null"); }
        public static void Less(IComparable a, IComparable b) { if (a.CompareTo(b) >= 0) Fail($"Expected {a} < {b}"); }
        public static void GreaterOrEqual(IComparable a, IComparable b) { if (a.CompareTo(b) < 0) Fail($"Expected {a} >= {b}"); }
        public static T Throws<T>(Action a) where T : Exception
        {
            try { a(); } catch (T ex) when (ex.GetType() == typeof(T)) { return ex; }
            catch (Exception ex) { Fail($"Expected {typeof(T).Name} but got {ex.GetType().Name}: {ex.Message}"); }
            Fail($"Expected {typeof(T).Name} but nothing was thrown"); return null;
        }
        public static void DoesNotThrow(Action a) { try { a(); } catch (Exception ex) { Fail("Unexpected " + ex); } }
        static bool IsNumber(object o) => o is int || o is uint || o is long || o is float || o is double || o is decimal || o is short || o is byte;
    }

    public static class StringAssert
    {
        public static void StartsWith(string expected, string actual)
        {
            if (actual == null || !actual.StartsWith(expected, StringComparison.Ordinal))
                throw new AssertionException($"Expected text starting with \"{expected}\" but was \"{actual}\"");
        }
    }

    public static class CollectionAssert
    {
        public static void AreEqual(IEnumerable expected, IEnumerable actual)
        {
            var e = expected.Cast<object>().ToArray(); var a = actual.Cast<object>().ToArray();
            if (e.Length != a.Length || !e.SequenceEqual(a))
                throw new AssertionException($"Expected [{string.Join(", ", e)}] but was [{string.Join(", ", a)}]");
        }
    }
}

namespace CoreTestRunner
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--golden") { PrintGolden(); return 0; }
            int pass = 0, fail = 0;
            var tests = typeof(Program).Assembly.GetTypes()
                .SelectMany(t => t.GetMethods(BindingFlags.Instance | BindingFlags.Public)
                    .Where(m => m.GetCustomAttribute<NUnit.Framework.TestAttribute>() != null)
                    .Select(m => (t, m)))
                .OrderBy(x => x.t.Name).ThenBy(x => x.m.Name);
            foreach (var (t, m) in tests)
            {
                try { m.Invoke(Activator.CreateInstance(t), null); pass++; Console.WriteLine($"  PASS {t.Name}.{m.Name}"); }
                catch (TargetInvocationException ex) { fail++; Console.WriteLine($"  FAIL {t.Name}.{m.Name}: {ex.InnerException?.Message}"); }
            }
            Console.WriteLine($"\n{pass} passed, {fail} failed");
            return fail == 0 ? 0 : 1;
        }

        static void PrintGolden()
        {
            var r = new RealmWardens.Core.Randomness.SeededRandom(42);
            Console.WriteLine($"{r.NextUInt()}u, {r.NextUInt()}u, {r.NextUInt()}u");
            Console.WriteLine(RealmWardens.Core.Randomness.StableHash.Fnv1a("sandbox"));
        }
    }
}
