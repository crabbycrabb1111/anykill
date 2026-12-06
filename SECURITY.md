# Security policy

## Supported versions

| Version | Supported |
|---|---|
| 1.1.x | Yes |
| 1.0.x | No |

## Reporting a vulnerability

Please do **not** open a public issue for security problems.

Use GitHub's private vulnerability reporting:

https://github.com/crabbycrabb1111/anykill/security/advisories/new

Include:

- A description of the issue and its impact.
- Steps to reproduce, if possible.
- The KillAny version and Windows build.
- Relevant log lines from `%LOCALAPPDATA%\KillAny\killany.log`.

You will receive an acknowledgement as soon as possible. Please allow time for
a fix before disclosing the issue publicly.

## Scope

KillAny is a local Windows utility that:

- Runs elevated and enables `SeDebugPrivilege`.
- Terminates AnyDesk processes and stops its service.
- Plays local media in a fullscreen overlay.
- Does not connect to the network, install a driver, or persist across reboots.

Reports about the intentional AnyDesk termination behavior are out of scope.
Reports about privilege escalation, arbitrary code execution, path traversal in
media/config handling, or unintended network activity are in scope.
