# Dependency Audit Summary — 2025-10-14

Scope: Full repository (D:\Projects\HdrSwitcher)

This audit inspects all dependency managers present in the repository and summarizes vulnerabilities and available updates. It also highlights potential major-version changes to be batched and notes possible breaking changes when applicable.

## Tooling and method
- Source of truth: NuGet PackageReference in csproj files (no other package managers detected).
- Commands executed on 2025-10-14 17:29 (local):
  - dotnet list "HdrSwitcher.sln" package --vulnerable
  - dotnet list "HdrSwitcher.sln" package --outdated
- NuGet feed: https://api.nuget.org/v3/index.json

## Package managers detected
- NuGet (MSBuild PackageReference)
- No packages.config, Directory.Packages.props, package.json/yarn.lock/pnpm-lock.yaml, or other managers detected.

## Project: HdrSwitcher/HdrSwitcher.csproj (TargetFramework: net9.0-windows)
Current direct package dependencies:
- Microsoft.Windows.CsWin32 0.3.205
- Vanara.PInvoke.Gdi32 4.2.1
- Vanara.PInvoke.User32 4.2.1

### Vulnerabilities
- No vulnerable packages found by dotnet list package --vulnerable.

### Updates available
- dotnet list package --outdated reported no available updates for the above packages.

| Package | Current | Latest | Update Type | Notes |
|---|---:|---:|---|---|
| Microsoft.Windows.CsWin32 | 0.3.205 | 0.3.205 | — | No newer version reported.
| Vanara.PInvoke.Gdi32 | 4.2.1 | 4.2.1 | — | No newer version reported.
| Vanara.PInvoke.User32 | 4.2.1 | 4.2.1 | — | No newer version reported.

### Potential major updates to batch/skip
- None detected at this time. If new majors appear later, they should be batched and reviewed for breaking changes:
  - Vanara.PInvoke.* major changes may adjust P/Invoke signatures, enum/struct shape, or constants requiring code updates.
  - CsWin32 generator updates may change generated symbol shapes/namespaces or require tweaks to NativeMethods.txt and unsafe code usage.

## Notes on breaking changes (general guidance)
- P/Invoke libraries (Vanara) major updates can rename fields, adjust layouts, or change marshalling behavior.
- CsWin32 updates may modify generated API surface or attributes; verify generated code under obj/ when updating.

## Recommendations / Next steps
1) No action required now: dependencies are up-to-date with no known vulnerabilities.
2) Optional: establish a lightweight test baseline so we can safely apply future patch/minor updates automatically when they appear.
   - The repository does not currently include tests; see README for a minimal MSTest scaffolding example.
3) Monitoring: Re-run this audit periodically or enable Dependabot/Renovate to surface updates and advisories.

## Ask
Would you like me to:
- Set up the temporary MSTest project (as outlined in README) to create a baseline test run, and
- Automatically apply patch/minor updates when available and re-run tests/build to confirm nothing breaks?

If yes, I’ll add the test project, wire it into the solution, run dotnet test, and proceed to upgrade eligible packages (skipping majors), then regenerate this audit.
