using Lydius.Analyzers.CSharp.Rules;
using Lydius.Core.Findings;
using Lydius.Plugins;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Lydius.Rules.CSharp;

/// <summary>
/// Classes deriving from <c>CollectionBase</c>, <c>DictionaryBase</c>, <c>ReadOnlyCollectionBase</c>,
/// <c>ApplicationException</c>, <c>Hashtable</c>, <c>ArrayList</c>, <c>Queue</c>, <c>Stack</c>, <c>SortedList</c> or
/// <c>XmlDocument</c>.
/// </summary>
[LydiusRule(
    "csharp/outdated-base-type",
    FindingKind.Sast,
    "Outdated base type",
    Severity.Low,
    "Classes deriving from CollectionBase, DictionaryBase, ReadOnlyCollectionBase, ApplicationException, Hashtable, ArrayList, Queue, Stack, SortedList or XmlDocument.",
    HelpUri = "https://rules.sonarsource.com/csharp/RSPEC-3909",
    Group = "Modernization",
    IsCodeSmell = true)]
public sealed class OutdatedBaseTypeRule : CSharpNodeRule<ClassDeclarationSyntax>
{
    protected override RuleMatch? Check(ClassDeclarationSyntax node, SemanticModel model, CancellationToken ct)
    {
        if (node.BaseList?.Types.FirstOrDefault()?.Type is { } parent && parent.ToString() is ("CollectionBase" or "DictionaryBase" or "ReadOnlyCollectionBase" or "ApplicationException" or "Hashtable" or "ArrayList" or "Queue" or "Stack" or "SortedList" or "XmlDocument") and var name && !(model.GetTypeInfo(parent, ct).Type is { } type && type.Locations.Any(l => l.IsInSource)))
        {
            return At(parent, Advice(name));
        }

        return null;
    }

    private static string Advice(string name) => name switch
    {
        "ApplicationException" => "Derive from Exception.",
        "XmlDocument" => "Keep one in a field instead.",
        _ => "Derive from Collection<T>, or keep a List<T> or Dictionary<TKey, TValue> in a field.",
    };
}
