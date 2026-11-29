# Security Policy

## Supported versions

Security fixes are provided for the latest `1.2.x` release. Older releases are
not supported; please upgrade before reporting an issue.

## Reporting a vulnerability

Report vulnerabilities privately through GitHub Security Advisories:

https://github.com/sorethe/gamepad-overlay/security/advisories/new

Do not open a public issue for a suspected vulnerability. Include the affected
version, Windows version, reproduction steps, and the potential impact. You can
expect a best-effort response in the advisory thread; there is no guaranteed
response time or bug bounty.

## Scope

GamepadOverlay is a local Windows desktop application. It reads XInput
controller state and renders an always-on-top overlay. It never makes network
requests, never collects or sends remote telemetry, and does not include an
updater or contact a remote service. The optional local telemetry dashboard can
store XInput-derived session files under `%APPDATA%\GamepadOverlay\sessions`
when enabled.

In scope:

- Unsafe handling of local files, including `%APPDATA%\GamepadOverlay\settings.json`,
  appearance profiles, and telemetry session files under
  `%APPDATA%\GamepadOverlay\sessions`.
- Privilege, persistence, or installer issues caused by this project's code or
  packaging.
- Vulnerabilities in shipped dependencies that affect GamepadOverlay.

Out of scope:

- Hooking, process injection, anti-cheat bypasses, or overlay behavior inside
  protected processes. These techniques are not part of the app.
- Vulnerabilities in Windows, graphics drivers, third-party game or controller
  software, or modified builds not produced by this repository.
- Issues that require an already-compromised Windows account or physical access
  to the machine.
