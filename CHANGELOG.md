---
last_commit_released: 08991fa6654f2c70cac8662b496478daaefe9a2a
name: Fable REPL
updaters:
  - regex:
      file: src/App/Version.fs
      pattern: (?<=let Repl = ")[^"]*(?=")
---

# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## 5.3.0 - 2026-12-09

### 🚀 Features

* Show what Ctrl/Cmd+click can follow (#254) ([08991fa](https://github.com/fable-compiler/repl/commit/08991fa6654f2c70cac8662b496478daaefe9a2a))

<strong><small>[View changes on Github](https://github.com/fable-compiler/repl/compare/08e7bf5c4df6f0d732ade881abacb130451a3f1e..08991fa6654f2c70cac8662b496478daaefe9a2a)</small></strong>

## 5.2.0 - 2026-12-08

### 🚀 Features

* Adopt Fable.Ripple beta.9 / Dom beta.12 improvements ([e7ca8a8](https://github.com/fable-compiler/repl/commit/e7ca8a891ac0885cc8300be15cc1c1576d3fda03))
* Show the content of imported files (#252) ([08e7bf5](https://github.com/fable-compiler/repl/commit/08e7bf5c4df6f0d732ade881abacb130451a3f1e))

### 🐞 Bug Fixes

* Reset resize handles to their default size on double-click ([a1f92de](https://github.com/fable-compiler/repl/commit/a1f92de6f5be972df6d94ba10fe2fc009b79ad23))
* Resolve fable-library imports of inlined precompiled members ([dde1072](https://github.com/fable-compiler/repl/commit/dde107247d7380cbabf7a30d8348ca3c044c9099))

<strong><small>[View changes on Github](https://github.com/fable-compiler/repl/compare/1ae665273019a6fc0456e9adfea355879a8d2fd0..08e7bf5c4df6f0d732ade881abacb130451a3f1e)</small></strong>

## 5.1.0 - 2026-12-03

### 🚀 Features

* Rework syntax colors with the Catppuccin palette ([8296df2](https://github.com/fable-compiler/repl/commit/8296df2331393e7c232a978f4374ddd1bc885046))
* Add an editor font size setting ([1ae6652](https://github.com/fable-compiler/repl/commit/1ae665273019a6fc0456e9adfea355879a8d2fd0))

<strong><small>[View changes on Github](https://github.com/fable-compiler/repl/compare/6f241a8278cef62fa6431f2a0cd0285981e01507..1ae665273019a6fc0456e9adfea355879a8d2fd0)</small></strong>

## 5.0.1 - 2026-12-02

### 🐞 Bug Fixes

* Drop the empty full name row from local value tooltips ([6f241a8](https://github.com/fable-compiler/repl/commit/6f241a8278cef62fa6431f2a0cd0285981e01507))

<strong><small>[View changes on Github](https://github.com/fable-compiler/repl/compare/3026734c4db42070d3f96f840a3464a795d0a6ec..6f241a8278cef62fa6431f2a0cd0285981e01507)</small></strong>

## 5.0.0 - 2026-12-02

### 🏗️ Breaking changes

* Full rework of the REPL (#245) ([89f6654](https://github.com/fable-compiler/repl/commit/89f66546148005ac2790c2592b62c007f8049742))

<strong><small>[View changes on Github](https://github.com/fable-compiler/repl/compare/164d029..3026734c4db42070d3f96f840a3464a795d0a6ec)</small></strong>

## 4.3.0

### Added

* Add localization support

## 4.2.0

### Fixed

* Fix build by replacing webpack with vite

### Changed

* Set output code editor language based on target language
* Set output code editor as readonly again

## 4.1.3

* Fable 4.1.3

## 4.0.0

* Fable 4

## 4.0.0-theta-009

* Update Fable

## 4.0.0-alpha-024

* Fable 4 alpha-24

## 4.0.0-alpha-022

* Fable 4 alpha-22
* Fix JS compilation

## 4.0.0-alpha-016

* Fable 4 -alpha-016
* Save language selection and selected output tab

## 4.0.0-alpha-001

* Fable 4 alpha
* Target language selection

## 3.7.10

* Update Fable and fix typo

## 3.7.9-1

* Update Fable and metadata

## 3.7.0

* Update Fable and make repl available (with warning) on mobile

## 3.4.10

* Update Fable

## 3.4.8

* Update Fable

## 3.2.11

* Enable Fable.Repl.Lib

## 3.2.6

* Update Fable

## 3.1.15

* Update Fable
* Add sample: Undertone - Programmable music. @robertpi

## 3.1.12

* Update Fable
* Add sample: @Rickasaurus 's F# Ant Colony game to Fable. @robertpi

## 3.1.5

* Update Fable & Fable.Core

## 3.1.4

* Update Fable

## 3.1.1

* Update Fable

## 3.0.4

* New attempt at removing ServiceWorker

## 3.0.3

* Fable fixes

## 3.0.2

* Unregister ServiceWorker

## 3.0.1

* Change WorkboxPlugin option to delete outdated caches

## 3.0.0

* Fable 3 official release
* Add Spreadsheet sample
* Add WebComponent sample

## 3.0.0-rc-2 - 2020-11-20

* Skip Fable compilation if there're F# errors
* Add Fractal sample

## 3.0.0-rc - 2020-11-16

* Nagareyama

## 2.1.1 - 2020-07-08

* Update fable-standalone

## 2.1.0 - 2020-07-02

* Fix https://github.com/fable-compiler/Fable/issues/2113: UTF8.GetString fails in REPL

## 2.0.0 - 2020-03-23

* Complete from to use Feliz and Feliz.Bulma
* Fix https://github.com/fable-compiler/Fable/issues/1954: Add FABLE_COMPILER directive

## 1.0.6 - 2020-03-09

* Fix #106: Model should be updated in the update function not recreated from scratch

## 1.0.5 - 2020-03-04

* Update to fable-standalone 1.3.5

## 1.0.4 - 2020-02-20

* Fix #79: Use CSS classes in the F# code instead of inline style

## 1.0.3 - 2020-02-20

* Fix #79: Use CSS to style the calculator example

## 1.0.2 - 2020-02-20

* Fix #75: Remove logs from iframeMessage when in production mode

## 1.0.1 - 2020-02-20

* Fix build.fsx, the app was built before updating Prelude.fs

## 1.0.0 - 2020-02-20

### Fixed

* Fix #86: Make a distinction between REPL and Fable version in the info panel
* Init the changelog
