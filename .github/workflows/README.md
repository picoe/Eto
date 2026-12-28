## Action versions

The actions these workflows use are recorded in `actions.lock`, GitHub's [workflow dependency lockfile](https://docs.github.com/en/actions/how-tos/secure-your-work/lock-workflow-dependencies).
After adding a workflow or changing a `uses:` line, run `gh actions-lock` at the repository root and commit the updated `actions.lock` with the change: every action a workflow uses must have an entry there.
`gh actions-lock` is a GitHub CLI extension: `gh extension install github/gh-actions-lock`.
