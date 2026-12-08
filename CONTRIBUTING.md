# Contributing to UrsDBEngine

Thanks for helping improve this learning project. Small pull requests are especially useful for students and first-time contributors.

## Before you start

1. Read the [README](README.md) and relevant guide in `docs\`.
2. For a substantial feature, open an issue first so the supported SQL and design can be agreed on.
3. Do not describe a feature as supported until it works and has tests.

## Local setup

Install the .NET 10 SDK, then run these commands from the repository root:

```powershell
dotnet restore UrsDBEngine.slnx
dotnet build UrsDBEngine.slnx
dotnet test UrsDBEngine.slnx
```

## Pull request checklist

- Keep changes focused and follow existing naming and formatting.
- Add unit or integration tests for new behavior and relevant edge cases.
- Update the README feature matrix, applicable docs, and executable SQL examples when SQL support changes.
- Keep examples compatible with the implemented parser.
- Explain limitations or compatibility changes clearly.
- Do not add generated database files, secrets, or fabricated screenshots.

## Reporting issues

Use the bug report or feature request form under `.github\ISSUE_TEMPLATE\`. Include the exact command, expected result, actual result, and .NET SDK version when relevant.

By contributing, you agree that your contributions are offered under the project's MIT License.
