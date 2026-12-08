using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Neemle.LinqLite.Roslyn;

// The source taxonomy and the Cast and OfType gate, on the static types a compilation declares.
internal static class SourceTests
{
    private const string Source = """
        using System;
        using System.Collections;
        using System.Collections.Generic;
        using System.Linq;
        public class Plain { }
        public class Derived : List<int> { }
        public sealed class SealedList : IList<int>
        {
            public int this[int index] { get => 0; set { } } public int Count => 0; public bool IsReadOnly => false;
            public void Add(int item) { } public void Clear() { } public bool Contains(int item) => false; public void CopyTo(int[] array, int arrayIndex) { }
            public IEnumerator<int> GetEnumerator() => throw new NotImplementedException(); IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            public int IndexOf(int item) => -1; public void Insert(int index, int item) { } public bool Remove(int item) => false; public void RemoveAt(int index) { }
        }
        public class OpenList : IList<int>
        {
            public int this[int index] { get => 0; set { } } public int Count => 0; public bool IsReadOnly => false;
            public void Add(int item) { } public void Clear() { } public bool Contains(int item) => false; public void CopyTo(int[] array, int arrayIndex) { }
            public IEnumerator<int> GetEnumerator() => throw new NotImplementedException(); IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
            public int IndexOf(int item) => -1; public void Insert(int index, int item) { } public bool Remove(int item) => false; public void RemoveAt(int index) { }
        }
        public static class C
        {
            public static void M(List<int> list, Derived derived, SealedList sealedList, OpenList openList, ArrayList arrayList, IEnumerable sequence, IEnumerable<int> typed, int[] array, Plain plain)
            {
                var a = arrayList.OfType<string>();
                var b = typed.OfType<string>();
                var c = sequence.OfType<string>();
                var d = arrayList.OfType<int>();
                var e = array.OfType<string>();
            }
        }
        """;

    private static ITypeSymbol Parameter(Compilations.Result compilation, string name)
    {
        var method = compilation.Tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().First(m => m.Identifier.ValueText == "M");
        var parameter = method.ParameterList.Parameters.First(p => p.Identifier.ValueText == name);
        return ((IParameterSymbol)compilation.Model.GetDeclaredSymbol(parameter)!).Type;
    }

    internal static void Taxonomy()
    {
        var compilation = Compilations.Of(Source);
        bool Is(Func<ITypeSymbol?, bool> test, string name) => test(Parameter(compilation, name));
        Harness.Require(Is(SourceClassifier.IsListType, "list") && Is(SourceClassifier.IsListType, "derived") && !Is(SourceClassifier.IsListType, "sealedList") && !Is(SourceClassifier.IsListType, "array") && !Is(SourceClassifier.IsListType, "typed"), "IsListType");
        Harness.Require(Is(SourceClassifier.IsUserSealedIList, "sealedList") && !Is(SourceClassifier.IsUserSealedIList, "openList") && !Is(SourceClassifier.IsUserSealedIList, "list"), "IsUserSealedIList is a sealed class of the project that is no List<T>");
        Harness.Require(Is(SourceClassifier.IsUserSealedCollection, "sealedList") && Is(SourceClassifier.IsUserSealedListCollection, "sealedList") && !Is(SourceClassifier.IsUserSealedCollection, "openList"), "IsUserSealedCollection");
        Harness.Require(Is(SourceClassifier.IsIListClass, "openList") && Is(SourceClassifier.IsIListClass, "sealedList") && !Is(SourceClassifier.IsIListClass, "list") && !Is(SourceClassifier.IsIListClass, "plain"), "IsIListClass is a class that implements IList<T> and is no List<T>");
        Harness.Require(Is(SourceClassifier.IsListLike, "list") && Is(SourceClassifier.IsListLike, "sealedList") && !Is(SourceClassifier.IsListLike, "openList"), "IsListLike");
        Harness.Require(Is(SourceClassifier.IsPartitionList, "list") && Is(SourceClassifier.IsPartitionList, "openList") && !Is(SourceClassifier.IsPartitionList, "plain"), "IsPartitionList");
    }

    internal static void NonGenericCollections()
    {
        var compilation = Compilations.Of(Source);
        bool Is(string name) => SourceClassifier.IsNonGenericCollection(Parameter(compilation, name));
        Harness.Require(Is("arrayList") && Is("sequence") && !Is("typed") && !Is("list") && !Is("array") && !Is("plain"), "IsNonGenericCollection: ArrayList and IEnumerable are, IEnumerable<int>, List<int>, arrays and a plain class are not");
    }

    // OfType<T> to a reference type is the OfTypeIterator whatever the reference-type source is (OfType.cs shortcuts only value types); the gate is closed for a value type element and for an array.
    internal static void OfTypeGate()
    {
        var compilation = Compilations.Of(Source);
        var calls = compilation.Tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>().Where(c => compilation.Model.GetSymbolInfo(c).Symbol is IMethodSymbol { Name: "OfType" }).ToArray();
        Harness.Require(calls.Length == 5, "the source has five OfType calls, found " + calls.Length);
        bool Gate(InvocationExpressionSyntax call)
        {
            var method = (IMethodSymbol)compilation.Model.GetSymbolInfo(call).Symbol!;
            var source = compilation.Model.GetTypeInfo(((MemberAccessExpressionSyntax)call.Expression).Expression).Type!;
            return SourceClassifier.NonGenericOfType(method, call.ArgumentList.Arguments.Count, method.TypeArguments[0], source);
        }
        Harness.Require(Gate(calls[0]), "ArrayList.OfType<string>() is the non-generic iterator");
        Harness.Require(Gate(calls[1]), "IEnumerable<int>.OfType<string>() is too: OfType to a reference type is OfTypeIterator whatever the source is");
        Harness.Require(Gate(calls[2]), "IEnumerable.OfType<string>() is");
        Harness.Require(!Gate(calls[3]), "ArrayList.OfType<int>() has a value type element, which the dispatch handles on its own");
        Harness.Require(!Gate(calls[4]), "an array is read by the planner itself");
    }
}
