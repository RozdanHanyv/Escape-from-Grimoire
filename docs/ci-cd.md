# CI and repository checks

This page lists the workflows of the repository and says what they enforce.

## Workflows

| Workflow | File | Runs on | What it checks |
| --- | --- | --- | --- |
| Commit messages | `.github/workflows/commits.yaml` | Pull requests to `main` | The commit messages follow Conventional Commits, with the rules in `commitlint.config.mjs`. The title is checked by a pattern in the workflow, which only tests the form `type(scope): summary`. |
| Pull request format | `.github/workflows/prformat.yaml` | Pull requests to `main` | The branch is named `type/short-description`, the pull request has a label and an assignee, and every line of the body is a bullet of the form `- text`. It does not count the bullets against the commits. |

Both workflows read the pull request with the GitHub CLI and have read-only permissions. Actions are pinned to full commit SHAs with a version comment. A run is never cancelled, so a later edit does not leave a cancelled run behind.

## What is not enforced

The repository is private and on a free plan, and only the owner has admin rights. The collaborators with write access cannot change the settings. So the following are not set up, and a failing check does not block a merge.

- Rulesets and branch protection, which would make the two checks above required and require signed commits.
- The merge method. The repository still allows squash and rebase merges, which drop the commits that the checks read. CONTRIBUTING.md asks for merge commits, and the owner can turn the other two off.
- Secret scanning, code scanning and Dependabot or Renovate updates.
- A build or test job for the Unity project. A hosted Unity build needs a Unity license stored as a repository secret, which only an admin can add.

An owner who wants these can turn them on in the repository settings. The checks above are then the first required ones.

## Notes

- The commitlint action runs as a container image from Docker Hub. A run can fail when Docker Hub limits anonymous pulls. Rerun the failed job once before you treat it as a real failure.
