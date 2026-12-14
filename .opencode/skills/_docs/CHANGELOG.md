# Changelog

All notable changes to this project are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/); versioning follows
[Semantic Versioning](https://semver.org/).

## [Unreleased]

Nothing yet.

## [0.8.1] - 2026-12-13

### Fixed

- Eval prompts no longer carry `kind` and `skill`: the role of a prompt lives only in `matrix`, so the two cannot contradict each other.
- `CHANGELOG.md` gains the 0.8.0 section.

### Added

- The validator rejects per-prompt role fields, so the contradiction cannot come back.

## [0.8.0] - 2026-12-13

### Changed

- Eval matrix is reconstructible from `matrix` + `notInMatrix`; prompt records keep only id, text and expected.
- `check_skills.py` validates the eval data: unique ids, 3 positives and 2 negatives per skill, one role per prompt, every prompt accounted for, score matching observations.

## [0.7.0] - 2026-12-13

### Fixed

- Eval matrix: 25 unique assignments (15 positives, 10 negatives) over 26 prompts, each matrix prompt used once, prompt 25 listed as an extra observation. Score 26/26; the README counts now match the data.
- `CHANGELOG.md` gained the missing 0.6.0 section.
- `CONTRIBUTING.md` duplicate parenthesis.

### Changed

- `install-sample.ps1` parses and rewrites the manifest as JSON instead of inserting text, so an empty or unusual `dependencies` block cannot produce invalid JSON.
- `samples/README.md` no longer calls 6000.6.0f1 an LTS.
- `unity-scene-loading` documents that reloading the current level is a separate flow.

## [0.6.0] - 2026-12-13

### Fixed

- Prefab override report: root resolved before the check, so selecting a child reports the root's overrides.
- `SceneLoader`: reentrancy guard, same-level loads are a no-op, `LevelLoaded` is exception-safe, unload result checked, `_isLoading` released in `finally`.
- `install-sample.ps1`: adds `com.unity.ugui` by parsing and rewriting the manifest, verifies the result, and fails instead of silently skipping the UI audit.
- Public drift: "one skill, one job", "Install that one first", line limits unified at **300**, `## Rules` marked optional.

### Changed

- Validator: `MAX_SKILL_LINES` is 300 and enforced; self-test asserts specific errors across 11 isolated cases.
- Evals: the matrix is 25 unique assignments (15 positives, 10 negatives) over 26 prompts, with prompt 25 as an extra observation.

## [0.5.0] - 2026-12-13

### Added

- `samples/`: copy-paste scripts compiled in Unity 6000.6.0f1.
- `evals/`: A/B cases with rubrics and a trigger matrix.
- `SYMPTOMS.md`, `tools/unity-audits/`, `unity-scene-loading`.

### Fixed

- Prefab override recipe API, `SceneLoader` failure path, `UIAudit` package dependency.
- Docs drift, residual text, audit false positives, validator cross-surface checks.

## [0.4.0] - 2026-12-13

### Added

- `samples/`: the copy-paste scripts, compiled in Unity 6000.6.0f1 in batch mode.
- `evals/`: two A/B cases with rubrics and results.
- `SYMPTOMS.md`: 45 symptom-to-skill routes.
- `unity-scene-loading` skill.
- `tools/unity-audits/`: read-only Editor checks for hierarchy, Prefabs, layers and UI.

### Fixed

- `UIAudit.cs` did not compile without `com.unity.ugui`; guarded by an asmdef version define.
- Prefab override recipe: one-argument `GetPropertyModifications`, null check, default overrides filtered.
- `SceneLoader` unloaded the current level before validating the new one; now validates first, loads, then unloads, and restores the fade on failure.
- `samples/install-sample.ps1` reproduces the compile path from a fresh project.
- Tunneling starts with the speed × fixed-step arithmetic, the only rubric item the control answer got right.

## [0.3.0] - 2026-12-13

### Added

- `unity-scene-loading`: Bootstrap, additive loading, persistent vs per-level ownership.
- `tools/unity-audits/`: hierarchy, Prefab, layer and UI audits.
- `SYMPTOMS.md` router.

### Changed

- Multi-scene ownership belongs to `unity-scene-loading`; the scene templates point at it.

## [0.2.0] - 2026-12-13

### Added

- `tools/check_skills.py` with fixtures, and a CI workflow.
- `CHANGELOG.md`, `CONTRIBUTING.md`, `AGENTS.md`.
- `install.ps1` and a Unity compatibility matrix.
- Public landing page on GitHub Pages.

### Changed

- Frontmatter: `category` moved to `metadata.category`.
- One delivery contract: created/changed, location, how to edit, still manual.
- Installation: the whole pack, not a single skill.

### Fixed

- Prefabs: `Apply All` does not move position or rotation; nested applies target the outermost Prefab.
- Multi-scene ownership: EventSystem, AudioListener and global Volume are one active across loaded scenes.
- 23 usable user layers; 3D and 2D share the same Layers.
- Character ground check at the capsule bottom.
- `MovePosition` is kinematic-only; CharacterController blocks but does not push.
- Pipeline detection uses the effective `currentRenderPipeline`.
- Animation Events work on any component of the same GameObject.
- Audio pool sets spatial blend, mixer group and rolloff, and stops before reuse.
- Empty folders need `.gitkeep`; `autoReferenced` only affects predefined assemblies.
- Planned skills marked `(planned)`; chapter references replaced by skill names.

## [0.1.0] - 2026-12-13

### Added

- 13 skills across eight chapters plus the `unity-visual-first` contract.
- `INDEX.md` with the chapter map and the rules a new skill must pass.
- MIT license, README and public landing page.
