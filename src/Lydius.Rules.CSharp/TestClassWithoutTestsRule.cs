using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes marked <c>[TestClass]</c> or <c>[TestFixture]</c> that hold no test method (base classes and abstract
/// classes are left out).
/// </summary>
[LydiusRule(
    "csharp/test-class-without-tests",
    FindingKind.Sast,
    "Test class without tests",
    Severity.Medium,
    "Classes marked [TestClass] or [TestFixture] that hold no test method (base classes and abstract classes are left out).",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-2187",
    Group = "Tests",
    IsCodeSmell = true)]
public sealed class TestClassWithoutTestsRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct) =>
        Facts.HasAttribute(node.AttributeLists, "TestClass", "TestFixture") && node.BaseList is null && !Facts.IsPartial(node) && !node.Has(SyntaxKind.AbstractKeyword)
            && !node.Members.OfType<MethodDeclarationSyntax>().Any(m => Facts.IsTest(m) || Facts.HasAttribute(m.AttributeLists, "AssemblyInitialize", "AssemblyCleanup", "Property", "Combinatorial"))
            ? At(node, node.Identifier, $"{node.Identifier.ValueText} is a test class, but no method in it is marked as a test, so nothing runs.")
            : null;
}
