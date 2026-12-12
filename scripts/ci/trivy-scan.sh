#!/usr/bin/env bash
# Scans local Docker images with Trivy and reports the result: the table in the log, the counts and a collapsible
# report in the job summary, and a warning annotation when there are critical vulnerabilities with a fix available.
# Report only: it never fails because of what it finds (a CVE published in a base image shouldn't block unrelated work).
#
# When TRIVY_REPORT_DIR is set, the full JSON report of each image (every severity) is copied there as <image>.json,
# for `lydius scan --trivy` to read (ADR 0065).
#
# Usage: TRIVY=<trivy image reference> trivy-scan.sh <image>...
# Needs docker, jq, and RUNNER_TEMP (and GITHUB_STEP_SUMMARY, when it should write a summary).
set -euo pipefail

: "${TRIVY:?Set TRIVY to the Trivy image reference}"
: "${RUNNER_TEMP:?RUNNER_TEMP is not set}"
summary="${GITHUB_STEP_SUMMARY:-/dev/null}"
cache="$RUNNER_TEMP/trivy"
mkdir -p "$cache"

trivy() {
  docker run --rm -v /var/run/docker.sock:/var/run/docker.sock -v "$cache:/cache" "$TRIVY" \
    image --cache-dir /cache --scanners vuln --ignore-unfixed --no-progress "$@"
}

echo "### Vulnerability scan (fixable, high and critical)" >> "$summary"
for image in "$@"; do
  # ghcr.io/owner/lydius:edge -> lydius
  name=${image##*/}
  name=${name%%:*}
  trivy --severity HIGH,CRITICAL --format table --output "/cache/$name.txt" "$image"
  trivy --format json --output "/cache/$name.json" --skip-db-update "$image"
  # Trivy runs as root, so its reports are not readable by this user otherwise.
  sudo chmod -R a+r "$cache"
  cat "$cache/$name.txt"
  counts=$(jq -r '[.Results[]?.Vulnerabilities[]?] | "\(map(select(.Severity == "CRITICAL")) | length) \(map(select(.Severity == "HIGH")) | length)"' "$cache/$name.json")
  read -r critical high <<< "$counts"
  if [ "$critical" -gt 0 ]; then
    echo "::warning title=Vulnerability scan ($name)::$critical critical vulnerabilities with a fix available (see the job summary)"
  fi
  {
    echo "**$name**: **$critical** critical, **$high** high"
    if [ $((critical + high)) -gt 0 ]; then
      echo; echo '<details><summary>Report</summary>'; echo; echo '```'; cat "$cache/$name.txt"; echo '```'; echo '</details>'
    fi
    echo
  } >> "$summary"
  if [ -n "${TRIVY_REPORT_DIR:-}" ]; then
    mkdir -p "$TRIVY_REPORT_DIR"
    cp "$cache/$name.json" "$TRIVY_REPORT_DIR/$name.json"
  fi
done
