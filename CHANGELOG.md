# Changelog

All notable changes to KillAny are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/).

## [1.1.0] - 2026-12-07

### Added

- Original stock video and SFX defaults, generated specifically for KillAny.
- Full C#/WPF source inside every release package under `source\`.
- GitHub repository documentation, issue templates, and CI/release workflows.
- SHA-256 checksums for release archives.

### Changed

- All source comments, user-facing messages, and documentation are now English.
- Default media is now configurable stock content instead of personal media.
- Package README explains antivirus heuristics and how to audit the source.

### Fixed

- Clearer Win32 and service error messages in logs.

## [1.0.0] - 2026-12-06

### Added

- Initial release.
- Silent background startup with no window, tray icon, or taskbar entry.
- Global trigger and exit hotkeys.
- Fullscreen, multi-monitor, topmost media overlay with input blocking.
- Audio-timed sequence with video looping and last-frame hold.
- AnyDesk process termination and service stop with repeated sweeps.
- JSON settings and local logging.
