using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

try { return Run(args); }
catch (Exception e) { Console.Error.WriteLine(e); return 1; }

static int Run(string[] args)
{
    if (args.Length != 2)
        throw new ArgumentException("Expected the Simulation directory and UnityEngine.CoreModule.dll path.");

    // AI-503: the soldier strengths are one table shared with the Quantum rules
    var shared = Path.GetFullPath(Path.Combine(args[0], "..", "..", "QuantumSim", "Data", "SoldierCounters.cs"));
    var trees = Directory.GetFiles(args[0], "*.cs").Append(shared).OrderBy(path => path, StringComparer.Ordinal)
        .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), path: path)).ToArray();
    if (trees.Length == 0)
        throw new InvalidOperationException("No C# files found in " + args[0]);

    var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator)
        .Append(args[1]).Select(path => MetadataReference.CreateFromFile(path));
    var compilation = CSharpCompilation.Create("SimulationLint", trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToArray();
    foreach (var error in errors)
        Console.Error.WriteLine(error);

    var findings = trees.SelectMany(tree => new DeterminismCheck(compilation.GetSemanticModel(tree)).Run()).ToArray();
    foreach (string finding in findings)
        Console.Error.WriteLine(finding);
    if (errors.Length == 0 && findings.Length == 0)
        Console.WriteLine($"Determinism lint passed for {trees.Length} Simulation files.");
    return errors.Length == 0 && findings.Length == 0 ? 0 : 1;
}

sealed class DeterminismCheck
{
    const string Justification = "// det-ok:";
    readonly SemanticModel model;

    // A standalone previous-line comment or a trailing comment on the reported line applies.
    // C# trivia keeps look-alikes inside strings and block comments from granting exceptions.
    readonly HashSet<int> preceding = new();
    readonly HashSet<int> trailing = new();
    readonly HashSet<(int Line, string Rule)> findings = new();

    public DeterminismCheck(SemanticModel model) => this.model = model;

    public IEnumerable<string> Run()
    {
        var root = model.SyntaxTree.GetRoot();
        var source = model.SyntaxTree.GetText();
        foreach (var comment in root.DescendantTrivia().Where(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia)))
        {
            string text = comment.ToString();
            if (!text.StartsWith(Justification, StringComparison.Ordinal) || string.IsNullOrWhiteSpace(text[Justification.Length..]))
                continue;
            int line = source.Lines.IndexOf(comment.SpanStart);
            if (source.ToString(Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(source.Lines[line].Start, comment.SpanStart)).Trim().Length == 0)
                preceding.Add(line + 1);
            else
                trailing.Add(line);
        }

        foreach (var node in root.DescendantNodes())
        {
            switch (node)
            {
                case PredefinedTypeSyntax type when type.Keyword.IsKind(SyntaxKind.FloatKeyword) || type.Keyword.IsKind(SyntaxKind.DoubleKeyword):
                case LiteralExpressionSyntax literal when literal.Token.Value is float or double:
                    Report(node, "floating-point types and literals are forbidden");
                    break;
                case SimpleNameSyntax name:
                    CheckName(name);
                    break;
                case MethodDeclarationSyntax method when method.Identifier.ValueText == "GetHashCode":
                    Report(method, "GetHashCode requires a deterministic implementation");
                    break;
                case FieldDeclarationSyntax field:
                    foreach (var variable in field.Declaration.Variables)
                        if (model.GetDeclaredSymbol(variable) is IFieldSymbol { IsStatic: true, IsConst: false } symbol
                            && (!symbol.IsReadOnly || !ImmutableValue(symbol.Type)))
                            Report(field, $"static mutable field {symbol.Name} requires a justification");
                    break;
                case PropertyDeclarationSyntax property when property.AccessorList?.Accessors.All(a => a.Body == null && a.ExpressionBody == null) == true:
                    if (model.GetDeclaredSymbol(property) is IPropertySymbol { IsStatic: true } auto
                        && (auto.SetMethod != null || !ImmutableValue(auto.Type)))
                        Report(property, $"static mutable auto-property {auto.Name} requires a justification");
                    break;
                case CommonForEachStatementSyntax loop when Unordered(loop.Expression, loop.SpanStart) is var shape
                    && shape != Shape.None && !HasImmediateKeySort(loop, shape):
                    Report(loop, "foreach over an unordered collection requires sorted keys or an order-independent result");
                    break;
            }
        }

