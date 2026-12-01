# Contributing

This is a team project, so every change goes through a pull request. Nobody pushes to `main` directly.

## Branches

Name a branch `type/short-description`, with a Conventional Commits type and lowercase words joined by hyphens, for example `feat/respawn-point` or `fix/wall-climb`. The types are `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore` and `revert`.

## Commits

- Write the message as `type(scope): summary` in English, for example `fix(player): confirm ground before a jump`.
- Start the summary with a lower case letter, as in `fix(player): confirm ground before a jump`. The commit check rejects `Confirm ground` after the type.
- Keep the first line short. The check allows up to 120 characters.
- A commit message that does not follow Conventional Commits fails the "Conventional commits" check.
- Sign your commits when you can.

## Pull requests

- One pull request holds one change. When you have several unrelated changes, open one pull request for each.
- The title follows the same Conventional Commits format as a commit.
- The body is only a list of bullets, one for each commit, for example `- fix(player): confirm ground before a jump`. Every line is a bullet of the form `- text`, with one space after the dash. Do not add other sections. The check does not count the bullets against the commits, so keep them matched yourself.
- Add yourself as the assignee and add one label of the repository, such as `bug` for a fix or `enhancement` for a new feature.
- Update the bullets when you push more commits.
- The "PR format" check reads the branch name, the label, the assignee and the body. It skips the pull requests that Dependabot opens. A label or an assignee that you add after a run needs a rerun of that check.

Merging is the job of the people who own the repository. Merge with a merge commit and not a squash, so the commits that the check read stay in the history.

## Unity notes

- Commit the `.meta` file of every asset together with the asset. A missing `.meta` file breaks references for everyone else. The "Unity files" check fails on a missing or orphan `.meta` file, on committed `Library` or `Temp` files, on a file over 50 MiB and on a conflict marker. After you commit, you can run it before you push with `bash .github/scripts/check-unity-files.sh`. It reads the commit and needs bash 4 or newer, which on macOS you can install with Homebrew.
- Do not commit `Library`, `Temp`, `Logs`, `UserSettings` or generated project files. `.gitignore` already covers them.
- Open the project with Unity 6000.6.7f1, the version in `ProjectSettings/ProjectVersion.txt`. Do not upgrade the editor in a feature pull request.
- Two people editing the same scene or prefab at the same time causes merge conflicts that are hard to fix. Say in the chat who works on which scene, and keep scene changes in small pull requests.
- `.gitattributes` asks Git to merge scenes, prefabs and materials with a driver named `unityyamlmerge`, and each developer sets that driver up locally. Add it to your Git config with `git config merge.unityyamlmerge.driver "'<path to UnityYAMLMerge>' merge -p %O %B %A %A"`, where the tool is in the `Data/Tools` folder of your editor install.
- Scenes, prefabs and materials are stored as text. Before you commit, run `git diff --stat` and remove changes that you did not make on purpose, such as a material that Unity rewrote after an import.
- Before you open a pull request, enter Play mode in `LevelTest` and check that the Console has no errors from your change.
- Run the play mode tests before you open a pull request that changes a script or a level. Open `Window > General > Test Runner`, choose the PlayMode tab and run all tests in `EscapeFromGrimoire.PlayModeTests`. They build their own small levels from code, so they need no scene. CI does not run them, because a Unity build needs a license secret that only an admin can add, see [docs/ci-cd.md](docs/ci-cd.md).
- Each level has one test class, for example `LevelThreeTests`, with a test for every puzzle and one test that plays the whole level from the start to the exit. To test one level, run its class. To play every level from the start to the exit, run the tests in the category `WholeLevel`. To test everything, run all tests.
- A new behavior needs a test that fails without the change. Add it to `Assets/Tests/PlayMode`, and use `TestLevel` there to build a floor and a player.
- New scripts follow the style of the file next to them. Comment the reason for a choice and not what the line does.

## What the checks do and do not do

The repository is private on a free plan, so branch rules cannot be turned on. The checks in `.github/workflows` run on every pull request, but nothing blocks a merge when one fails. Read the result and fix it before you ask for a merge. See [docs/ci-cd.md](docs/ci-cd.md).
