# Contributing

Thanks for helping! A few rules keep `main` clean and releases calm.

- **Open pull requests against `dev`**, not `main`. `main` only receives reviewed, squashed changes from `dev`.
- Every change to `main` needs the maintainer's approval (CODEOWNERS). Pull requests are merged with **squash**: one commit per change, titled after the pull request.
- One pull request — one change, with a short description of what changes for the user and why.
- Commits must be authored by people. Pull requests opened by bots or AI agents, or commits listing them as co-authors, are not accepted.
- Releases follow [semantic versioning](https://semver.org): **patch** (x.y.**Z**) — fixes, small visual tweaks, collected over time; **minor** (x.**Y**.0) — new features; **major** (**X**.0.0) — breaking changes. Small tweaks wait in `dev` and ship together, so users are not asked to update for every detail. Pending changes are listed under **Unreleased** in `CHANGELOG.md`.
