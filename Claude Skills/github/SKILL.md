---
name: github
description: How Trym's projects are put on GitHub and released - account, commit identity, what to check before the first upload, licence, README, version tags, releases with an own zip, and download counts. Use whenever the user wants to upload, publish, push, tag or release a project on GitHub, make a new repository, or asks about downloads, for any project (MoM Narrator, Valheim mods, Settlers mod and others).
---

# GitHub

Project skills (`mom-narrator`, `valheim-mod`) hold what is special for one project. This holds what is the same for all of them.

## Rules from the user

- Two people use this skill: Trym (`Trymv`, owner) and Exerian (`Exerian`, collaborator on the Ryfylki repository only, since 27 December 2026).
  Find out who the user is with `gh api user --jq .login`. Never commit, push or answer a pull request in the name of the other.
- **Never push, tag on GitHub, make a repository public or publish a release without asking first, every time.** A yes covers that
  one upload. Say exactly what will be uploaded: repository name, public or private, and whether a release comes with it.
- Local commits are fine once the user has said that the project should go to GitHub.
- Trym: account `Trymv`. `gh` is installed and signed in on the Windows PC, and git uses it for https.
- Trym commits as name `Trymv`, email `48278116+Trymv@users.noreply.github.com` (set with `git config` in the repository, because there
  is no global identity). Exerian commits as `Exerian`, email
  `28529166+Exerian@users.noreply.github.com`. Never use the email address from the conversation. Follow the attribution rules in the conversation.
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
  `QualityOfLife/` is the third (`quality-of-life-v0.7.0`, 27 December 2026), `Buildables/` the fourth (`buildables-v0.2.3`), `Settlers/` the fifth (in `dev`, no release yet).

- `Trymv/Settlers-IV-Settlers-III-Races-Mod`: public, MIT, first release `v0.9.0`, latest `v0.9.1`, both 29 December 2026. Its zip comes from `tools/make_release.py` and holds no game files. See the `settlers-4-mod` skill.

## Keep the uploaded skills up to date

`Claude Skills/` in `Trymv/Ryfylki-Valheim-Mods` holds copies of the skills `valheim-mod`, `coding-standards` and `github` (the user's wish,
27 December 2026). They do not follow the skills in `.claude/skills` by themselves, and the user wants changes merged and uploaded now and then.

- `ryfylki-settlers` belongs there too since 30 December 2026.
- When several mods are uploaded at once, one session uploads the skills after all the others are in `dev`. The others only change `.claude/skills`.
- When: together with a push or release of a Ryfylki mod, or after a skill got much new knowledge. Not after every small change.
  Name the skill update when asking for the push; the rule to ask first also counts here.
- Fetch first, then compare both ways with `diff -r --strip-trailing-cr`. Several sessions change the skills, so merge: never let an older copy
  overwrite newer text, and bring changes that were made only on GitHub back to `.claude/skills` after reading them.
- Clean only the copies: folders of this PC (`D:\...`, `C:\Users\<name>`, use `$(USERPROFILE)` in `decompile.csproj`), names of scratch sessions,
  email addresses, employers and tokens. Search again after copying. These cleaned lines are the only differences that should remain.
- The repository is public: leave out or ask about security holes that are not fixed in a release yet, and anything private the user said.
- Skills for other projects (`mom-narrator`, `settlers-4-mod`) do not belong there.

## Working together on the Ryfylki repository

Trym and Exerian both push to `Trymv/Ryfylki-Valheim-Mods`. The way of a change:
own branch -> `dev` -> `main`.

- Own branches: work in progress.
- `dev`: finished work of both, put together and tested while developing. It must always build.
- `main`: what players see on GitHub, and what releases are made from. It only gets changes from `dev`, when both decide so.

### Own branches

