# Skills

Project skills must sit directly under `.claude/skills/<name>/`, so this one
directory holds both the vendored plugin and the skills this repo wrote.

## This repo's own skills

| Skill | What it does |
|---|---|
| `naming-review` | Reviews the names in a codebase along two axes, Truth and Language: a cold reader predicts from the names alone, the code answers, and the review proposes renames. |
| `performance-review` | Reviews code for bottlenecks along two axes, Shape and Load, and measures large workloads and concurrency on every backend against fake data it generates itself. |

These are ours to edit, and the update procedure below leaves them alone.

## Vendored skills

Every other directory here is a copy of the `mattpocock-skills` plugin, checked
in so every clone of this repo has them without a local plugin install.

| | |
|---|---|
| Source | https://github.com/mattpocock/skills |
| Plugin | `mattpocock-skills@mattpocock` |
| Version | 1.2.3 |
| Commit | `3cca18b368ae95cdbdebbff572ccafa662551015` |
| License | MIT (see upstream `LICENSE`) |

The upstream repo groups skills under `skills/engineering/`, `skills/productivity/`
and so on. Project skills must sit directly under `.claude/skills/<name>/`, so the
grouping is flattened here. The 25 directories are exactly the entries the plugin
manifest declares; upstream's `in-progress`, `misc` and `deprecated` groups are
not included.

## Updating

Re-copy the manifest's skills from a newer checkout of the upstream repo and
update the version and commit above. Replace only the 25 directories the
manifest declares, leaving this repo's own skills in place. Do not hand-edit a
vendored skill body — those changes would be lost on the next update.
