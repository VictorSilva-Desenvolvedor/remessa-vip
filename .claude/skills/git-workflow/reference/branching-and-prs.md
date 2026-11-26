# Branching strategies, branch hygiene and pull requests

## GitHub Flow (simple, recommended for most)

Best for continuous deployment and small-to-medium teams.

```
main (protected, always deployable)
  │
  ├── feature/user-auth      → PR → merge to main
  ├── feature/payment-flow   → PR → merge to main
  └── fix/login-bug          → PR → merge to main
```

Rules:
- `main` is always deployable.
- Create feature branches from `main`.
- Open a pull request when ready for review (a draft PR earlier is fine).
- After approval and green CI, merge to `main`.
- Deploy immediately after merge.

## Trunk-based development (high-velocity teams)

Best for teams with strong CI/CD and feature flags.

```
main (trunk)
  │
  ├── short-lived feature (1-2 days max)
  ├── short-lived feature
  └── short-lived feature
```

Rules:
- Everyone commits to `main` or very short-lived branches.
- Feature flags hide incomplete work.
- CI must pass before merge.
- Deploy multiple times per day.

## GitFlow (complex, release-cycle driven)

Best for scheduled releases, multiple supported versions, enterprise projects.

```
main (production releases)
  │
  └── develop (integration branch)
        │
        ├── feature/user-auth
        ├── feature/payment
        │
        ├── release/1.0.0    → merge to main and develop
        │
        └── hotfix/critical  → merge to main and develop
```

Rules:
- `main` contains production-ready code only (each merge tagged).
- `develop` is the integration branch.
- Feature branches from `develop`, merge back to `develop`.
- Release branches from `develop`, merge to `main` and `develop`.
- Hotfix branches from `main`, merge to both `main` and `develop`.

## When to use which

| Strategy | Team size | Release cadence | Best for |
|---|---|---|---|
| GitHub Flow | any | continuous | SaaS, web apps, startups |
| Trunk-based | 5+ experienced | multiple/day | high-velocity teams, feature flags |
| GitFlow | 10+ | scheduled | enterprise, regulated industries, shipped/versioned software |

Decision shortcut: do you ship one live version continuously? GitHub Flow (trunk-based
if CI and flags are mature). Do you maintain several released versions or ship on a
schedule? GitFlow, or GitHub Flow plus `release/x.y` maintenance branches.

## Branch naming

```
# Feature branches
feature/user-authentication
feature/JIRA-123-payment-integration
# Bug fixes
fix/login-redirect-loop
fix/456-null-pointer-exception
# Hotfixes (production issues)
hotfix/critical-security-patch
hotfix/database-connection-leak
# Releases
release/1.2.0
release/2024-01-hotfix
# Experiments / POCs
experiment/new-caching-strategy
poc/graphql-migration
```

Lowercase, hyphens, ticket id when the team uses one, no spaces. Derive the name from
the change content when an agent creates the branch.

## Branch cleanup

```bash
# Delete local branches already merged into main (bash/zsh)
git branch --merged main | grep -v "^\*\|main" | xargs -n 1 git branch -d
```

```powershell
# Same on Windows PowerShell
git branch --merged main | ForEach-Object { $_.Trim() } | Where-Object { $_ -notmatch '^\*|^main$' } | ForEach-Object { git branch -d $_ }
```

```bash
# Prune remote-tracking refs for branches deleted on the remote
git fetch -p
# Delete a local branch
git branch -d feature/user-auth   # safe: only if merged
git branch -D feature/user-auth   # force: discards unmerged commits
# Delete a remote branch
git push origin --delete feature/user-auth
```

Note: squash-merged branches do not show as `--merged`; delete them after confirming the
PR merged.

## PR title format

```
<type>(<scope>): <description>

feat(auth): add SSO support for enterprise users
fix(api): resolve race condition in order processing
docs(api): add OpenAPI specification for v2 endpoints
```

With squash merges the PR title becomes the commit subject: give it the same care.

## PR description template

```markdown
## What
Brief description of what this PR does.

## Why
Explain the motivation and context.

## How
Key implementation details worth highlighting.

## Testing
- [ ] Unit tests added/updated
- [ ] Integration tests added/updated
- [ ] Manual testing performed (steps: ...)

## Screenshots (if applicable)
Before/after screenshots for UI changes.

## Checklist
- [ ] Code follows project style guidelines
- [ ] Self-review completed
- [ ] Comments added for complex logic
- [ ] Documentation updated
- [ ] No new warnings introduced
- [ ] Tests pass locally
- [ ] Related issues linked

Closes #123
```

## Review checklists

For reviewers:
- [ ] Does the code solve the stated problem?
- [ ] Are there edge cases not handled?
- [ ] Is the code readable and maintainable?
- [ ] Are there sufficient tests?
- [ ] Are there security concerns?
- [ ] Is the commit history clean (squashed or tidied if needed)?

For authors:
- [ ] Self-review completed before requesting review
- [ ] CI passes (tests, lint, typecheck)
- [ ] PR size is reasonable (< 500 lines ideal)
- [ ] Related to a single feature/fix
- [ ] Description clearly explains the change

Deep code review: use the `code-review` skill.