- Name: what is being worked on, `<mod>-<topic>`, such as `creative-fly-speed`. No names of people (Trym's wish). Check first that the name is not
  in use: `git ls-remote --heads origin`. Whose branch it is shows in `git log -1 --format=%an origin/<branch>`; ask if in doubt. One topic per branch, and short-lived: the longer a
  branch lives, the harder the merge.
- Start: `git fetch --prune`, then `git switch -c <branch> --no-track origin/dev`. First push: `git push -u origin <branch>`.
- Before starting, look at `git branch -r --no-merged origin/dev` and the open pull requests. Tell the user if the other person is changing the same mod
  or `Shared/`, so they can agree on who does what.
- Never commit straight to `dev` or `main`. Never push to, rebase, force-push or delete a branch of the other person. Never force-push or delete `dev` or `main`:
  GitHub blocks both for everyone (ruleset "Protect dev and main", 27 December 2026). Do not switch it off to get a push through. Pull requests are not enforced.
- Several Claude sessions of one person use own clones or worktrees and own branches too.
- Do not raise the version on a branch. Write changes in the changelog under `## Unreleased`. The version is chosen at the release, or both branches use the same number.

### Merging own branches into `dev`, only when the user asks for it

Ask for what is missing in this list before starting:

1. Which branches, and whether the result goes to `dev` or is only a trial. "Merge" without a target means `dev`, never `main`.
2. Whether the other person agrees and is finished: all work committed and pushed. Work that is only on the other PC cannot be seen.
3. What has been tested in the game, by whom, and what has not.
4. Which behaviour wins, if both changed the same feature. This is their choice, so show both versions in plain words and never guess.

Then:

1. `git fetch --prune`. Read what each side changed since they parted: `git log --oneline origin/dev..origin/<branch>` and
   `git diff origin/dev...origin/<branch>`. Read code and scripts from the other branch before building or running them.
2. Merge on a new branch `merge-<topic>` from `origin/dev`, with `git merge --no-ff origin/<branch>`, one branch at a time. No squash or rebase of shared work.
3. Conflicts: keep the purpose of both sides. In changelogs, READMEs and skills keep the text of both. Never take a whole file with `--ours` or `--theirs` without reading it.
4. Look for conflicts that git does not see: two Harmony patches on the same game method, the same key or setting name, a changed method in `Shared/` that
   the other branch calls, and `WindowVersion` or `CurrentSettingsVersion` raised to the same number on both sides.
   Never change prefab names, ZDO keys or saved formats (listed in `valheim-mod`), or buildings in saved worlds break.
5. Build EVERY mod, as `Shared/` is compiled into all of them, and run the geometry tests. Search for `<<<<<<<`.
6. Install the result and let the user test it in the game. Give a short list of what to try, from both sides.
7. Ask before the push. Tell what comes in from whom, how conflicts were solved and what is untested. Then push the merge branch and make a pull request with
   `gh pr create --base dev` (without `--base` GitHub takes `main`), so both can look at it. `gh pr merge --merge` after a yes.
8. Afterwards the other branches take in the new `dev` with `git merge origin/dev`. Ask before deleting merged branches.

If a merge goes wrong before the push: `git merge --abort`, or make the merge branch again. After the push: `git revert -m 1 <merge commit>`, never a force-push.

### Merging `dev` into `main`

1. Only when the user asks for it and both agree that `dev` is ready. Show `git log --oneline --no-merges origin/main..origin/dev` in plain words, for each mod.
2. Everything in it must have been tested in the game, as one build of `dev`. Name what has not. Something unfinished must be finished or
   taken out of `dev` first, because all of `dev` comes along.
3. Build every mod and run the tests on `dev`. Then `gh pr create --base main --head dev`, and `gh pr merge --merge` after a yes. No squash, or the
   next merge gets false conflicts. Never use `--delete-branch` here, as it would delete `dev`.
4. An urgent fix of a published version: branch from `origin/main`, pull request to `main`, and then at once `main` into `dev`, or the fix is lost in the next release.

### Releases

Only from `main`, after `dev` was merged into it, and only when both know about it. Before that merge, the one who releases raises the version on a small branch that goes into `dev`, and turns `## Unreleased` into the version number.

### Skills for two people

- Each has an own copy in `.claude/skills`. `Claude Skills/` on `dev` is the shared and newest one, and `main` gets it with the next merge. Compare with it at the start of a work period and take in what is new.
- Write in a status line who tested and on which branch: "Trym tested ...". "The user" in older text is always Trym.
- What is special for one PC goes in `valheim-mod/this-pc.md`, which is never uploaded.

### Not decided yet, ask when it matters

- Whether pushes to one's own branch may happen without asking each time. Until then: ask.
- Whether both may publish releases, or only Trym.
