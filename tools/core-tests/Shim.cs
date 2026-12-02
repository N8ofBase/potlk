// Runs the LightKeeper.Core edit-mode tests outside Unity (no Editor or license needed), with a tiny NUnit stand-in.
// Usage from the repo root: "<Unity>/Editor/Data/DotNetSdk/dotnet.exe" run -c Release --project tools/core-tests
// Unity's Test Runner stays the real check; this is for when the Editor is closed or unlicensed.
using System; using System.Collections; using System.Linq; using System.Reflection;
namespace UnityEngine { public static class Debug { public static void Log(object m) => Console.WriteLine(m); public static void LogWarning(object m) => Console.WriteLine("WARN " + m); }
  public static class Application { public static string dataPath = Environment.GetEnvironmentVariable("LK_ASSETS") ?? System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../../PathOfTheLightKeeper/Assets")); } }
namespace NUnit.Framework {
  public class TestAttribute : Attribute {} public class OneTimeSetUpAttribute : Attribute {}
  public class AssertionException : Exception { public AssertionException(string m) : base(m) {} }
  public static class Assert {
    static void F(string m) => throw new AssertionException(m);
    public static void AreEqual(object e, object a, string m = "") { if (!Equals(e, a) && !(IsNum(e) && IsNum(a) && Convert.ToDouble(e) == Convert.ToDouble(a))) F($"expected {e} got {a} {m}"); }
    public static void AreEqual(double e, double a, double tol, string m = "") { if (Math.Abs(e - a) > tol) F($"expected {e:R} got {a:R} {m}"); }
    static bool IsNum(object o) => o is int || o is double || o is long || o is float;
    public static void IsTrue(bool c, string m = "") { if (!c) F("expected true " + m); }
    public static void IsFalse(bool c, string m = "") { if (c) F("expected false " + m); }
    public static void Fail(string m) => F(m);
    public static void IsNull(object o, string m = "") { if (o != null) F("expected null got " + o + " " + m); }
    public static void IsNotNull(object o, string m = "") { if (o == null) F("expected not null " + m); }
    public static void Greater(object a, object b, string m = "") { if (!(Convert.ToDouble(a) > Convert.ToDouble(b))) F($"expected {a} > {b} {m}"); }
    public static void That(object a, Constraint c, string m = "") { if (!c.Ok(a)) F("expected "+c.Want+" got "+a+" "+m); }
  }
  public class Constraint { public Func<object,bool> Ok; public object Want; }
  public static class Is { public static Constraint EqualTo(object w) => new Constraint{ Ok = a => Equals(a,w) || (a is IConvertible && w is IConvertible && !(a is string) && Convert.ToDouble(a)==Convert.ToDouble(w)), Want = w }; public static Constraint GreaterThanOrEqualTo(object w) => new Constraint{ Ok = a => Convert.ToDouble(a) >= Convert.ToDouble(w), Want = ">= "+w }; public static Constraint LessThanOrEqualTo(object w) => new Constraint{ Ok = a => Convert.ToDouble(a) <= Convert.ToDouble(w), Want = "<= "+w }; public static Constraint False => EqualTo(false); public static Constraint True => EqualTo(true); }
  public static class Does { public static Constraint Contain(string w) => new Constraint{ Ok = a => a != null && a.ToString().Contains(w), Want = "containing " + w }; }
  public static class StringAssert {
    public static void Contains(string w, string a, string m = "") { if (a == null || !a.Contains(w)) throw new AssertionException($"expected \"{a}\" to contain \"{w}\" {m}"); }
    public static void DoesNotContain(string w, string a, string m = "") { if (a != null && a.Contains(w)) throw new AssertionException($"expected \"{a}\" not to contain \"{w}\" {m}"); }
    public static void StartsWith(string w, string a, string m = "") { if (a == null || !a.StartsWith(w)) throw new AssertionException($"expected \"{a}\" to start with \"{w}\" {m}"); }
  }
  public static class CollectionAssert {
    public static void Contains(IEnumerable c, object w, string m = "") { if (!c.Cast<object>().Contains(w)) throw new AssertionException($"expected the list to contain {w} {m}"); }
    public static void AreEquivalent(IEnumerable e, IEnumerable a, string m = "") { var x = e.Cast<object>().OrderBy(v => v?.ToString()).ToList(); var y = a.Cast<object>().OrderBy(v => v?.ToString()).ToList();
      if (x.Count != y.Count || !x.SequenceEqual(y)) throw new AssertionException($"expected the same items in any order {m}"); }
    public static void AreEqual(IEnumerable e, IEnumerable a, string m = "") { var x = e.Cast<object>().ToList(); var y = a.Cast<object>().ToList();
      if (x.Count != y.Count) throw new AssertionException($"count {x.Count} vs {y.Count} {m}");
      for (int i = 0; i < x.Count; i++) if (!Equals(x[i], y[i])) throw new AssertionException($"item {i}: expected {x[i]} got {y[i]} {m}"); }
  }
}
public static class Runner { public static int Main() { int pass = 0, fail = 0;
  foreach (var t in Assembly.GetExecutingAssembly().GetTypes().Where(t => t.GetMethods().Any(m => m.GetCustomAttribute<NUnit.Framework.TestAttribute>() != null))) {
    var o = Activator.CreateInstance(t);
    foreach (var m in t.GetMethods().Where(m => m.GetCustomAttribute<NUnit.Framework.OneTimeSetUpAttribute>() != null)) m.Invoke(o, null);
    foreach (var m in t.GetMethods().Where(m => m.GetCustomAttribute<NUnit.Framework.TestAttribute>() != null)) {
      try { m.Invoke(o, null); pass++; Console.WriteLine("PASS " + t.Name + "." + m.Name); }
      catch (TargetInvocationException e) { fail++; Console.WriteLine("FAIL " + t.Name + "." + m.Name + ": " + e.InnerException.Message); } } }
  Console.WriteLine($"{pass} passed, {fail} failed"); return fail; } }
