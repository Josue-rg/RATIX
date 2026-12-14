# Unity Agent Skills

> **The MCP gives the agent hands in Unity. These skills give it judgment.**

A pack of focused skills that teach AI coding agents — Claude Code, Cursor, opencode, Codex, and anything that reads `SKILL.md` — how to build Unity projects the way a senior Unity developer would.

Not a plugin. Not an MCP server. Skills are plain Markdown instructions, so they work with any agent that can read a file.

**Browse it as a website:** https://josue-rg.github.io/unity-agent-skills/ · **Got a symptom instead of a task?** [SYMPTOMS.md](SYMPTOMS.md) maps "it falls through the floor" to the right skill.

---

## The problem

Point an AI agent at Unity and it will happily give you:

- A single `Assets/Scripts/` folder with 40 unrelated classes in it
- `GameObject.Find` inside `Update`
- A 900-line `MonoBehaviour` that does input, movement, UI and save data
- Binary assets committed without `.meta` discipline
- A scene rebuilt from scratch on every run, with no prefabs

The agent isn't lazy — it just has no standard to follow. These skills are that standard.

## How it works

Each skill covers one domain with one main decision, with a short `SKILL.md` at the top and deeper material in `references/`. The agent reads the short file every time, and only digs into the references when the task actually needs them. That keeps context small and answers consistent.

```
skills/
  unity-scene-hierarchy/
    SKILL.md
    references/
  unity-serialized-data/
    SKILL.md
    references/
  unity-tags-layers/
    SKILL.md
    references/
  unity-prefabs/
    SKILL.md
    references/
  unity-scene-loading/
    SKILL.md
    references/
  unity-visual-first/
    SKILL.md
    references/
  unity-script-architecture/
    SKILL.md
    references/
  unity-project-structure/
    SKILL.md
    references/
  unity-worldbuilding/
    SKILL.md
    references/
  unity-physics-movement/
    SKILL.md
    references/
  unity-rendering/
    SKILL.md
    references/
  unity-ui-ugui/
    SKILL.md
    references/
  unity-animation/
    SKILL.md
    references/
  unity-audio/
    SKILL.md
    references/
```

When someone asks an agent to build something and it produces a scene nobody can edit, the missing piece is almost always [`unity-visual-first`](skills/unity-visual-first/SKILL.md). Start with that one.

The full catalog, and the anatomy every skill follows, lives in [INDEX.md](INDEX.md).

## Status

Early development. Fourteen skills are complete, organized in **eight chapters plus one transversal contract**. A chapter is navigation; a skill is a domain with one main decision.

| Chapter | Skills |
|---|---|
| 0 · Visible-first contract | `unity-visual-first` |
| 1 · Editor, Hierarchy & Scenes | `unity-scene-hierarchy`, `unity-prefabs`, `unity-scene-loading` |
| 2 · Inspector, Data & ScriptableObjects | `unity-serialized-data` |
| 3 · Project Organization & Assets | `unity-project-structure` |
| 4 · C# Script Architecture | `unity-script-architecture` |
| 5 · Maps & Worlds | `unity-worldbuilding` |
| 6 · Physics, Collisions & Movement | `unity-tags-layers`, `unity-physics-movement` |
| 7 · Rendering, Materials, Lighting & UI | `unity-rendering`, `unity-ui-ugui` |
| 8 · Animation & Audio | `unity-animation`, `unity-audio` |

[INDEX.md](INDEX.md) lists the planned skills inside each chapter.

## Installation

Clone the repository and copy the skills into your agent's skills directory:

```bash
git clone https://github.com/Josue-rg/unity-agent-skills.git

# Claude Code / agents that use ~/.claude/skills
cp -r unity-agent-skills/skills/* ~/.claude/skills/

# opencode
cp -r unity-agent-skills/skills/* ~/.config/opencode/skills/
```

On Windows:

```powershell
.\install.ps1                              # -> %USERPROFILE%\.claude\skills
.\install.ps1 -Target C:\path\to\skills    # any agent folder
```

Installing only one skill leaves its routes to the others dead, so copy the whole folder unless you have a reason not to.

## Compatibility

| Unity | Status |
|---|---|
| Unity 6 (6000.x) | Primary target |
| Unity 2022.3 LTS | Supported and reviewed |
| Unity 2021.3 LTS | Mostly works; check the notes below |

Version-specific APIs used in the skills:

| API | Available since | Note |
|---|---|---|
| `Rigidbody.linearVelocity` | Unity 6 | Use `velocity` on older versions |
| `Rigidbody2D.linearVelocity` | Unity 6 | Use `velocity` on older versions |
| `FindFirstObjectByType` | 2022.2+ | `FindObjectOfType` is obsolete in Unity 6 |
| `[SerializeReference]` | 2019.3+ | Needed for interfaces and abstract fields |
| `[Min]` clamping | 2020.1+ | The attribute exists earlier; the Inspector clamp does not |
| `double` serialization | 2020.2+ | Otherwise it serializes as `float` |
| URP `Volume` post-processing | 2019+ | Built-in uses the Post Processing Stack v2 instead |

If a snippet uses one of these and you are on an older version, the skill text or the table above names the alternative.

## Verified

- **Compiled**: the copy-paste scripts in [`samples/`](samples/) compile in Unity **6000.6.0f1** in batch mode. The compile caught a real error on the first run.
- **Evals**: two prompts, with and without the skill, graded against a rubric. Results and caveats in [`evals/`](evals/README.md).

## Audits

The mechanical part of every verification checklist ships as read-only Editor scripts in [`tools/unity-audits/`](tools/unity-audits/). Copy the folder into `Assets/Editor/` and run:

| Menu | Checks |
|---|---|
| `Tools > Audit > Hierarchy` | Loose root objects, parent scale, generated names, static flags on dynamic bodies |
| `Tools > Audit > Prefabs` | Missing scripts, missing Prefab assets, nesting depth |
| `Tools > Audit > Layers` | User layer count, duplicates, reserved index 31 |
| `Tools > Audit > UI` | EventSystem count, missing Canvas Scaler, decorative Raycast Targets |

They only report; they never modify the project.

## Changelog, contributing and agents

- [CHANGELOG.md](CHANGELOG.md) — what changed in each version.
- [CONTRIBUTING.md](CONTRIBUTING.md) — the anatomy and the five rules a new skill must pass.
- [AGENTS.md](AGENTS.md) — routing for Cursor, Codex and agents that read `AGENTS.md`.

## Principles behind this repo

1. **One skill, one domain with one main decision.** If it bundles two unrelated jobs, it is two skills.
2. **Progressive disclosure.** Short entry file, deep references loaded on demand.
3. **Opinionated, not exhaustive.** A default that works beats five options.
4. **Verify before writing.** Inspect the project before generating files into it.
5. **Visible first.** If it cannot be edited in the Editor, it was built wrong.
6. **Agent-agnostic.** Plain Markdown. No vendor lock-in.

## Contributing

Issues and PRs are welcome. If you want to add a skill, open an issue describing the exact job it does before writing it — scope creep is the main failure mode here.

Before opening a PR, run the validator:

```bash
python tools/check_skills.py
```

It checks frontmatter, folder/name agreement, `metadata.category`, the required sections, the four delivery fields, broken references, orphan references, mentions of skills that do not exist, planned mentions without the `(planned)` marker, code fences and size limits.

The validator has its own fixtures:

```bash
python tools/check_skills.py --self-test
```

CI runs both on every push and pull request.

## License

[MIT](LICENSE)


