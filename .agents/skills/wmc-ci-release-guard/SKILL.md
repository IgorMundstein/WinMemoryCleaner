---
name: wmc-ci-release-guard
description: Protects WinMemoryCleaner (WMC) .github/ governance files, GitHub Actions workflows, SignPath code signing, official executable authenticity, antivirus/security scanner submissions, package managers, and docs/ synchronization. Use when editing .github/*, README.md, CHANGELOG.md, docs/*, AGENTS.md, .agents/*, or preparing releases and pull requests. Trigger with "ci", "workflow", "release", "signpath", "signature", "virustotal", "security", "dependabot", "docs", "template", "winget", or "chocolatey".
license: GPL-3.0-only
metadata:
  author: IgorMundstein
  version: "2.3"
---

# WinMemoryCleaner (WMC) CI, Security, and Multi-Layer Guard

Enforce pipeline safety, SignPath authenticity guarantees, security hygiene, and cross-layer consistency across `.github/`, `docs/`, and root metadata.

`Protected Surfaces` in `AGENTS.md` overrides this skill. Pass it, and the origin of the request, to any skill or agent you call.

## Cross-Layer Sync Checklist
- `.github/CODE_OF_CONDUCT.md` and `.github/FUNDING.yml`: Preserve formatting and valid links; do not alter unless explicitly requested.
- `CONTRIBUTING.md` and `.github/PULL_REQUEST_TEMPLATE.md`: Keep target branch names, Administrator build notes, test commands, and coverage expectations aligned with `.github/workflows/ci.yml`.
- `.github/ISSUE_TEMPLATE/`: Keep OS/version dropdowns, official signed-binary checks, and diagnostic fields in `bug_report.yml`, `feature_request.yml`, `question.yml`, `translation_request.yml`, and `config.yml` aligned with the active target framework and supported OS matrix.
- `.github/SECURITY.md` and `.github/dependabot.yml`: Keep supported versions, SignPath digital signature verification instructions, vulnerability reporting rules, and automated dependency scan scopes current.
- `CHANGELOG.md` and `README.md`: Reflect breaking changes, CLI options, framework/OS requirements, official signed release links, and badges accurately.
- `docs/`: Sync `docs/index.html`, `docs/assets/images/` (including `digital-signature.png`), `docs/scripts/WMC-RESET-SETTINGS.reg`, and `docs/sitemap.xml` whenever settings, registry keys, screenshots, or supported OS change.

## Mandatory Procedure
1. Inspect live Git branches (`git branch -a`) and read the exact `on:` triggers in `.github/workflows/ci.yml` and `.github/workflows/release.yml` before proposing branch targets; flag any mismatch against `CONTRIBUTING.md`.
2. Ensure documentation and AI-config edits (`AGENTS.md`, `.agents/**`, `README.md`, `CHANGELOG.md`, `docs/**`) are excluded via `paths-ignore` or job conditions from triggering SignPath production signing, malware scanners, or package publishing.
3. Preserve `CI=true` handling for `CheckAdministrator` and `EnsureNet40ReferenceAssemblies`, strong-name signing (`src/WinMemoryCleaner.snk`), SignPath.io verification policies, CodeQL manual MSBuild analysis, dependency submission, and NUnit 2.6.4 execution across CI and release workflows.
4. Synchronize `chocolatey.yml`, `verify-and-test-packages.yml`, and `winget.yml` whenever version format, binary names, CLI flags, or target frameworks change.
5. List the exact blast radius of affected workflows before modifying any trigger, permission block, or security scanner step.
6. Leave all edits unstaged in the working tree for manual review.

## Security and Anti-Malware Guardrails
- Never commit secrets, API keys, or unsigned release artifacts into the repository.
- Never weaken `permissions:` blocks, disable `codeql.yml` / `analyze-dependencies.yml` / `dependency-submission.yml`, or bypass SignPath code-signing verification.
- Pin third-party GitHub Actions to commit SHAs or verified major tags consistent with repository policy and `dependabot.yml`.
- Preserve CodeQL manual MSBuild steps in `codeql.yml` so static analysis never falls into an empty-build failure.
- Preserve deterministic, reproducible, SignPath-signed release pipelines so `virus-total.yml`, `hybrid-analysis.yml`, `microsoft-security-intelligence.yml`, and `microsoft-security-response-center.yml` remain verifiable and clean of tampering or false positives.

## Workflow Inventory
- Build and Security Analysis: `analyze-dependencies.yml`, `ci.yml`, `codeql.yml`, `dependency-submission.yml`, `validate-repository.yml`
- Documentation and Automation: `auto-approve.yml`, `github-pages.yml`, `sync-docs-to-develop.yml`
- Malware Scanner Submissions: `hybrid-analysis.yml`, `microsoft-security-intelligence.yml`, `microsoft-security-response-center.yml`, `virus-total.yml`
- Packaging and Verification: `chocolatey.yml`, `verify-and-test-packages.yml`, `winget.yml`
- Release and Signing: `beta-release.yml`, `release.yml`, `release-changelog.yml`, `release-images.yml`
