# Changelog

### [2.3.1](https://www.github.com/James-LG/AutoCursorLock/compare/v2.3.0...v2.3.1) (2026-11-30)


### Bug Fixes

* bring window to foreground when restoring from tray ([5bdbf23](https://www.github.com/James-LG/AutoCursorLock/commit/5bdbf2373dc9fa62f5b0d745432cca2889805b3b))
* ensure window handle exists before restoring from tray ([2071549](https://www.github.com/James-LG/AutoCursorLock/commit/2071549df8b5cbd1bcb4d0292237e03d6cdb2d0d))

## [2.3.0](https://www.github.com/James-LG/AutoCursorLock/compare/v2.2.1...v2.3.0) (2026-11-29)


### Features

* Minimize to Tray (Hide from Taskbar) [#42](https://www.github.com/James-LG/AutoCursorLock/issues/42) ([ff7357b](https://www.github.com/James-LG/AutoCursorLock/commit/ff7357b44ad9788afde99890063c705739ebc958))

### [2.2.1](https://www.github.com/James-LG/AutoCursorLock/compare/v2.2.0...v2.2.1) (2025-02-14)


### Bug Fixes

* Default log level to info and add setting to change it ([c1e8d92](https://www.github.com/James-LG/AutoCursorLock/commit/c1e8d9220632cf34828b637103a59be6a4a54a25)), closes [#32](https://www.github.com/James-LG/AutoCursorLock/issues/32)

## [2.2.0](https://www.github.com/James-LG/AutoCursorLock/compare/v2.1.0...v2.2.0) (2024-12-28)


### Features

* Add option to reapply lock on a timer ([3196602](https://www.github.com/James-LG/AutoCursorLock/commit/3196602fc1c8106a945d2bc6cc3b77a16176ff37))
* Option to start AutoCursorLock when Windows starts ([0a0b108](https://www.github.com/James-LG/AutoCursorLock/commit/0a0b108606d54f0b2d56acfefd8146c16c0723b8)), closes [#27](https://www.github.com/James-LG/AutoCursorLock/issues/27)

## [2.1.0](https://www.github.com/James-LG/AutoCursorLock/compare/v2.0.2...v2.1.0) (2024-10-27)


### Features

* Add per-application margin settings ([aa83955](https://www.github.com/James-LG/AutoCursorLock/commit/aa8395529726df285ba01821cdfb3e7ae05a2b97))

### [2.0.2](https://www.github.com/James-LG/AutoCursorLock/compare/v2.0.1...v2.0.2) (2024-09-19)


### Bug Fixes

* **ci:** Fix archive path ([528bb78](https://www.github.com/James-LG/AutoCursorLock/commit/528bb78c1ac5bf0bb01317b2234f497700fe675d))
* Handle permission errors when getting process modules ([af4a3c6](https://www.github.com/James-LG/AutoCursorLock/commit/af4a3c6fafcec11dd1d148d1ac5bccba13626fb2))

### [2.0.1](https://www.github.com/James-LG/AutoCursorLock/compare/v2.0.0...v2.0.1) (2024-08-22)


### Bug Fixes

* Return default user settings if file not found ([c0c38d9](https://www.github.com/James-LG/AutoCursorLock/commit/c0c38d96de3b6900e7af00dbd2adbaef2c03eb56))

## [2.0.0](https://www.github.com/James-LG/AutoCursorLock/compare/v1.1.2...v2.0.0) (2024-08-22)


### ⚠ BREAKING CHANGES

* Two modifier keys can be used for hotkeys

### Features

* Support locking to monitor ([0350a01](https://www.github.com/James-LG/AutoCursorLock/commit/0350a017d1f2a91514f9ca6f748c35e343f22142))
* Two modifier keys can be used for hotkeys ([ba72e0b](https://www.github.com/James-LG/AutoCursorLock/commit/ba72e0b783e9a6f506df43fd549243bbcdda7f0a))


### Bug Fixes

* **ci:** Fix dotnet commands in desktop build ([49607b8](https://www.github.com/James-LG/AutoCursorLock/commit/49607b88795c6bdbd4f7dff8dff98c5014be00c9))

### [1.1.2](https://www.github.com/James-LG/AutoCursorLock/compare/v1.1.1...v1.1.2) (2024-04-15)


### Bug Fixes

* Improve error handling when loading user settings ([fa54c5b](https://www.github.com/James-LG/AutoCursorLock/commit/fa54c5b4f765235d4d7e59d3a64bf5d22d776851))

### [1.1.1](https://www.github.com/James-LG/AutoCursorLock/compare/v1.1.0...v1.1.1) (2021-04-28)


### Bug Fixes

* Refreshing no longer duplicates processes ([549cb8f](https://www.github.com/James-LG/AutoCursorLock/commit/549cb8fff9e9eb0d35557a5174d5176db495e8d8))

## [1.1.0](https://www.github.com/James-LG/AutoCursorLock/compare/v1.0.0...v1.1.0) (2021-01-26)


### Features

* Hotkey remapping and status indicators ([13fd803](https://www.github.com/James-LG/AutoCursorLock/commit/13fd803a81e9a1cc72db773242d8f8d913482c62))

## 1.0.0 (2021-01-25)


### Features

* About window ([b03ee24](https://www.github.com/James-LG/AutoCursorLock/commit/b03ee24726dca1a1ca51ce02bfda1a71a3c040b4))
* Minimize to tray and general clean up ([422d301](https://www.github.com/James-LG/AutoCursorLock/commit/422d301d5e2837eaa7bed2b725bb460fb142cfb6))
* Refresh process button ([ef4615e](https://www.github.com/James-LG/AutoCursorLock/commit/ef4615e47b8dc693b4f66358f92c816deddad969))
* UI to select processes to lock on ([9f62499](https://www.github.com/James-LG/AutoCursorLock/commit/9f62499f6ec9043c2064da4ea8cbf41772b7701c))
