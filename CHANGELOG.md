# Changelog

## [2.5.0](https://www.github.com/James-LG/AutoCursorLock/compare/v2.4.0...v2.5.0) (2026-12-16)


### Features

* add games by choosing their executable ([40bdfe8](https://www.github.com/James-LG/AutoCursorLock/commit/40bdfe879668f8faffd012476ede154c0860fb4e)), closes [#38](https://www.github.com/James-LG/AutoCursorLock/issues/38)
* detect and lock Microsoft Store (UWP) apps ([1b5e9f0](https://www.github.com/James-LG/AutoCursorLock/commit/1b5e9f01867a32fff758e2392d4aba1945139576))
* show package logos for Microsoft Store apps ([df27e6f](https://www.github.com/James-LG/AutoCursorLock/commit/df27e6f5e79495fd8833dc9be7f455e1fd3fac30))


### Bug Fixes

* address PR review on Store app listing, process lookup and icon loading ([63ecae0](https://www.github.com/James-LG/AutoCursorLock/commit/63ecae0669fa0b4470f149599a2d582a4fd8e73b))
* keep the lock after alt-tabbing back into a game ([9a26f46](https://www.github.com/James-LG/AutoCursorLock/commit/9a26f468cb0a6c22dcfbe2d06e7900b2607a06af))
* lock the cursor to the window's content area ([b87016d](https://www.github.com/James-LG/AutoCursorLock/commit/b87016db994f9e348f65c7b48483977095bc5bc9)), closes [#39](https://www.github.com/James-LG/AutoCursorLock/issues/39)
* match a Store app's own executable when resolving its frame ([e9294b3](https://www.github.com/James-LG/AutoCursorLock/commit/e9294b3b6603a9e689d1e3b7d46fb24085bbbca0))
* only re-clip when a game's clip lets the cursor escape ([b8b9e2e](https://www.github.com/James-LG/AutoCursorLock/commit/b8b9e2e7a4beec609e6a231ffc31d8b753abd9bd))
* read process image paths longer than 1024 characters ([13c4489](https://www.github.com/James-LG/AutoCursorLock/commit/13c44895079500ef57b4d1e44496c4ae85b74ea4))

## [2.4.0](https://www.github.com/James-LG/AutoCursorLock/compare/v2.3.1...v2.4.0) (2026-12-02)


### Features

* add optional toggle sound and remember main window position ([46ebfc1](https://www.github.com/James-LG/AutoCursorLock/commit/46ebfc1ef647d69bd6431b5fcf4e4b0f799f3d7a))
* play different sounds for locking and unlocking ([4769e60](https://www.github.com/James-LG/AutoCursorLock/commit/4769e60f0f6b64b8414d9aae37660f0310dcb8b7))
* remember app lock settings window position ([d8ad281](https://www.github.com/James-LG/AutoCursorLock/commit/d8ad281cfc3c99323068aecdab83be20eaf59d46))


### Bug Fixes

* address Copilot review feedback on window placement and sound player ([5d0f638](https://www.github.com/James-LG/AutoCursorLock/commit/5d0f6385043b831615da9c8947e3425dc99435ab))
* keep maximized state when restoring from tray and closing dialogs ([583a23a](https://www.github.com/James-LG/AutoCursorLock/commit/583a23a4e3447a8406b632779fe603f429128f6b))
* re-check the cursor lock after an app gains focus ([43880b4](https://www.github.com/James-LG/AutoCursorLock/commit/43880b42e2a722198478a0dfa89b5be4cb8138a4))
* use the Speech On/Off sounds for the lock toggle ([ce42901](https://www.github.com/James-LG/AutoCursorLock/commit/ce4290123cba345cb07e959340512b03a0660ad7))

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