        return findings.OrderBy(f => f.Line).ThenBy(f => f.Rule, StringComparer.Ordinal)
            .Select(f => $"{model.SyntaxTree.FilePath}({f.Line + 1}): {f.Rule}");
    }

    void CheckName(SimpleNameSyntax name)
    {
        var symbol = model.GetSymbolInfo(name).Symbol;
        if (symbol is IAliasSymbol alias)
            symbol = alias.Target;
        if (symbol is INamespaceSymbol ns && ns.ToDisplayString() == "UnityEngine"
            || IsUnity(symbol?.ContainingNamespace))
            Report(name, "UnityEngine dependencies are forbidden");

        if (symbol is ITypeSymbol type)
        {
            if (type.SpecialType is SpecialType.System_Single or SpecialType.System_Double)
                Report(name, "floating-point types and literals are forbidden");
            if (type.ToDisplayString() is "System.Random" or "System.DateTime" or "System.DateTimeOffset" or "System.Guid")
                Report(name, $"{type.Name} is forbidden in Simulation");
        }

        if (symbol is IMethodSymbol method)
        {
            if (method.ContainingType.ToDisplayString() == "System.Math" && method.Name == "Sqrt")
                Report(name, "Math.Sqrt is forbidden in Simulation");
            if (method.Name == "GetHashCode")
                Report(name, "GetHashCode calls are forbidden in Simulation");
        }
    }

    static bool IsUnity(INamespaceSymbol ns) => ns != null
        && (ns.ToDisplayString() == "UnityEngine" || ns.ToDisplayString().StartsWith("UnityEngine.", StringComparison.Ordinal));

    static bool ImmutableValue(ITypeSymbol type) => type.TypeKind == TypeKind.Enum
        || type.SpecialType == SpecialType.System_String
        || type.IsValueType && (type.SpecialType != SpecialType.None
            || type.IsReadOnly && type.GetMembers().OfType<IFieldSymbol>().Where(f => !f.IsStatic).All(f => ImmutableValue(f.Type)));

    enum Shape { None, Keys, Values, Entries, Set }

    Shape Unordered(ExpressionSyntax expression, int before, HashSet<ISymbol> seen = null)
    {
        if (expression is ParenthesizedExpressionSyntax parens)
            return Unordered(parens.Expression, before, seen);
        if (expression is CastExpressionSyntax cast)
            return Unordered(cast.Expression, before, seen);
        if (expression is BinaryExpressionSyntax binary && binary.IsKind(SyntaxKind.AsExpression))
            return Unordered(binary.Left, before, seen);
        if (expression is ConditionalExpressionSyntax conditional)
        {
            var branch = Unordered(conditional.WhenTrue, before, seen);
            return branch != Shape.None ? branch : Unordered(conditional.WhenFalse, before, seen);
        }

        if (expression is MemberAccessExpressionSyntax view && (view.Name.Identifier.ValueText is "Keys" or "Values")
            && Unordered(view.Expression, before, seen) == Shape.Entries)
            return view.Name.Identifier.ValueText == "Keys" ? Shape.Keys : Shape.Values;

        if (expression is InvocationExpressionSyntax call && model.GetSymbolInfo(call).Symbol is IMethodSymbol method
            && (method.ReducedFrom ?? method).ContainingType.ToDisplayString() == "System.Linq.Enumerable")
        {
            var operands = call.ArgumentList.Arguments.Select(a => a.Expression).ToList();
            if (method.ReducedFrom != null && call.Expression is MemberAccessExpressionSyntax extension)
                operands.Insert(0, extension.Expression);
            if (operands.Count > 0)
            {
                var input = Unordered(operands[0], before, seen);
                if (method.Name is "Order" or "OrderDescending" && input is Shape.Keys or Shape.Set
                    || method.Name is "OrderBy" or "OrderByDescending" && operands.Count > 1 && OrdersByKey(operands[1], input))
                    return Shape.None;
                if (method.Name == "Select" && input != Shape.None)
                    return operands.Count > 1 && OrdersByKey(operands[1], input) ? Shape.Keys : Shape.Values;
                // Materializing or filtering a sequence leaves its source order intact.
                if (method.Name is "AsEnumerable" or "Cast" or "Where" or "ToArray" or "ToList"
                    or "Order" or "OrderBy" or "OrderDescending" or "OrderByDescending" or "ThenBy" or "ThenByDescending")
                    return input;
            }
        }

        var collection = CollectionShape(model.GetTypeInfo(expression).Type);
        if (collection != Shape.None)
            return collection;

        if (model.GetSymbolInfo(expression).Symbol is ILocalSymbol local
            && local.DeclaringSyntaxReferences.SingleOrDefault()?.GetSyntax() is VariableDeclaratorSyntax variable
            && variable.Initializer is { Value: var initializer } && initializer.SpanStart < before)
        {
            seen ??= new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            if (seen.Add(local))
            {
                var result = Unordered(initializer, initializer.SpanStart, seen);
                seen.Remove(local);
                return result;
            }
        }
        return Shape.None;
    }

    bool HasImmediateKeySort(CommonForEachStatementSyntax loop, Shape shape)
    {
        if (shape is not (Shape.Keys or Shape.Set) || loop.Parent is not BlockSyntax block
            || model.GetSymbolInfo(loop.Expression).Symbol is not ILocalSymbol local)
            return false;
        int index = block.Statements.IndexOf(loop);
        if (index <= 0 || block.Statements[index - 1] is not ExpressionStatementSyntax statement
            || statement.Expression is not InvocationExpressionSyntax sort
            || model.GetSymbolInfo(sort).Symbol is not IMethodSymbol { Name: "Sort" } method)
            return false;

        ExpressionSyntax sorted = method.IsStatic ? sort.ArgumentList.Arguments.FirstOrDefault()?.Expression
            : (sort.Expression as MemberAccessExpressionSyntax)?.Expression;
        return (method.ContainingType.ToDisplayString() == "System.Array"
            || method.ContainingType.OriginalDefinition.ToDisplayString() == "System.Collections.Generic.List<T>")
            && sorted != null && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(sorted).Symbol, local);
    }

    static Shape CollectionShape(ITypeSymbol type)
    {
        if (type is not INamedTypeSymbol named)
            return Shape.None;
        if (named.OriginalDefinition.ContainingType?.ToDisplayString() == "System.Collections.Generic.Dictionary<TKey, TValue>")
            return named.Name == "KeyCollection" ? Shape.Keys : named.Name == "ValueCollection" ? Shape.Values : Shape.None;
        for (var candidate = named; candidate != null; candidate = candidate.BaseType)
            if (candidate.OriginalDefinition.ToDisplayString() is "System.Collections.Generic.Dictionary<TKey, TValue>"
                or "System.Collections.Generic.IDictionary<TKey, TValue>" or "System.Collections.Generic.IReadOnlyDictionary<TKey, TValue>"
                or "System.Collections.IDictionary")
                return Shape.Entries;
            else if (candidate.OriginalDefinition.ToDisplayString() is "System.Collections.Generic.HashSet<T>"
                or "System.Collections.Generic.ISet<T>" or "System.Collections.Generic.IReadOnlySet<T>")
                return Shape.Set;
        return Shape.None;
    }

    static bool OrdersByKey(ExpressionSyntax selector, Shape input)
    {
        if (selector is not SimpleLambdaExpressionSyntax lambda)
            return false;
        string parameter = lambda.Parameter.Identifier.ValueText;
        return input is Shape.Keys or Shape.Set && lambda.Body is IdentifierNameSyntax id && id.Identifier.ValueText == parameter
            || input == Shape.Entries && lambda.Body is MemberAccessExpressionSyntax key && key.Name.Identifier.ValueText == "Key"
                && key.Expression is IdentifierNameSyntax pair && pair.Identifier.ValueText == parameter;
    }

    void Report(SyntaxNode node, string rule)
    {
        int line = node.GetLocation().GetLineSpan().StartLinePosition.Line;
        if (!preceding.Contains(line) && !trailing.Contains(line))
            findings.Add((line, rule));
    }
}
