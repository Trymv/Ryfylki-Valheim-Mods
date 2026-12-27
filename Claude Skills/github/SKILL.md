---
name: github
description: How Trym's projects are put on GitHub and released - account, commit identity, what to check before the first upload, licence, README, version tags, releases with an own zip, and download counts. Use whenever the user wants to upload, publish, push, tag or release a project on GitHub, make a new repository, or asks about downloads, for any project (MoM Narrator, Valheim mods, Settlers mod and others).
---

# GitHub

Project skills (`mom-narrator`, `valheim-mod`) hold what is special for one project. This holds what is the same for all of them.

## Rules from the user

- **Never push, tag on GitHub, make a repository public or publish a release without asking first, every time.** A yes covers that
  one upload. Say exactly what will be uploaded: repository name, public or private, and whether a release comes with it.
- Local commits are fine once the user has said that the project should go to GitHub.
- Account `Trymv`. `gh` is installed and signed in on the Windows PC, and git uses it for https.
- Commit as name `Trymv`, email `48278116+Trymv@users.noreply.github.com` (set with `git config` in the repository, because there
  is no global identity). Never use the email address from the conversation. Follow the attribution rules in the conversation.
- The user is asked about licence and visibility for a new project. MoM Narrator is public with the MIT License, "Copyright (c) <year> Trymv".
  The Valheim mods are GPL 3.0 with `LICENSE-EXCEPTION.md` (a section 7 permission to combine them with Valheim and Unity). Keep it in
  a file of its own, so GitHub still recognises `LICENSE`, and put both files in every release zip. The text comes from `gh api licenses/gpl-3.0 --jq .body`.

## Before the first upload

Everything that has been committed stays in the history, so check before the first commit, not after.

1. `.gitignore` for build output, settings with folders of this PC, logs and saves. Keep an `.example` of the settings file.
2. Search all files for the Windows user name, email addresses, names of employers, `C:\Users`, `D:\`, tokens and passwords.
   Search built files too (as UTF-8 and UTF-16). For .NET, `<PathMap>` keeps the folders of this PC out of the dll.
3. No files from a game or other people's work: no game dlls, decompiled code, pictures or sounds.
4. `README.md` (what it is, how a player installs it, how to use it, limits, how to build it, "unofficial" for a game), `LICENSE`,
   `CHANGELOG.md`, and `.gitattributes` with `* text=auto`.
5. `git init -b main`, set the identity, `git add -A`, and read `git status --short` before the commit.
6. After asking: `gh repo create Trymv/<Name> --public|--private --source . --remote origin --description "..."`, then
   `GIT_TERMINAL_PROMPT=0 git push -u origin main`. Look at the result with `gh repo view` and `git ls-remote`.

7. Before asking, clone the local repository into a scratch folder and follow the README there. This found tests that crashed
   because an ignored folder did not exist.

## A collection of several projects

- The user does not want projects tangled together: each has its own folder with its own code, tests, README, changelog and
  version. Only the licence, `.gitignore`, `.gitattributes` and a README with a list of the projects are at the top.
- GitHub has one release list per repository, so tags and titles have the project name: `building-tools-v0.9.3`,
  "Ryfylki - Building Tools 0.9.3". "Latest" can only be one of them, so do not link to `releases/latest`.

## A release

1. Raise the version everywhere it is written, update the changelog and README, run the tests.
2. Ask. Then commit, `git tag -a vX.Y.Z -m "Version X.Y.Z"`, `GIT_TERMINAL_PROMPT=0 git push --atomic origin main vX.Y.Z`.
3. Attach an own zip, because GitHub only counts downloads of added files, not of its automatic source code zips. Build it from
   the tagged commit and check the file list, the version and the contents.
4. `gh release create vX.Y.Z <zip> --verify-tag --title "vX.Y.Z" --latest --notes-file <file>`. Notes: short bullets in plain words,
   which file to download, how to install it, and what is untested.
5. Compare `digest` from `gh api repos/Trymv/<Name>/releases/latest` with `sha256sum`. Downloading it to check would be counted.

Downloads: `gh api repos/Trymv/<Name>/releases --jq '.[]|"\(.tag_name) \([.assets[].download_count]|add)"'`.
Visitors and clones of the last 14 days: `gh api repos/Trymv/<Name>/traffic/views` and `.../traffic/clones`.

## Repositories

- `Trymv/MansionOfMadnessNarrator`: public, MIT.
- `Trymv/Ryfylki-Valheim-Mods`: public, GPL 3.0 (the user's choice), uploaded 26 December 2026. A collection with one folder per
  Valheim mod. `BuildingTools/` is the first; first release `building-tools-v0.9.3` on 26 December 2026.
  Its zip has one folder `RyfylkiBuildingTools` with the dll, README (with `../` removed from links), CHANGELOG, LICENSE and
  LICENSE-EXCEPTION.md, built from a fresh clone of the pushed commit.
  `Creative/` is the second (`creative-v0.1.4`, 26 December 2026, with `building-tools-v0.9.4` for the shared F7 window). Links to the other
  mod's README become full GitHub links in the zip.
  `QualityOfLife/` is the third (`quality-of-life-v0.7.0`, 27 December 2026).

## Keep the uploaded skills up to date

`Claude Skills/` in `Trymv/Ryfylki-Valheim-Mods` holds copies of the skills `valheim-mod`, `coding-standards` and `github` (the user's wish,
27 December 2026). They do not follow the skills in `.claude/skills` by themselves, and the user wants changes merged and uploaded now and then.

- When: together with a push or release of a Ryfylki mod, or after a skill got much new knowledge. Not after every small change.
  Name the skill update when asking for the push; the rule to ask first also counts here.
- Fetch first, then compare both ways with `diff -r --strip-trailing-cr`. Several sessions change the skills, so merge: never let an older copy
  overwrite newer text, and bring changes that were made only on GitHub back to `.claude/skills` after reading them.
- Clean only the copies: folders of this PC (`D:\...`, `C:\Users\<name>`, use `$(USERPROFILE)` in `decompile.csproj`), names of scratch sessions,
  email addresses, employers and tokens. Search again after copying. These cleaned lines are the only differences that should remain.
- The repository is public: leave out or ask about security holes that are not fixed in a release yet, and anything private the user said.
- Skills for other projects (`mom-narrator`, `settlers-4-mod`) do not belong there.
