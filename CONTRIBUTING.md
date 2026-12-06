# Contributing to KillAny

Thanks for taking the time to improve KillAny.

## Before you start

- Use the issue tracker for bugs and feature ideas.
- Report security issues privately via [SECURITY.md](SECURITY.md).
- Keep changes focused. A pull request should solve one problem.

## Development setup

Requirements:

- Windows 10 or 11
- .NET 10 SDK
- A local AnyDesk installation is **not** required for building.

Build:

```powershell
dotnet build KillAny.csproj -c Release
```

Run only when you are ready for a real fullscreen sequence and a real AnyDesk
termination. The executable requests administrator rights.

## Pull requests

1. Fork the repository and create a branch.
2. Make your change, keeping the existing C#/WPF style.
3. Build with zero warnings and errors.
4. Describe what changed and how you tested it.
5. Do not include personal media, logs, build output, or credentials.

## Media contributions

Default media must be original or clearly licensed for redistribution (CC0,
public domain, or an equivalent license). Include the source and license in the
pull request. Do not submit copyrighted footage or audio you do not own.

## Code style

- English comments and user-facing strings.
- Nullable reference types enabled.
- Prefer small, readable methods over clever abstractions.
- Do not add dependencies unless they are necessary and well maintained.

## License

By contributing, you agree that your contribution is licensed under the MIT
License used by this project.
