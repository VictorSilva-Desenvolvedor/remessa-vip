# History: merge vs rebase, tidying, conflicts, undo

`git switch` / `git restore` (git 2.23+) are shown first; the older `checkout` form
works too.

## Merge (preserves history)

```bash
git switch main            # or: git checkout main
git merge feature/user-auth
# Result:
# *   merge commit
# |\
# | * feature commits
# |/
# * main commits
```

Use when:
- Merging feature branches into `main`.
- You want to preserve exact history.
- Multiple people worked on the branch.
- The branch was pushed and others may have based work on it.

## Rebase (linear history)

```bash
git switch feature/user-auth
git rebase main
# Result:
# * feature commits (rewritten)
# * main commits
```

Use when:
- Updating your local feature branch with the latest `main`.
- You want a linear, clean history.
- The branch is local-only, or you are its only contributor.

Rebase workflow before a PR:

```bash
git switch feature/user-auth
git fetch origin
git rebase origin/main
# fix any conflicts (see below), then: tests must still pass
git push --force-with-lease origin feature/user-auth   # only if you're the only contributor
```

`--force-with-lease` refuses to overwrite remote commits you have not seen;
plain `--force` does not.

## When NOT to rebase

Never rebase branches that:
- have been pushed to a shared repository and others use,
- other people have based work on,
- are protected (`main`, `develop`),
- are already merged.

Why: rebase rewrites commit ids, breaking everyone else's copy.

## Tidying local commits before a PR

Keep history readable: one commit per logical step, no "fix typo" noise.

```bash
# While working: mark a commit as a fix to an earlier one
git commit --fixup=<sha> -- path/to/file
# Before opening the PR: fold the fixups in automatically
git rebase -i --autosquash origin/main
# Non-interactive equivalent (agents/CI cannot drive the editor):
GIT_SEQUENCE_EDITOR=: git rebase -i --autosquash origin/main
```

PowerShell: `$env:GIT_SEQUENCE_EDITOR=':'; git rebase -i --autosquash origin/main`.
Alternative when the whole branch is one change: squash-merge the PR instead of
rewriting locally. Only tidy branches nobody else has pulled.

## Conflict resolution

Identify before merging:

```bash
git switch main
git merge feature/user-auth --no-commit --no-ff
# CONFLICT (content): Merge conflict in src/auth/login.ts
# Automatic merge failed; fix conflicts and then commit the result.
# Not ready? Abort cleanly:
git merge --abort
```

Resolve:

```bash
git status                     # see conflicted files
# Conflict markers in the file:
# <<<<<<< HEAD
# content from main
# =======
# content from feature branch
# >>>>>>> feature/user-auth

# Option 1: manual — edit, remove markers, keep the correct combined content
# Option 2: merge tool
git mergetool
# Option 3: accept one side for a whole file
git checkout --ours src/auth/login.ts     # or: git restore --ours src/auth/login.ts
git checkout --theirs src/auth/login.ts   # or: git restore --theirs ...

# After resolving: stage and commit (merge) or continue (rebase)
git add src/auth/login.ts
git commit                     # merge
git rebase --continue          # rebase
```

Caution: during a **rebase**, `--ours` is the branch you are rebasing onto (e.g.
`main`) and `--theirs` is your own commit — the reverse of a merge. Check with
`git diff` before staging. Run the tests before committing the resolution; search for
leftover markers with `git diff --check`.

Prevention:
1. Keep feature branches small and short-lived.
2. Rebase (or merge `main` in) frequently:
   `git fetch origin` then `git rebase origin/main`.
3. Tell the team when you are touching shared files.
4. Use feature flags instead of long-lived branches.
5. Review and merge PRs promptly.
6. Optional: `git config rerere.enabled true` replays resolutions you already made.

## Undoing mistakes

```bash
# Undo last commit, keep the changes staged
git reset --soft HEAD~1
# Undo last commit and DISCARD the changes (destructive; check `git status` first)
git reset --hard HEAD~1
# Undo a commit already pushed: new commit that reverses it
git revert HEAD
git push origin main
# Discard uncommitted changes to one file
git restore path/to/file        # or: git checkout HEAD -- path/to/file
# Unstage a file
git restore --staged path/to/file
# Fix the last commit message (unpushed only)
git commit --amend -m "New message"
# Add a forgotten file to the last commit (unpushed only)
git add forgotten-file
git commit --amend --no-edit
# Lost a commit after reset/rebase? It's in the reflog for ~90 days
git reflog
git branch rescue <sha>
```

Amend and reset rewrite history: only on commits nobody else has. If project rules forbid
amending (e.g. always new commits), make a new commit instead.

## Stash

```bash
git stash push -m "WIP: user authentication"   # save work in progress
git stash push -u -m "with untracked files"     # include untracked
git stash list                                  # list
git stash pop                                   # apply most recent and drop it
git stash apply stash@{2}                       # apply a specific one, keep it
git stash drop stash@{0}                        # drop
```

PowerShell needs quotes around `stash@{2}` (`'stash@{2}'`). A WIP commit on a branch is
safer than a long-lived stash; parallel work is better in a worktree (see the
`using-git-worktrees` skill).

## Common flows

Starting a feature:

```bash
git switch main
git pull origin main
git switch -c feature/user-auth
# make changes, then stage by name
git add -- src/auth/oauth.ts src/auth/oauth.test.ts
git commit -m "feat(auth): implement OAuth2 login"
git push -u origin feature/user-auth
# open the PR on GitHub/GitLab (see the finishing-a-development-branch skill)
```

Updating a PR:

```bash
git add -- src/auth/oauth.ts
git commit -m "feat(auth): add error handling"
git push origin feature/user-auth
```

Syncing a fork with upstream:

```bash
git remote add upstream https://github.com/original/repo.git   # once
git fetch upstream
git switch main
git merge upstream/main          # or: git rebase upstream/main if main has no own commits
git push origin main
```
