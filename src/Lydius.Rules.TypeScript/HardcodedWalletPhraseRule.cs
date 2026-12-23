using System.Text.RegularExpressions;
using Lydius.Analyzers.TypeScript.Rules;
using Lydius.Analyzers.TypeScript.Syntax;
using Lydius.Core.Findings;
using Lydius.Plugins;

namespace Lydius.Rules.TypeScript;

/// <summary>
/// Texts of 12, 15, 18, 21 or 24 words given to <c>fromMnemonic</c>, <c>fromPhrase</c> or <c>mnemonicToSeed</c>, or
/// kept in a variable named after a mnemonic.
/// </summary>
[LydiusRule(
    "typescript/hardcoded-wallet-phrase",
    FindingKind.Sast,
    "Wallet phrase in the code",
    Severity.High,
    "Texts of 12, 15, 18, 21 or 24 words given to fromMnemonic, fromPhrase or mnemonicToSeed, or kept in a variable named after a mnemonic.",
    HelpUri = "https://cwe.mitre.org/data/definitions/798.html",
    Group = "Secrets")]
public sealed partial class HardcodedWalletPhraseRule() : TypeScriptNodeRule("string")
{
    protected override TsRuleMatch? Check(TsNode node) =>
        Phrase().IsMatch(node.Text) && node.Text.Count(c => c == ' ') is 11 or 14 or 17 or 20 or 23 && (node.Parent is { Kind: "arguments", Parent: { } call } && Calls.CalleeName(call) is { } callee && Name().IsMatch(callee) || (node.Parent?.Field("name") ?? node.Parent?.Field("key") ?? node.Parent?.Field("left"))?.Text is { } name && Name().IsMatch(name)) ? At(node, "Whoever reads the code can empty the wallet. Read it from a secret store, and move what is in this wallet.") : null;

    [GeneratedRegex(@"^['""][a-z]{3,8}(?: [a-z]{3,8}){11,23}['""]$", RegexOptions.CultureInvariant)]
    private static partial Regex Phrase();

    [GeneratedRegex(@"mnemonic|(?:seed|recovery|wallet)_?phrase|fromPhrase", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Name();
}
