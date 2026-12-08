import { DependencyItem } from '../features/projects/models/dependency.model';
import { AnalysisSummary } from '../models/analysis.model';
import { RuleDefinition } from '../features/rules/models/rule.model';
import { CurrentUser } from '../models/session.model';

/** Builds an analysis summary for specs; override what the test cares about. */
export function analysisSummary(overrides: Partial<AnalysisSummary> = {}): AnalysisSummary {
  return {
    id: 'a1',
    branchId: 'b1',
    branchName: 'main',
    commitSha: '0123456789abcdef',
    createdAt: '2026-11-30T10:00:00Z',
    gate: 'Passed',
    gateReason: 'No new critical or high issues.',
    newIssues: 0,
    existingIssues: 3,
    fixedIssues: 0,
    dismissedIssues: 0,
    baselineAnalysisId: null,
    mergeRequestId: null,
    targetBranch: null,
    mergeRequestTitle: null,
    mergeRequestUrl: null,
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
    overview: { hiddenProjects: [] },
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
      parameters: [],
    },
    {
      ...csharp,
      id: 'csharp/sql-injection',
      kind: 'Sast',
      name: 'SQL injection',
      description: 'SQL built from strings.',
      severity: 'High',
      helpUri: 'https://cwe.mitre.org/data/definitions/89.html',
    },
    {
      ...csharp,
      id: 'csharp/weak-hash',
      kind: 'Sast',
      name: 'Weak hash algorithm',
      description: 'MD5 and SHA-1.',
      severity: 'Medium',
      helpUri: null,
    },
    {
      ...csharp,
      id: 'csharp/complexity',
      kind: 'Sast',
      name: 'Complexity',
      description: 'Methods with too many paths or hard-to-read control flow.',
      severity: 'Low',
      helpUri: null,
      parameters: [
        {
          name: 'calculation',
          type: 'Choice',
          label: 'Calculation',
          description: 'How complexity is calculated.',
          default: 'Cyclomatic',
          minimum: null,
          maximum: null,
          options: ['Cyclomatic', 'Cognitive'],
        },
        {
          name: 'max',
          type: 'Integer',
          label: 'Maximum complexity',
          description: 'The highest complexity a method may have.',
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
      parameters: [],
    },
  ];
}
