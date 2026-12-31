# Contributing to Windows Memory Cleaner

Thank you for your interest in contributing! Contributions are what make the open-source community such a great place to learn, inspire, and create. Here is how you can help.

---

## How Can I Contribute?

We use GitHub Issues to track all bugs, feature requests, and questions. Please use the appropriate template for your submission.

### Reporting Bugs

If you have found a bug, please use the **[Bug Report](.github/ISSUE_TEMPLATE/bug_report.yml)** template (or open an issue from GitHub). Be sure to include:
- Your application and Windows version.
- Steps to reproduce the issue.
- A clear description of the expected and actual behavior.

### Suggesting Enhancements

Have an idea for a new feature or an improvement? Use the **[Feature Request](.github/ISSUE_TEMPLATE/feature_request.yml)** template and describe:
- The problem you are trying to solve.
- Your proposed solution.

### Submitting Translations

To add a new translation or update an existing one, please use the **[Translation Request](.github/ISSUE_TEMPLATE/translation_request.yml)** template.

### Asking Questions

If you have a question about the project, please use the **[Question](.github/ISSUE_TEMPLATE/question.yml)** template.

---

## Pull Requests

1. **Fork** the repo and create your branch from `develop`.
2. If you have added code that should be tested, please add tests.
3. Build and run unit tests on Windows with MSBuild and `vstest.console.exe`:
   - `.github\scripts\invoke-build-and-test.ps1`: builds and runs the `Test` configuration, then builds `Release` and checks that it has no test code and no unlisted native call
   - `.github\scripts\invoke-build-and-test.ps1 -SkipRestore -SkipTests`: only builds and checks `Release` (pass `-SkipRestore` only when `src\packages` is already populated)
   - Optional GNU Make wrapper (requires `make.exe` in `PATH`): `make build` / `make test`
   - Only the `Test` configuration contains the tests. There, the fakes in `src\Test\Fakes` replace native calls, the registry, and the event log, so a test run does not change your PC. New code that reaches the PC needs its fake in the same pull request.
4. Fill out the PR template and link any related issues.

### Coding Standards

- Follow [Microsoft C# coding conventions](https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions), `.editorconfig`, and `AGENTS.md`.
- Write clear and concise commit messages.

### Code of Conduct

Please review our [Code of Conduct](.github/CODE_OF_CONDUCT.md) if present, or repository conduct guidelines.

### Security

If you discover a potential security vulnerability, please see our [Security Policy](.github/SECURITY.md) if present.

### License

By contributing, you agree that your contributions will be licensed under the [GPL-3.0 License](LICENSE).

---

Thank you for helping make it better!
