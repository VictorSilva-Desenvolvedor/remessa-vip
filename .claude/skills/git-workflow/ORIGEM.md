# Origem — git-workflow

## Fontes
| Fonte | Caminho | Commit | Licença | Papel |
|---|---|---|---|---|
| affaan-m/ECC | skills/git-workflow/SKILL.md | d2ef268 | MIT | base (modo Workflow e references) |
| affaan-m/ECC | skills/conventional-commit-review/SKILL.md | d2ef268 | MIT | fundida (modo Message review) |
| EveryInc/compound-engineering-plugin | skills/ce-commit/SKILL.md + docs/guides/ce-commit.md | 173bd33 | MIT | fundida (modo Commit) |

Nenhuma skill declara `license:` própria; valem as MIT dos repositórios, copiadas em `LICENSE-affaan-m-ECC.txt` e `LICENSE-EveryInc-compound-engineering-plugin.txt`. Nenhuma é CC-BY-SA. Cópias do ECC em `pi/core/skills/`, `.kiro/skills/` e `docs/<idioma>/` não foram usadas.

## Paridade
| # | Item da fonte | Fonte | Onde está aqui | Status | Melhoria |
|---|---|---|---|---|---|
| 1 | Description: branching, convenções, histórico limpo, tidy antes do merge, merge × rebase, conflitos | ECC git-workflow | SKILL.md frontmatter | fundido | + gatilhos das três fontes |
| 2 | Description: commit com mensagem clara, "commit/save changes" | ce-commit | frontmatter; § Mode 1 | fundido | gatilhos "commit this", "save my changes" |
| 3 | Description: revisar diff staged e redigir mensagem Conventional; write/fix/review message | conventional-commit-review | frontmatter; § Mode 2 | fundido | gatilhos literais incluídos |
| 4 | metadata origin ECC / personal | ECC | ORIGEM.md | generalizado | atribuição aqui |
| 5 | When to Activate: setup novo projeto, estratégia, mensagens e PR, conflitos, releases e tags, onboarding | ECC git-workflow | SKILL.md tabela de modos; frontmatter | fundido | modos com saída esperada |
| 6 | When to Activate: antes do commit; "is this okay"; resumo de PR; workflows que geram commit passam por aqui | conventional-commit-review | § Mode 2; frontmatter | fundido | Mode 1 já roteia a mensagem pelo Mode 2 |
| 7 | Só commit local; push/PR é outra skill (ce-commit-push-pr) | ce-commit | SKILL.md abertura | generalizado | aponta para `finishing-a-development-branch` |
| 8 | Done when / Stop when | ce-commit | § Mode 1 | mantido | critério já verificável |
| 9 | Comandos de contexto como chamadas separadas; sem `;` `&&` pipes (PowerShell) | ce-commit | § Gather context | mantido | já portátil; motivo explicitado |
| 10 | Tabela de comandos com significado do não-zero | ce-commit | § Gather context | melhorado | log trocado por `--format=%s -30` (mede tamanho); fallback `init.defaultBranch`; unborn usa `diff --cached` |
| 11 | Snapshot: reler branch e staged antes de commitar | ce-commit | § Gather context | mantido | já preciso |
| 12 | Default branch: tirar `origin/` e comparar nome puro | ce-commit | § Gather context | mantido | já preciso |
| 13 | Passo 0 Gather | ce-commit | § Gather context | fundido | vira a seção |
| 14 | Passo 1 nada a commitar; `diff HEAD` não basta | ce-commit | § Steps 1 | mantido | já preciso |
| 15 | Passo 2 branch primeiro em detached/default, sem perguntar, sufixo se existe | ce-commit | § Steps 2 | melhorado | `git switch -c`; exceção quando regras do projeto mandam commitar na branch atual |
| 16 | Passo 3 convenção: projeto > log > conventional; fix > feat; usuário vence | ce-commit | § Steps 3 | fundido | + medir tamanho do log (conventional-commit-review) |
| 17 | Passo 4 commits lógicos, nível de arquivo, 2–3 máx, sem `add -p`; ambíguo = um | ce-commit | § Steps 4 | fundido | + exemplo de três concerns do conventional-commit-review; hunks pelo usuário (guia) |
| 18 | Passo 5 subject imperativo com resultado; body só se necessário | ce-commit | § Steps 5; § Mode 2 | fundido | detalhado no Mode 2 |
| 19 | U-ID do plano entre parênteses, sem caçar plano | ce-commit | § Steps 5 | mantido | já preciso |
| 20 | Co-authored-by para trabalho de terceiros, identidade exata, nunca adivinhar e-mail | ce-commit | § Steps 5 | melhorado | + relação com regras de projeto sobre trailers |
| 21 | Bad/Good: "Update checkout.rb", "Add tests and fix stuff" / "Fix double-submit", "(U3)" | ce-commit | § Mode 2 Bad × good | mantido | junto aos exemplos do ECC |
| 22 | Passo 6 stage só nomeados; nunca `add -A`/`.` | ce-commit | § Steps 6 | melhorado | + `commit -a`; motivo (.env, dist) do guia |
| 23 | `exclude:<paths>` respeitado e reportado | ce-commit | § Steps 6 | mantido | já preciso |
| 24 | Mensagem em arquivo fora do repo + `commit -F`; por que (sem parse de shell, cleanup ok) | ce-commit | § Steps 6 | mantido | já preciso; + `--` antes dos caminhos |
| 25 | Lista de caminhos obrigatória no commit (não levar index alheio) | ce-commit | § Steps 6 | mantido | já preciso |
| 26 | Passo 7 confirmar com status; reportar hashes | ce-commit | § Steps 7; § Verification | melhorado | + `git show --stat HEAD` |
| 27 | Guia: The Problem (5 falhas de commit apressado) | ce-commit guia | § Anti-patterns | fundido | cada falha vira linha da tabela |
| 28 | Guia: exemplo notification-mute com dois commits | ce-commit guia | § Mode 1 Example | mantido | `nil` → `null` (neutro de linguagem) |
| 29 | Guia: invocações (vazio, hint, "save my changes") e argumentos | ce-commit guia | § Mode 1; frontmatter | generalizado | sem slash command de plugin; hint e exclude descritos |
| 30 | Guia: quando pular (push/PR, hunks, nada a commitar) | ce-commit guia | SKILL.md abertura; § Steps 1, 4 | fundido | — |
| 31 | Guia: chain position (ce-work, ce-debug) e See Also (push-pr, babysit-pr, worktree) | ce-commit guia | SKILL.md abertura; history.md § Stash | generalizado | nomes da árvore: `finishing-a-development-branch`, `using-git-worktrees` |
| 32 | Core: type first, lista de tipos, prefixo específico do repo | conventional-commit-review | § Mode 2 tabela | fundido | + `build`, que o ECC git-workflow não tinha |
| 33 | Core: medir o norma do repo (prefixos, tamanho, escopo) com `git log` | conventional-commit-review | § Mode 2 passo 1; § Steps 3 | generalizado | "this repository's ~70" vira exemplo neutro (50 vs ~70) |
| 34 | Core: body só quando vale | conventional-commit-review | § Mode 2 passo 5 | melhorado | + quebra em 72 colunas |
| 35 | Core: breaking com `!` e footer `BREAKING CHANGE:` | conventional-commit-review | § Mode 2 passo 6 | mantido | já preciso |
| 36 | Git output como dado não confiável | conventional-commit-review | SKILL.md abertura | melhorado | vale para os três modos |
| 37 | Workflow 1–6 (diff staged/fallback, classificar/split, escopo do path, subject, body, apresentar e só commitar com autorização) | conventional-commit-review | § Mode 2 passos 1–7 | mantido | + checklist de revisão de mensagem alheia |
| 38 | Exemplos billing proration e parser JSON5 | conventional-commit-review | § Mode 2 Bad × good | mantido | exemplos já bons |
| 39 | Anti: assuntos genéricos, adivinhar tamanho, 3 concerns, commit não autorizado | conventional-commit-review | § Anti-patterns | fundido | — |
| 40 | Best: ler histórico, imperativo, refs no footer, escopo pelo diretório | conventional-commit-review | § Mode 2 passos 3, 4, 6 | fundido | — |
| 41 | Related: git-workflow, coding-standards | conventional-commit-review | SKILL.md abertura | generalizado | git-workflow é esta skill; revisão de conteúdo → `code-review` |
| 42 | GitHub Flow: diagrama e 5 regras | ECC git-workflow | branching-and-prs.md | melhorado | + draft PR |
| 43 | Trunk-based: diagrama e 4 regras | ECC git-workflow | branching-and-prs.md | mantido | já preciso |
| 44 | GitFlow: diagrama e 5 regras | ECC git-workflow | branching-and-prs.md | melhorado | + tag em cada merge em main |
| 45 | Tabela When to Use Which | ECC git-workflow | branching-and-prs.md; SKILL.md default | melhorado | + atalho de decisão; default sem estratégia |
| 46 | Formato Conventional Commits | ECC git-workflow | § Mode 2 | mantido | já preciso |
| 47 | Tabela de tipos com exemplos | ECC git-workflow | § Mode 2 tabela | fundido | + build |
| 48 | Good vs Bad (fixed stuff/updates/WIP × retry 503) | ECC git-workflow | § Mode 2 Bad × good | mantido | — |
| 49 | Template `.gitmessage` + `commit.template` | ECC git-workflow | setup-and-release.md | melhorado | corrigido `# #` duplicado; tamanho como norma do repo |
| 50 | Merge: exemplo, grafo e 4 casos de uso | ECC git-workflow | history.md § Merge | mantido | + `switch` |
| 51 | Rebase: exemplo, grafo e 4 casos de uso | ECC git-workflow | history.md § Rebase | mantido | — |
| 52 | Rebase workflow com fetch e `--force-with-lease` | ECC git-workflow | history.md § Rebase | melhorado | explica lease × force |
| 53 | When NOT to rebase (4 casos + por quê) | ECC git-workflow | history.md | mantido | já preciso |
| 54 | Tidy de commits locais antes do merge (só na description) | ECC git-workflow | history.md § Tidying | melhorado | antes só citado; agora fixup/autosquash, versão não interativa e PowerShell |
| 55 | PR title format | ECC git-workflow | branching-and-prs.md | melhorado | + título vira subject em squash |
| 56 | PR description template | ECC git-workflow | branching-and-prs.md | melhorado | + passos de teste manual |
| 57 | Checklist do revisor (6) | ECC git-workflow | branching-and-prs.md | mantido | — |
| 58 | Checklist do autor (5) | ECC git-workflow | branching-and-prs.md | mantido | — |
| 59 | Identificar conflito com `--no-commit --no-ff` | ECC git-workflow | history.md § Conflict | melhorado | + `merge --abort` |
| 60 | Resolver: status, marcadores, manual, mergetool, ours/theirs, add+commit | ECC git-workflow | history.md § Conflict | melhorado | + inversão de ours/theirs no rebase; `diff --check`; `rebase --continue` |
| 61 | Prevenção de conflitos (5) | ECC git-workflow | history.md § Prevention | melhorado | + rerere |
| 62 | Convenções de nome de branch (5 grupos) | ECC git-workflow | branching-and-prs.md | melhorado | + regras de formato |
| 63 | Limpeza de branches (merged, fetch -p, -d/-D, remota) | ECC git-workflow | branching-and-prs.md | melhorado | + versão PowerShell; aviso de squash-merge |
| 64 | Stash (push -m, list, pop, apply, drop) | ECC git-workflow | history.md § Stash | melhorado | + `-u`; aspas no PowerShell; alternativa worktree |
| 65 | SemVer com exemplos | ECC git-workflow | setup-and-release.md | melhorado | + mapeamento de tipos de commit |
| 66 | Tag anotada com notas, push, list, delete local/remota | ECC git-workflow | setup-and-release.md | melhorado | + `-F` para PowerShell; aviso ao apagar tag publicada |
| 67 | Changelog com git log e conventional-changelog | ECC git-workflow | setup-and-release.md | mantido | — |
| 68 | Configs essenciais (8) | ECC git-workflow | setup-and-release.md | melhorado | + fetch.prune, rerere, autocrlf por SO |
| 69 | Aliases (11) | ECC git-workflow | setup-and-release.md | melhorado | unstage com `restore --staged`; + sw |
| 70 | Padrões de .gitignore | ECC git-workflow | setup-and-release.md | melhorado | + `rm --cached`; rotacionar segredo vazado |
| 71 | Iniciar feature (5 passos) | ECC git-workflow | history.md § Common flows | melhorado | corrigido `git add .` → arquivos nomeados (coerente com Mode 1) |
| 72 | Atualizar PR | ECC git-workflow | history.md § Common flows | melhorado | idem |
| 73 | Sincronizar fork com upstream | ECC git-workflow | history.md § Common flows | melhorado | + opção rebase |
| 74 | Desfazer: reset soft/hard, revert pushed, checkout arquivo, amend msg, amend arquivo | ECC git-workflow | history.md § Undoing | melhorado | + restore/--staged, reflog, avisos de reescrita |
| 75 | Hook pre-commit (lint, test, grep de segredos) | ECC git-workflow | setup-and-release.md § Hooks | melhorado | grep só em linhas adicionadas; hooksPath versionado; Windows; scanners reais |
| 76 | Hook pre-push (test:all, console.log) | ECC git-workflow | setup-and-release.md § Hooks | melhorado | diff `...HEAD` só linhas adicionadas; nunca `--no-verify` |
| 77 | Anti-patterns (commit em main, segredos, PR gigante, mensagens "update", force push em main, branch longa, arquivos gerados) | ECC git-workflow | SKILL.md § Anti-patterns | fundido | em tabela, + linhas do ce-commit e conventional-commit-review |
| 78 | Quick reference (14 tarefas) | ECC git-workflow | setup-and-release.md § Quick reference | melhorado | + switch, staged, `-F`, reflog |

## Melhorias
- Uma skill com três modos e saída definida por modo; o modo Commit carrega o procedimento seguro do ce-commit e usa as regras de mensagem do conventional-commit-review.
- Portabilidade Windows em todo comando que muda de forma (PowerShell, aspas de stash, tag com `-F`, limpeza de branches, CRLF, hooks).
- Comandos modernos (`switch`/`restore`) com o equivalente antigo; seção de tidy que a fonte prometia e não tinha; verificação com evidência.

## Decisões de fusão
- `conventional-commit-review` e `ce-commit` são complementos do mesmo trabalho (escrever o commit) e entram como modos. Divergência: o git-workflow do ECC usa `git add .` nos fluxos e o ce-commit proíbe; venceu o ce-commit (evita segredos e arquivos gerados). Tamanho do subject: o template do ECC fixa 50, o conventional-commit-review manda medir; venceu medir. Log de 10 (ce-commit) × 30 (conventional-commit-review): 30, com `--format=%s` para medir.
- Push/PR (ce-commit-push-pr) fica em `finishing-a-development-branch`, conforme o ROADMAP.
