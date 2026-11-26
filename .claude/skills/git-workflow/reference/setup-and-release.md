# Setup, hooks and releases

## Essential config

```bash
git config --global user.name "Your Name"
git config --global user.email "your@email.com"
git config --global init.defaultBranch main          # default branch name
git config --global pull.rebase true                 # pull rebases instead of merging
git config --global push.default current             # push current branch only
git config --global help.autocorrect 1               # auto-correct typos (after 0.1 s)
git config --global diff.algorithm histogram         # better diffs
git config --global color.ui auto                    # color output
git config --global fetch.prune true                 # drop refs of deleted remote branches
git config --global rerere.enabled true              # remember conflict resolutions
```

Windows: `git config --global core.autocrlf true` (or a `.gitattributes` with
`* text=auto`) to avoid CRLF noise in diffs; macOS/Linux: `input`.

## Useful aliases

```ini
# ~/.gitconfig
[alias]
    co = checkout
    sw = switch
    br = branch
    ci = commit
    st = status
    unstage = restore --staged --
    last = log -1 HEAD
    visual = log --oneline --graph --all
    amend = commit --amend --no-edit
    wip = commit -m "WIP"
    undo = reset --soft HEAD~1
    contributors = shortlog -sn
```

`wip` commits are for your own branch; tidy them before the PR
(`history.md` § Tidying).

## Commit message template

Create `.gitmessage` in the repo root:

```
# <type>(<scope>): <subject>
#
# Types: feat, fix, docs, style, refactor, perf, test, build, ci, chore, revert
# Scope: api, ui, db, auth, etc. (only if the repo uses scopes)
# Subject: imperative mood, no period, at the repo's length norm (often ~50)
#
# [optional body] - explain why, not what; wrap at 72
# [optional footer] - BREAKING CHANGE: ..., Closes #issue
```

Enable with `git config commit.template .gitmessage`.

## .gitignore patterns

```gitignore
# Dependencies
node_modules/
vendor/
# Build outputs
dist/
build/
*.o
*.exe
# Environment files
.env
.env.local
.env.*.local
# IDE
.idea/
.vscode/
*.swp
*.swo
# OS files
.DS_Store
Thumbs.db
# Logs
*.log
logs/
# Test coverage
coverage/
# Cache
.cache/
*.tsbuildinfo
```

Already committed a file you now ignore? `git rm --cached <file>` and commit. Committed a
secret? Rotate it first — removing it from history does not un-leak it.

## Hooks

Hooks in `.git/hooks/` are not versioned. To share them, commit a `.githooks/` folder and
run `git config core.hooksPath .githooks`, or use a hook manager (`pre-commit`, Husky,
lefthook). On Windows, git runs hooks with its bundled bash, so `#!/usr/bin/env bash`
scripts work; make them executable on macOS/Linux (`chmod +x`).

Pre-commit:

```bash
#!/usr/bin/env bash
# .githooks/pre-commit
npm run lint || exit 1      # run linting
npm test || exit 1          # run tests (keep it fast; move slow suites to pre-push)

# Check staged ADDED lines for likely secrets
if git diff --cached -U0 | grep -E '^\+' | grep -iE '(password|api_key|secret|token)[[:space:]]*[:=]'; then
    echo "Possible secret detected. Commit aborted."
    exit 1
fi
```

Pre-push:

```bash
#!/usr/bin/env bash
# .githooks/pre-push
npm run test:all || exit 1   # full test suite

# Check added lines for console.log
if git diff origin/main...HEAD | grep -E '^\+.*console\.log'; then
    echo "Remove console.log statements before pushing."
    exit 1
fi
```

The grep checks are heuristics; a real secret scanner (gitleaks, trufflehog) is
stronger. Never bypass a failing hook with `--no-verify`: fix the cause.

## Semantic versioning

```
MAJOR.MINOR.PATCH
MAJOR: breaking changes
MINOR: new features, backward compatible
PATCH: bug fixes, backward compatible

1.0.0 → 1.0.1 (patch: bug fix)
1.0.1 → 1.1.0 (minor: new feature)
1.1.0 → 2.0.0 (major: breaking change)
```

With Conventional Commits: `fix` → patch, `feat` → minor, `!` / `BREAKING CHANGE` →
major. Pre-1.0, breaking changes may bump minor.

## Creating releases

```bash
# Annotated tag (carries author, date, message; lightweight tags don't)
git tag -a v1.2.0 -m "Release v1.2.0

Features:
- Add user authentication
- Implement password reset

Fixes:
- Resolve login redirect issue

Breaking Changes:
- None"

git push origin v1.2.0           # push the tag
git tag -l                       # list tags
git tag -d v1.2.0                # delete locally
git push origin --delete v1.2.0  # delete remotely (avoid once others pulled it)
```

Multi-line `-m` is fragile in PowerShell: write the notes to a file and use
`git tag -a v1.2.0 -F notes.txt`.

## Changelog

```bash
# From commits between two tags
git log v1.1.0..v1.2.0 --oneline --no-merges
# Or use conventional-changelog
npx conventional-changelog -i CHANGELOG.md -s
```

## Quick reference

| Task | Command |
|---|---|
| Create branch | `git switch -c feature/name` (or `git checkout -b`) |
| Switch branch | `git switch branch-name` (or `git checkout`) |
| Delete branch | `git branch -d branch-name` |
| Merge branch | `git merge branch-name` |
| Rebase branch | `git rebase main` |
| View history | `git log --oneline --graph` |
| View changes | `git diff` / `git diff --staged` |
| Stage changes | `git add -- <files>` or `git add -p` |
| Commit | `git commit -F msg.txt -- <files>` or `git commit -m "message"` |
| Push | `git push origin branch-name` |
| Pull | `git pull origin branch-name` |
| Stash | `git stash push -m "message"` |
| Undo last commit | `git reset --soft HEAD~1` |
| Revert commit | `git revert HEAD` |
| Find lost commit | `git reflog` |
