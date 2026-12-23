import { DependencyItem } from '../features/projects/models/dependency.model';
import { AnalysisSummary, CoverageTotals } from '../models/analysis.model';
import { RuleDefinition } from '../features/rules/models/rule.model';
import { CurrentUser } from '../models/session.model';

/** Builds an analysis summary for specs; override what the test cares about. */
export function analysisSummary(overrides: Partial<AnalysisSummary> = {}): AnalysisSummary {
  const summary: Omit<AnalysisSummary, 'codeNewIssues' | 'codeExistingIssues'> = {
    id: 'a1',
    branchId: 'b1',
    branchName: 'main',
    commitSha: '0123456789abcdef',
    createdAt: '2026-11-30T10:00:00Z',
    gate: 'Passed',
    gateReason: 'No new critical or high issues.',
    newIssues: 0,
    existingIssues: 3,
    advisoryNewIssues: 0,
    advisoryExistingIssues: 0,
    fixedIssues: 0,
    dismissedIssues: 0,
    baselineAnalysisId: null,
    mergeRequestId: null,
    targetBranch: null,
    mergeRequestTitle: null,
    mergeRequestUrl: null,
    ...overrides,
  };
  // Code issues are what is left of the totals once the advisories are taken out.
  return {
    ...summary,
    codeNewIssues: overrides.codeNewIssues ?? summary.newIssues - summary.advisoryNewIssues,
    codeExistingIssues:
      overrides.codeExistingIssues ?? summary.existingIssues - summary.advisoryExistingIssues,
  };
}

/** Builds coverage totals for specs: 80 of 100 lines, 6 of 10 changed lines. */
export function coverageTotals(overrides: Partial<CoverageTotals> = {}): CoverageTotals {
  return {
    coverableLines: 100,
    coveredLines: 80,
    branches: 0,
    coveredBranches: 0,
    newCoverableLines: 10,
    newCoveredLines: 6,
    newBranches: 0,
    newCoveredBranches: 0,
    linePercent: 80,
    branchPercent: null,
    newLinePercent: 60,
    newBranchPercent: null,
    ...overrides,
  };
}

/** Builds a signed-in user for specs. */
export function currentUser(overrides: Partial<CurrentUser> = {}): CurrentUser {
  return {
    id: 'u1',
    userName: 'ada',
    displayName: 'Ada',
    isAdmin: true,
    theme: 'system',
    notifications: { mainGateFailed: true, mergeRequestGateFailed: false },
    overview: { hiddenProjects: [], layout: [] },
    hasPassword: true,
    ...overrides,
  };
}

/** Builds a dependency for specs; override what the test cares about. */
export function dependency(overrides: Partial<DependencyItem> = {}): DependencyItem {
  return {
    id: 1,
    ecosystem: 'npm',
    name: 'lodash',
    version: '4.17.20',
    isDirect: true,
    manifestPath: 'package-lock.json',
    dependsOn: [],
    advisories: [],
    ...overrides,
  };
}

/** A small rule catalog for specs, as `GET /api/rules` lists it. */
export function ruleDefinitions(): RuleDefinition[] {
  const csharp = { pluginId: 'lydius.csharp', pluginName: 'C# rules', parameters: [] };
  return [
    {
      id: 'sca/vulnerable-dependency',
      kind: 'Sca',
      name: 'Vulnerable dependency',
      description: 'Packages with a known advisory.',
      severity: null,
      helpUri: 'https://osv.dev/',
      pluginId: null,
      pluginName: null,
      group: null,
      parameters: [],
    },
    {
      ...csharp,
      id: 'csharp/sql-injection',
      group: 'Injection',
      kind: 'Sast',
      name: 'SQL injection',
      description: 'SQL built from strings.',
      severity: 'High',
      helpUri: 'https://cwe.mitre.org/data/definitions/89.html',
    },
    {
      ...csharp,
      id: 'csharp/weak-hash',
      group: 'Cryptography',
      kind: 'Sast',
      name: 'Weak hash algorithm',
      description: 'MD5 and SHA-1.',
      severity: 'Medium',
      helpUri: null,
    },
    {
      ...csharp,
      id: 'csharp/cyclomatic-complexity',
      group: 'Maintainability',
      kind: 'Sast',
      name: 'Cyclomatic complexity',
      description: 'Methods with too many paths.',
      severity: 'Low',
      helpUri: null,
      parameters: [
        {
          name: 'max',
          type: 'Integer',
          label: 'Maximum cyclomatic complexity',
          description: 'The highest cyclomatic complexity a method may have.',
          default: 15,
          minimum: 1,
          maximum: 1000,
          options: null,
        },
      ],
    },
    {
      ...csharp,
      id: 'csharp/cognitive-complexity',
      group: 'Maintainability',
      kind: 'Sast',
      name: 'Cognitive complexity',
      description: 'Methods whose control flow is hard to read.',
      severity: 'Low',
      helpUri: null,
      enabledByDefault: false,
      parameters: [
        {
          name: 'max',
          type: 'Integer',
          label: 'Maximum cognitive complexity',
          description: 'The highest cognitive complexity a method may have.',
          default: 15,
          minimum: 1,
          maximum: 1000,
          options: null,
        },
      ],
    },
    {
      id: 'secret/jwt',
      kind: 'Secret',
      name: 'JSON Web Token',
      description: 'Signed JSON Web Tokens.',
      severity: 'Medium',
      helpUri: null,
      pluginId: 'lydius.secrets',
      pluginName: 'Secrets',
      group: null,
      parameters: [],
    },
  ];
}
