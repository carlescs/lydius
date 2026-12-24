/** A CI service the first-scan steps have a ready-made configuration for. */
export type CiService = 'github' | 'gitlab' | 'azure' | 'other';

export interface CiSnippet {
  readonly id: CiService;
  readonly label: string;
  /** Where the snippet goes. */
  readonly file: string;
  /** Where the project's token goes, after "Save the project's token as". */
  readonly tokenPlace: string;
  readonly code: string;
}

/** Stands for the NuGet feed the CLI is installed from, which only the team knows. */
export const FEED_PLACEHOLDER = 'https://your.feed/v3/index.json';

const INSTALL = `dotnet tool install --global Lydius.Cli --add-source ${FEED_PLACEHOLDER}`;

/** The configurations of the README's Scanning section, for this server and project. Keep both in step. */
export function ciSnippets(serverUrl: string, mainBranch: string): readonly CiSnippet[] {
  return [
    {
      id: 'github',
      label: 'GitHub Actions',
      file: '.github/workflows/lydius.yml',
      tokenPlace: 'the repository secret LYDIUS_TOKEN',
      code: `name: Lydius
on:
  push:
    branches: ['${mainBranch}']
  pull_request:
permissions:
  contents: read
  checks: write          # the check run
  pull-requests: write   # the comments
jobs:
  lydius:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with: { dotnet-version: 11.0.x }
      - run: ${INSTALL}
      - run: lydius scan --path .
        env:
          LYDIUS_SERVER_URL: ${serverUrl}
          LYDIUS_TOKEN: \${{ secrets.LYDIUS_TOKEN }}
          GITHUB_TOKEN: \${{ secrets.GITHUB_TOKEN }}
`,
    },
    {
      id: 'gitlab',
      label: 'GitLab CI',
      file: '.gitlab-ci.yml',
      tokenPlace: 'the masked CI/CD variable LYDIUS_TOKEN',
      code: `lydius:
  image: mcr.microsoft.com/dotnet/sdk:11.0
  rules:
    - if: $CI_PIPELINE_SOURCE == "merge_request_event"
    - if: $CI_COMMIT_BRANCH == $CI_DEFAULT_BRANCH
  script:
    - ${INSTALL}
    - ~/.dotnet/tools/lydius scan --path .
  variables:
    LYDIUS_SERVER_URL: ${serverUrl}
`,
    },
    {
      id: 'azure',
      label: 'Azure Pipelines',
      file: 'azure-pipelines.yml',
      tokenPlace: 'the secret pipeline variable LYDIUS_TOKEN',
      code: `trigger: ['${mainBranch}']
pool:
  vmImage: ubuntu-latest
steps:
  - task: UseDotNet@2
    inputs:
      version: 11.0.x
  - script: |
      ${INSTALL}
      ~/.dotnet/tools/lydius scan --path .
    env:
      LYDIUS_SERVER_URL: ${serverUrl}
      LYDIUS_TOKEN: $(LYDIUS_TOKEN)
      SYSTEM_ACCESSTOKEN: $(System.AccessToken)
`,
    },
    {
      id: 'other',
      label: 'Other',
      file: 'a step of your CI',
      tokenPlace: 'the secret environment variable LYDIUS_TOKEN',
      code: `${INSTALL}
lydius scan --path . --server ${serverUrl}
`,
    },
  ];
}

/** The CI service a repository most likely uses, from its address. */
export function ciServiceOf(repoUrl: string | null): CiService {
  let host: string;
  try {
    host = new URL(repoUrl ?? '').hostname;
  } catch {
    return 'github';
  }
  if (host === 'github.com') return 'github';
  if (host.split('.').includes('gitlab')) return 'gitlab';
  if (host === 'dev.azure.com' || host.endsWith('.visualstudio.com')) return 'azure';
  return 'other';
}
