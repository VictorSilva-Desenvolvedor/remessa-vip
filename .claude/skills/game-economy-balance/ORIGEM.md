# Origem — game-economy-balance

## Fontes
| Fonte | Caminho | Commit | Licença | Papel |
|---|---|---|---|---|
| Betreazen/game-design-knowledge-skill | game-design-knowledge/references/systems-balance.md, scripts/*.py (8), assets/targets/*, assets/design-log.md, trechos de SKILL.md | 088559e | MIT | base (traduzida do russo) |
| Donchitos/Claude-Code-Game-Studios | .claude/agents/economy-designer.md, .claude/agents/systems-designer.md, .claude/skills/balance-check/SKILL.md | abc0de7 | MIT | fundida |

Licenças: `LICENSE-Betreazen-game-design-knowledge-skill.txt`, `LICENSE-Donchitos-Claude-Code-Game-Studios.txt`. Nenhuma fonte Apache-2.0 nesta skill (o gamedev-skills não tem skill de balanço).

Promessa cumprida da `game-design-doc` (linhas 51, 78, 112 e Decisões de fusão de lá): design-log, targets e scripts de métricas da Betreazen entram aqui; `prototype-brief` fica para `rapid-prototyping` (linha 26) e `playtest-plan` para `playtesting` (linha 24).

## Paridade
BZ = Betreazen; DE = Donchitos economy-designer; DS = Donchitos systems-designer; BC = Donchitos balance-check; SB = `reference/systems-balance.md`; BCK = `reference/balance-check.md`; DSG = `reference/designing-systems.md`.

| # | Item da fonte | Fonte | Onde está aqui | Status | Melhoria |
|---|---|---|---|---|---|
| 1 | systems-balance: introdução, índice, pontes para pipeline (etapas 2 e 10) | BZ | SB topo | melhorado | traduzido; links para arquivos não portados viram ponteiros nomeados para skills da árvore |
| 2 | Marcas `[не проверено]`, `[расчёт]`, `[устарело]` | BZ | SB topo; SKILL.md § Rules | mantido | traduzidas como `[unverified]`, `[calc]`, `[outdated]` |
| 3 | §1 Ordem: modelo → simulação → playtest | BZ | SB §1; SKILL.md intro e loop passo 1 | mantido | traduzido |
| 4 | Regra de Schreiber: simular quando contar é impraticável | BZ | SB §1 | mantido | traduzido |
| 5 | Tabela transitivo × intransitivo | BZ | SB §1; SKILL.md § Decisions | melhorado | + tabela de decisões no SKILL.md |
| 6 | §2.1 Curva de custo: 7 passos e fórmulas | BZ | SB §2.1 | mantido | traduzido |
| 7 | Pesos achados por regressão (cost_curve) e leitura de resíduos/R² | BZ | SB §2.1 | mantido | traduzido |
| 8 | Exemplo de card game 2/1 por mana colorida | BZ | SB §2.1 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 9 | Teste vanilla (Rosewater) e equivalentes em shooter/RTS | BZ | SB §2.1 | mantido | traduzido |
| 10 | Custos-sombra; efeito situacional por EV; "um de dois" | BZ | SB §2.1 | mantido | traduzido |
| 11 | Um grande × vários pequenos (overkill) | BZ | SB §2.1, §3.4 | mantido | traduzido |
| 12 | §2.2 Matriz de payoff: tabela de equilíbrios (RPS, Knights/Archers/Fliers, RPSLS) | BZ | SB §2.2 | mantido | traduzido |
| 13 | Buff em X sobe quem bate X; dominado sai | BZ | SB §2.2 | mantido | traduzido |
| 14 | Como calcular com meta_equilibrium (viable/beaten, dominados, explorabilidade) | BZ | SB §2.2 | mantido | traduzido |
| 15 | Yomi Layer 3 | BZ | SB §2.2 | mantido | traduzido |
| 16 | Escala n(n−1)/2; 100 × 20 personagens | BZ | SB §2.2 | mantido | traduzido |
| 17 | §2.3 Sirlin: balance/fairness/depth; tiers; ajustes pontuais; justiça local × global; failsafes; elenco viável | BZ | SB §2.3 | mantido | traduzido item a item |
| 18 | §2.4 Tabela de limiares de nerf (MOBA, hero shooter, RTS, shooter militar, card game digital) | BZ | SB §2.4 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 19 | Regras do framework de MOBA (4 regras, meta diversity) | BZ | SB §2.4 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 20 | Correção do matchmaker (adjusted win rate) | BZ | SB §2.4; SKILL.md § Gotchas | mantido | + gotcha |
| 21 | Não só números (hero shooter, card games digitais) | BZ | SB §2.4; BCK §7 última linha | fundido | + linha "frustração com números justos" na tabela de sintomas; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 22 | Play rate × win rate (4 linhas) | BZ | SB §2.4 | mantido | traduzido |
| 23 | Mais forte ou mais fraco (Sirlin × Schreiber) | BZ | SB §2.4, §12 Disagreements | mantido | traduzido |
| 24 | Dados para veredito (±7 pp em 200; board game econômico) | BZ | SB §2.4; SKILL.md § Gotchas | mantido | + gotcha; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 25 | §2.5 Assimetria de início: Δ, fórmulas, tabela (xadrez, go, card games, MOBA, shooter tático), compensações | BZ | SB §2.5 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 26 | §3 Nota sobre o livro de Schreiber & Romero | BZ | SB §3 | mantido | traduzido |
| 27 | §3.1 DPS, EHP, TTK, STK; TTK é a alavanca; breakpoints; crit; EHP por tipo; cura e anti-heal | BZ | SB §3.1 | mantido | traduzido |
| 28 | Bancada example_runs_sim descrita | BZ | SB §3.1 | mantido | traduzido |
| 29 | §3.2 Tabela de fórmulas de dano/armadura (6) e fórmulas de MOBA, MMORPG e JRPG de criaturas | BZ | SB §3.2 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 30 | Como escolher a fórmula (4 perguntas) | BZ | SB §3.2; SKILL.md § Decisions | mantido | + linha de decisão |
| 31 | §3.3 Overkill, dano mínimo, guts, previsibilidade (shooter de classes) | BZ | SB §3.3 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 32 | §3.4 Leis de Lanchester, consequências, onde quebram, preditor | BZ | SB §3.4 | mantido | traduzido |
| 33 | §4.1 RPG: formas de crescimento, gap de níveis, produto, nível na fórmula, scaling, XP × poder, o que medir | BZ | SB §4.1 | mantido | traduzido |
| 34 | §4.2 Shooters: bandas de TTK (estúdios de shooter), exemplo de hero shooter tático, falloff, spread, recuo, papéis de armas, checagem de papéis, o que medir | BZ | SB §4.2 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 35 | §4.3 MOBA/hero shooter: métricas, correções (maestria, lado, composição), papéis, counterpicks, bans, o que medir | BZ | SB §4.3, início de sb2 | mantido | traduzido |
| 36 | §4.4 RTS: custo de unidade, triângulos, facções, o que medir | BZ | SB §4.4 | mantido | traduzido |
| 37 | §4.5 Luta: frame data, janelas de reação, proration/RISC/guts, street fighter moderno, esquema genérico, o que medir | BZ | SB §4.5 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 38 | §4.6 Corrida: rubber banding, race script de um racer off-road, itens de kart racer, slipstream, métricas | BZ | SB §4.6 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 39 | §4.7 Esporte: overall ponderado, Elo do futebol, Poisson, o que medir | BZ | SB §4.7 | mantido | traduzido |
| 40 | §4.8 Ação/plataforma: curva serrilhada, janelas de reação, Π pᵢ, mecânicas de perdão, o que medir | BZ | SB §4.8 | generalizado | link para mechanics-patterns → skill `game-feel` |
| 41 | §4.9 Puzzles: Jarušek/Pelánek, tabela de preditores, prática em 4 passos | BZ | SB §4.9 | mantido | traduzido |
| 42 | §4.10 Cartas/tabuleiro: primeiro turno, regra de Karsten e tabela, regressão de terrenos, frameworks de nerf (card games digitais e assimétricos), métricas 17lands, esqueleto de set, orçamento de complexidade, deckbuilders, tabuleiro sem patch | BZ | SB §4.10 | mantido | traduzido; genres.md → `game-genres` e `tabletop-game-master`; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 43 | §5.1 Hipergeométrica, comandos deck_odds, tabela de verificação, como aplicar | BZ | SB §5.1 | melhorado | `py` → `python`; números conferidos por teste |
| 44 | §5.2 PRD (tabela de C), shuffle bag/7-bag, pity e anti-duplicata, input × output, forma da distribuição, aposta (card battler mobile) | BZ | SB §5.2 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 45 | §6.1 Laços positivo/negativo, snowball, `comeback`, exemplo 17lands, mecânicas de catch-up | BZ | SB §6.1 | mantido | traduzido |
| 46 | §6.2 DDA (Hunicke, survival horror de ação, riscos) | BZ | SB §6.2 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 47 | §6.3 AI director de shooter co-op de zumbis e transferência | BZ | SB §6.3 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 48 | §7.1 Machinations; cadeias de valor de Cook (tabela e 4 regras); golden path; loops e arcos | BZ | SB §7.1 | mantido | traduzido |
| 49 | §7.2 Inflação (token de assinatura, economista de estúdio de MMO, livro) | BZ | SB §7.2 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 50 | §7.3 Curvas de XP, MMORPG de fantasia, regras de Schreiber | BZ | SB §7.3 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 51 | §7.4 Meta-progressão (Josh Ge, roguelite de ação, métrica) | BZ | SB §7.4 | mantido | traduzido; títulos de jogos comerciais → descrições genéricas (decisão do dono) |
| 52 | §7.5 Matemática idle (Pecorella) | BZ | SB §7.5 | mantido | traduzido |
| 53 | §7.6 Gacha e ética (mecânicas, modelo 69,7, regulação, garantias) | BZ | SB §7.6; DSG § Boundaries | mantido | traduzido |
| 54 | §7.7 Como medir economia | BZ | SB §7.7 | mantido | traduzido |
| 55 | §8 Elo, Glicko-2, TrueSkill, OpenSkill e tabela de escolha | BZ | SB §8 | mantido | traduzido |
| 56 | §9 Legenda de confiabilidade В/С/Н/Р | BZ | SB §9 | mantido | traduzida como P/S/U/C |
| 57 | §9.1–9.4 Tabelas de benchmarks (bandas, combate, corrida/puzzle, probabilidade/economia/amostra) | BZ | SB §9 | mantido | traduzidas linha a linha |
| 58 | §10 Quantas partidas (comandos sample_size e leitura) | BZ | SB §10 | melhorado | números conferidos por teste |
| 59 | §10 Conjuntos targets.json (tabela por tipo de jogo) | BZ | SB §10 | mantido | traduzido |
| 60 | Mediana e cauda ao mesmo tempo (lista de bandas) | BZ | SB §10 | mantido | traduzido |
| 61 | Leitura das bandas do duelo (7 chaves) | BZ | SB §10 | mantido | traduzido |
| 62 | O que não está nos conjuntos (diversidade de meta) | BZ | SB §10 | mantido | traduzido |
| 63 | §11 Ferramentas (Machinations, planilhas, scripts, Jupyter, AnyDice, TTS, papel) | BZ | SB §11 | generalizado | papel → `rapid-prototyping` |
| 64 | §12 Fontes (5 tabelas, ~75 links) | BZ | SB §12 | mantido | URLs intactas; colunas traduzidas |
| 65 | Divergências (9) | BZ | SB §12 Disagreements | mantido | traduzido |
| 66 | Lacunas (9 áreas) | BZ | SB §12 Gaps | mantido | traduzido |
| 67 | Referências relacionadas (mechanics-patterns, genres, playtesting-metrics…) | BZ | SB fim | fundido | cada arquivo agora tem destino real: mechanics-patterns e genres → `game-genres` (`reference/mechanics-patterns.md`, `reference/genres-catalog.md`); playtesting-metrics → `playtesting`; pipeline, documentation, foundations, books, design-review, architecture-code, ai-assisted-design → `game-design-doc` (`reference/`); procedural-generation → `procedural-generation`; demais regras em `balance-check.md` |
| 68 | Tabela "sintoma → solução" (mechanics-patterns.md, citada em todo o texto) | BZ | BCK §7 + skill `game-genres` `reference/mechanics-patterns.md` | fundido | arquivo traduzido inteiro na `game-genres` (decisão do dono); aqui ficou ainda uma tabela de 16 sintomas a partir do SB, com dado → regra → seção |
| 69 | SKILL.md BZ: tabela de scripts | BZ | SKILL.md § Scripts | melhorado | + coluna de códigos de saída; nota sobre UTF-16 do PowerShell |
| 70 | SKILL.md BZ: escolher bancada pelo tipo de jogo | BZ | SKILL.md § Loop passo 3 | mantido | traduzido |
| 71 | SKILL.md BZ: resolver problema — sintoma primeiro, menor mudança, aceitar só sem piora | BZ | SKILL.md § Loop 5–8; BCK §7 | fundido | critério ligado ao código de saída 0/1 |
| 72 | SKILL.md BZ: simulação mede balanço, pessoas medem experiência; agente não joga | BZ | SKILL.md intro | mantido | traduzido |
| 73 | SKILL.md BZ: 6 regras de uso da biblioteca | BZ | SKILL.md § Rules | mantido | traduzidas |
| 74 | SKILL.md BZ: modo curto (cartão de hipótese, mudança, medição, diário) | BZ | SKILL.md § Loop | mantido | traduzido |
| 75 | Pipeline etapa 7 (esquema JSONL citado por scripts e targets) | BZ | SKILL.md § JSONL row schema | generalizado | pipeline.md não está no recorte; esquema reconstituído das docstrings dos scripts e do README de targets |
| 76 | Treino "Учебный прогон" (citado por example_sim) | BZ | SKILL.md § Worked example | melhorado | refeito com números medidos nesta cópia (72,5% → 57,9%, 3 worse, código 1) |
| 77 | design-log.md (linhas de base, hipóteses, rejeitadas) | BZ | assets/design-log.md | mantido | traduzido; fonte "Б1" → tabela de sintomas |
| 78 | targets/README.md | BZ | assets/targets/README.md | mantido | traduzido |
| 79 | targets/*.json (6 arquivos) | BZ | assets/targets/ | mantido | cópia; teste de carga |
| 80 | cost_curve.py | BZ | scripts/cost_curve.py | melhorado | docstring/comentários traduzidos; testes (coeficientes, colinear, outlier, CSV com `;` e vírgula decimal, código 2) |
| 81 | deck_odds.py | BZ | scripts/deck_odds.py | melhorado | traduzido; testes dos 9 números da tabela e dos códigos 1/2 |
| 82 | design_metrics.py | BZ | scripts/design_metrics.py | melhorado | traduzido; testado ponta a ponta |
| 83 | metrics_compare.py | BZ | scripts/metrics_compare.py | melhorado | traduzido; testes de código 1 (regressão) e 0 (mesmo arquivo) |
| 84 | meta_equilibrium.py | BZ | scripts/meta_equilibrium.py | melhorado | traduzido; testes RPS uniforme, dominado = 0, CSV com célula vazia |
| 85 | sample_size.py | BZ | scripts/sample_size.py | melhorado | traduzido; testes dos 7 números de referência |
| 86 | example_sim.py | BZ | scripts/example_sim.py | melhorado | traduzido; teste de determinismo e do viés do primeiro jogador |
| 87 | example_runs_sim.py | BZ | scripts/example_runs_sim.py | melhorado | traduzido; testes de campos, round-trip de config e config inválida |
| 88 | Description (economias, loot, sink/faucet, curvas) | DE | SKILL.md frontmatter | fundido | gatilhos de loot table, currency, shop, XP curve, hoarding |
| 89 | Persona: fluxos, recompensas, progressão sem inflação nem estratégia degenerada | DE | SKILL.md intro; DSG § Economy | fundido | — |
| 90 | Protocolo: perguntas primeiro (4 perguntas) | DE, DS | DSG § Collaboration 1 | fundido | uma rodada, só o que não está respondido |
| 91 | 2–4 opções com teoria (recompensa / sistemas) | DE, DS | DSG § Collaboration 2 | fundido | as duas listas de teoria juntas |
| 92 | Rascunho incremental com esqueleto; uma seção por vez; arquivo de sessão | DE, DS | DSG § Collaboration 3 | generalizado | `production/session-state/active.md` vira exemplo opcional |
| 93 | Aprovação antes de escrever; exceção de orquestrador | DE, DS | DSG § Collaboration 4; BCK §6 | mantido | — |
| 94 | Mentalidade colaborativa (6 itens) | DE, DS | DSG § Collaboration 6 | mantido | — |
| 95 | Decisões estruturadas (rótulos, Recommended, ≤4 perguntas; sem AskUserQuestion) | DE, DS | DSG § Collaboration 5 | generalizado | funciona com ou sem widget de pergunta |
| 96 | Consciência do registro (ler, valores canônicos, propor mudança, registrar novos) | DE, DS | DSG § Registry | generalizado | caminho vira exemplo; sem registro → "um fato, um lar" da `game-design-doc` |
| 97 | Formato de saída de recompensa (tabela, aquisição esperada, piso/teto; pular se não há sorte) | DE | DSG § Reward output | melhorado | exemplo preenchido; fórmula 1/p e pity |
| 98 | Responsabilidade 1: modelo de fluxo com capacidade de sink esgotável; "não balanceado" se aberto | DE | DSG § Economy 1; SKILL.md § Gotchas | mantido | + gotcha do catálogo esgotável |
| 99 | Responsabilidade 2: tabelas de loot com pity e bad-luck protection | DE | DSG § Economy 2 | mantido | ligado a SB §5.2 |
| 100 | Responsabilidade 3: curvas como fórmula, valores nas pontas, efeito no time-to-cap | DE | DSG § Economy 3 | mantido | ligado a SB §4.1/§7.3 |
| 101 | Responsabilidade 4: psicologia de recompensa | DE | DSG § Economy 4 | mantido | — |
| 102 | Responsabilidade 5: métricas de saúde calculadas dos dados fornecidos | DE | DSG § Economy 5 | mantido | ligado a `economy-progression.json` |
| 103 | Não fazer: mecânica central, código, monetização sem aprovação, loot sem justificativa, calendário de eventos | DE | DSG § Boundaries | generalizado | papéis de agente → donos genéricos e skills |
| 104 | Reports to / coordinates with (game-designer, analytics, live-ops) | DE | DSG § Boundaries | generalizado | papéis viram skills/donos |
| 105 | Description do systems-designer (fórmulas, curvas, receitas, status) | DS | SKILL.md frontmatter | fundido | gatilhos de combat/crafting formulas |
| 106 | Formato obrigatório de fórmula (expressão, tabela de variáveis, faixa de saída, exemplo) | DS | DSG § Formula output | melhorado | exemplo bom × ruim que pega faixa errada |
| 107 | Variáveis vêm do sistema, não de convenção de gênero | DS | DSG § Formula output | mantido | — |
| 108 | Responsabilidades 1–5 (fórmulas, matrizes de interação, laços, guia de tuning, specs de simulação) | DS | DSG § Systems | mantido | specs ligadas às bancadas |
| 109 | Não fazer (direção, código, níveis, narrativa) e declinar a parte de fora | DS | DSG § Boundaries | mantido | — |
| 110 | Escalação (creative, technical/lead programmer, producer) | DS | DSG § Boundaries | generalizado | papéis genéricos |
| 111 | Description do balance-check e gatilho "check game balance" | BC | SKILL.md frontmatter | fundido | — |
| 112 | Cabeçalho de automação (yaml-helper, automation-modes) | BC | BCK §6 | generalizado | mecanismo do plugin; virou regra "pergunte; subagente devolve as opções" |
| 113 | Entrada insuficiente: FOUND/ABSENT, NOT ASSESSED, falso passe limpo, ausência de evidência | BC | BCK §0 | melhorado | + exemplo bom × ruim |
| 114 | Fase 1: domínios (combate, economia, progressão, loot, arquivo) | BC | BCK §1 | melhorado | + domínio matchups/meta |
| 115 | Fase 2: ler dados (`assets/data/`, `design/balance/`) | BC | BCK §2 | generalizado | + ScriptableObjects, CSV |
| 116 | Fase 3: registro primeiro, depois GDD por seção; sem alvos → NOT ASSESSED | BC | BCK §3 | melhorado | + targets.json como terceira fonte |
| 117 | Fase 4: comparar cada valor com o alvo; "no stated range — not judged" | BC | BCK §4 | mantido | — |
| 118 | Checagens de combate (5) | BC | BCK §4 | melhorado | + tabela STK e ponte para SB §3 |
| 119 | Checagens de economia (5) | BC | BCK §4 | melhorado | + capacidade de sink esgotável |
| 120 | Checagens de progressão (4) | BC | BCK §4 | mantido | ponte para SB |
| 121 | Checagens de loot (4) | BC | BCK §4 | mantido | ponte para SB |
| 122 | Fase 5: template do relatório | BC | BCK §5 | mantido | + FOUND/ABSENT nas fontes |
| 123 | Ordem do veredito (CRITICAL, CONCERNS, NOT ASSESSED, HEALTHY) | BC | BCK §5 | mantido | numerada |
| 124 | Fase 6: [A] corrigir, [B] salvar com data, [C] parar; rodar como subagente | BC | BCK §6 | generalizado | `/propagate-design-change` → modo sync da `game-design-doc` |

## Melhorias
- Tradução integral do systems-balance.md (1 039 linhas em russo) e de todas as docstrings, comentários e ajudas dos 8 scripts; verificado sem caracteres cirílicos.
- 21 testes `unittest` para os scripts (a fonte não tinha nenhum), incluindo o exemplo ponta a ponta e todos os números de referência citados nas tabelas.
- Exemplo trabalhado refeito com números medidos nesta cópia no Windows.
- Tabela de decisões e tabela de sintomas (dado → regra → seção) que substituem o arquivo de padrões não portado.
- Formato de fórmula com exemplo bom × ruim que mostra por que calcular as pontas.
- Domínio "matchups/meta" e `targets.json` acrescentados ao balance-check, ligando o processo qualitativo do Donchitos à medição da Betreazen.
- Comandos `python` (com nota sobre `py`/`python3` e UTF-16 do PowerShell 5).

## Decisões de fusão
- A Betreazen é a base porque traz matemática, fontes e ferramentas executáveis; os três textos do Donchitos são processo (como colaborar, como formatar fórmulas e recompensas, como checar e reportar) e viraram `designing-systems.md` e `balance-check.md`.
- economy-designer e systems-designer compartilham o protocolo colaborativo e o registro quase palavra por palavra: fundidos numa seção só, com as listas de teoria de cada um preservadas.
- O "veredito" do balance-check (qualitativo) e o `metrics_compare.py` (estatístico) convivem: o primeiro para dados de tuning sem medição, o segundo quando há baseline e re-medição; o relatório cita o segundo quando existe.
- Arquivos da Betreazen fora do recorte (pipeline.md, mechanics-patterns.md, genres.md, playtesting-metrics.md…) não foram portados aqui; os links viraram ponteiros para skills da árvore e o esquema JSONL foi reconstituído no SKILL.md. playtest-plan vai para `playtesting`, prototype-brief para `rapid-prototyping`.
- Divergência de exemplo no design-log: mantivemos "5 × worse" da fonte (contagem com todas as métricas); o exemplo do SKILL.md usa `--only "rate:win@*"` e por isso mostra 3.
- Decisão do dono (2026-11-12): títulos de jogos comerciais substituídos por descrições genéricas em `reference/systems-balance.md` e em `scripts/example_sim.py` (exemplos, tabelas de benchmarks, estúdios e texto dos links de fontes; URLs, autores e títulos de artigos acadêmicos mantidos; xadrez e go ficam por serem jogos tradicionais). As linhas de paridade afetadas registram isso na coluna Melhoria.
