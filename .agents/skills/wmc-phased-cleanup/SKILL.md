---
name: wmc-phased-cleanup
description: Executes strictly form-only, zero-logic-change phased cleanup for WinMemoryCleaner (WMC) (SPDX headers, brace whitespace cleanup, comments/XML doc pruning, alphabetical member and using ordering, Microsoft C# convention normalization, and .csproj alignment) without altering runtime behavior. Use when cleaning legacy code or fixing style/analyzer warnings. Trigger with "cleanup", "phased cleanup", "sort members", "remove comments", "xml docs", "file header", or "normalize style".
license: GPL-3.0-only
metadata:
  author: IgorMundstein
  version: "2.3"
---

# WinMemoryCleaner (WMC) Phased Cleanup

Execute deterministic, form-only refactoring in isolated phases with zero behavioral diff.

`Protected Surfaces` in `AGENTS.md` overrides this skill. Pass it, and the origin of the request, to any skill or agent you call.

## Mandatory Procedure
1. **Phase 0 — Baseline:** Confirm `git status`, build `src/WinMemoryCleaner.sln` (elevated shell if `CI != true`) with zero warnings/errors, and run the full NUnit 2.6.4 suite to establish a green baseline. Pause after every phase for manual review and commit.
2. **Phase 1 — Headers, Whitespace, and Comments:**
   - Ensure every `.cs` file starts with the exact SPDX `file_header_template` defined in `.editorconfig` (`IDE0073`).
   - Keep inline comments only when explaining non-obvious *why* (Win32/NTAPI contracts, privilege tokens, OS quirks, or static initialization order).
   - Remove blank lines immediately after `{`, immediately before `}`, and consecutive blank lines left over from removed `#region` blocks.
   - Remove redundant `/// <summary>` and `// Arrange` / `// Act` / `// Assert` / `// Step` noise across `src/Core/`, `src/Test/` (`ConverterTests.cs`, `IntegrationTests.cs`), and remaining folders after verifying `<DocumentationFile>` is absent in `src/WinMemoryCleaner.csproj`.
3. **Phase 2 — Alphabetical Ordering:**
   - Keep `<Compile>`, `<Page>`, and `<EmbeddedResource>` entries sorted alphabetically inside `src/WinMemoryCleaner.csproj` (fixing out-of-order entries such as `IJsonSerializable.cs`, `SupportViewModel.cs`, and `SupportWindow.xaml*`).
   - Order `using` directives alphabetically per `.editorconfig`.
   - Preserve intentional static field initialization order where runtime order matters (`Constants.cs`, `Localizer.cs`, `Settings.cs`, `Themer.cs`).
   - Within types, preserve `#region` boundaries and sort members alphabetically inside consistent groups (fields, constructors, properties, commands, methods).
4. **Phase 3 — Microsoft Convention Normalization:**
   - Apply Microsoft naming (`PascalCase` types/public members/constants, `_camelCase` private fields) and `.editorconfig` rules strictly within `<LangVersion>` in `src/WinMemoryCleaner.csproj`.
   - Do not apply `IDE0040` to `interface` members or C# 6/7 expression-bodied syntax while `<LangVersion>` is `4`.
   - Never alter localization JSON values or UTF-8 (no BOM) encoding; only sort JSON keys alphabetically when explicitly confirmed.
   - Stop and request approval before renaming any public symbol bound to XAML, CLI flags, registry keys, JSON localization keys, or test fixtures (such as `ThemeManagerTests` vs. `Themer.cs`, or adding `[TestFixture]` to `HelperTests`).
5. **Phase 4 — Verification Gate:** After every phase, rebuild `src/WinMemoryCleaner.sln` cleanly, run the full NUnit suite in `src/Test/`, confirm zero coverage regression, and list touched files concisely.

## Non-Negotiable Rules
- Never alter runtime logic, public contracts, SPDX headers, or test assertions during cleanup phases.
- Never run `git commit` or bundle multiple phases into one unreviewed edit batch.
