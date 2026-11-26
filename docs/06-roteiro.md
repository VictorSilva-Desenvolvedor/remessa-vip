# 06 — Roteiro (o caminho a seguir)

Uma fase por vez. Cada fase vira um plano detalhado com a skill `writing-plans`
(salvo em `docs/planos/AAAA-MM-DD-fase-N.md`) e é executada com `executing-plans`.
Fase só termina quando o **critério de pronto** foi verificado de verdade
(`verification-before-completion`) e a tabela de [00-LEIA-PRIMEIRO.md](00-LEIA-PRIMEIRO.md)
foi atualizada.

---

## Fase 0 — Preparação

- [x] Perguntas P-01 a P-08 respondidas (2026-11-26) — [07-perguntas-abertas.md](07-perguntas-abertas.md).
- [x] Exceção da regra 6 decidida: todos os commits direto em `main`, sem co-autoria.
- [x] `git init` (branch `main`), `.gitignore` já existe.
- [x] Criar a solution e os projetos:
  ```
  dotnet new sln --name RemessaVip --format slnx
  dotnet new classlib -n RemessaVip.Core -o src/RemessaVip.Core -f net10.0
  dotnet new wpf      -n RemessaVip.App  -o src/RemessaVip.App  -f net10.0
  dotnet new xunit3   -n RemessaVip.Core.Tests -o tests/RemessaVip.Core.Tests -f net10.0
  dotnet sln RemessaVip.slnx add src/RemessaVip.Core src/RemessaVip.App tests/RemessaVip.Core.Tests
  dotnet add src/RemessaVip.App reference src/RemessaVip.Core
  dotnet add tests/RemessaVip.Core.Tests reference src/RemessaVip.Core
  ```
  (template instalado com `dotnet new install xunit.v3.templates`; ele criou o `global.json`
  que liga o runner Microsoft.Testing.Platform — necessário para `dotnet test`)
- [x] `Directory.Build.props` na raiz: `Nullable=enable`, `TreatWarningsAsErrors=true`,
      `ImplicitUsings=enable`, `LangVersion=latest`.
- [x] Remover os `README.md` provisórios de `src/*` e `tests/*` quando os projetos existirem
      (o conteúdo deles já está nos docs).

**Pronto quando:** `dotnet build RemessaVip.slnx -warnaserror` e `dotnet test RemessaVip.slnx` passam
(com um teste trivial) e o primeiro commit está feito.

**Skills:** `git-workflow`.

---

## Fase 1 — Núcleo (regras + dados) — *a fase mais importante*

TDD puro em `RemessaVip.Core`. Nenhuma tela ainda.

- [x] `Dominio/`: `Cliente`, `Lancamento`, `Competencia`, `PosicaoNoRanking`, `ConfiguracaoPremios`.
- [x] `Regras/CalculadoraDeRanking` — RN-20 a RN-24 (incluindo desempate e inativos).
- [x] `Regras/CalculadoraDePremios` — RN-30 (modos `centena`/`exato` por faixa; a tabela
      do doc 02 vira teste), RN-31.
- [x] `Regras/LinhaDeCorte` — RN-25.
- [x] `Regras/Encerramento` — congelar resultado do Top 10 com a configuração vigente
      (RN-33, `INV-08`); marcar/desmarcar entrega (RN-34); mês encerrado recusa todo o resto (`INV-03`).
- [x] `Regras/CampeoesDoMesAnterior` — mostrar ou não, conforme dia do mês e configuração (RN-26).
- [x] `Regras/Validacoes` — RN-10, RN-11, RN-42.
- [x] `Persistencia/RepositorioJson` + `Backup` — formatos do doc 05, gravação atômica,
      arquivo inválido → erro legível.
- [x] `Servicos/ServicoDeRanking` — Lancar, Cancelar, DesfazerUltimo, clientes; evento
      `RankingAtualizado`; falha de gravação não altera o ranking (`INV-06`).
- [x] Virada de mês em `ServicoDeRanking.VerificarVirada()` com `FakeTimeProvider` (RN-02) —
      sem classe `RelogioDeCompetencia` separada (ver [plano](planos/2026-11-26-fase-1.md)).

**Pronto quando:** todas as RN de 01 a 43 têm teste (inclusive "mudar a configuração não
altera mês encerrado") com o código da regra no nome; os
exemplos de [exemplos/](exemplos/) carregam e geram o ranking esperado; `test-writer`
não acha lógica de risco sem cobertura.

**Skills:** `test-driven-development`, `test-writer`, `boas-praticas`.

---

## Fase 2 — Balcão (lançar)

- [x] Composição no `App.xaml.cs` (sem contêiner de DI); instância única (mutex + sinal que traz o Balcão para frente).
- [x] Aba **Lançar** com o fluxo de 5 passos do doc 03 — só teclado.
- [x] Lançamentos de hoje + Cancelar + `Ctrl+Z`.
- [x] Aba **Ranking** completa (com 11º+ e "faltam X").
- [x] Aba **Clientes** (com Inativar/Reativar).
- [x] Faixa de erro de gravação.
- [x] Publicar no GitHub: repositório público `remessa-vip`, commits direto na `main`, sem co-autoria.
- [ ] Cronometrar o fluxo no PC (≤ 5 s cliente existente; ≤ 10 s cliente novo) — teste manual do dono.

**Pronto quando:** cronometrado, um lançamento de cliente existente leva ≤ 5 s só com
teclado; cliente novo ≤ 10 s; `ux-reviewer` passou.

**Skills:** `interface-taste`, `ux-reviewer`, `design-reviewer`.

---

## Fase 3 — Telão

- [x] `Telao/TemaTelao.xaml` com os tokens próprios do Telão (contraste ≥ 7:1 medido no arquivo).
- [x] `TelaoWindow` em tela cheia no monitor escolhido, sem foco nem cursor; layout em
      superfície de referência 1080×1920 escalada proporcionalmente (P-08).
- [x] Cards 1º–3º, lista 4º–10º, linha de corte, rodapé — doc 03.
- [x] Tela "CAMPEÕES DE {MÊS}" alternando nos primeiros dias (RN-26).
- [x] Atualização ao vivo pelo evento do serviço; animação de troca de posição ≤ 600 ms.
- [x] Estados: mês vazio, menos de 10, nome longo, número grande — conferidos em PNG gerado por `--renderizar`.
- [x] Botão Abrir/Fechar Telão no Balcão; com um monitor só, o Telão abre como janela de prévia.
- [ ] Conferir no monitor vertical de verdade: tela cheia, escala, legível a 3 m (teste manual do dono).

**Pronto quando:** testado em janela simulada 1080×1920, 2160×3840 e 1200×1920, a 100%
e 150% de escala; legível a 3 m (teste real: foto do monitor a 3 m, dá para ler o 10º?);
`design-reviewer` e `ux-reviewer` passaram.

**Skills:** `interface-taste`, `design-reviewer`, `ux-reviewer`.

---

## Fase 4 — Operação na loja

- [x] Aba **Configurações** (monitor + "Identificar", regra de etiquetas com prévia,
      envelopes, frase, linha de corte, dias de campeões, iniciar com Windows).
- [x] Limitar a frase do rodapé a ~60 caracteres no Balcão (no Telão ela cabe em 2 linhas e o resto vira "…").
- [x] Aba **Meses anteriores** + marcar entregue + exportar CSV (RN-33, RN-34).
- [ ] Conferir o Telão no monitor real do dono e ajustar tamanhos (P-08).
- [x] Backup diário com retenção de 60 dias; restauração ao detectar arquivo inválido.
- [x] ESC fecha o Telão (clicar nele dá o foco; outra tecla devolve ao Balcão).
- [x] `dotnet publish` single-file → `publicar/RemessaVip.exe` (134 MB), testado com `--renderizar`.
- [ ] Testar o `.exe` num Windows sem .NET instalado (no PC da loja).
- [x] `docs/manual-do-dono.md`: uma página, com prints, "como lançar / como corrigir /
      como trocar o monitor / onde estão os dados / o que fazer no dia 1º".

**Pronto quando:** o dono usa um dia inteiro na loja sem precisar de ajuda.

**Skills:** `verification-before-completion`, `session-handoff` (entregar o contexto).

---

## Fase 5 — Melhorias (depois de uso real)

Escolhidas pelo dono em 2026-11-26 (o resto segue no [BACKLOG.md](../BACKLOG.md)):

- [x] UX-01 — "Cancelar" pede "Cancelar? Sim / Não" na própria linha.
- [x] UX-02 — cliente novo só é criado junto com o lançamento (`CadastrarELancar`).
- [x] UX-03 — Cancelar também no histórico do cliente (aba Clientes), com a mesma confirmação.
- [x] UX-04 — restaurar backup troca só o arquivo estragado.
- [x] B-02 — seta dourada no Telão para quem subiu de posição hoje (RN-27).
- [x] Novo design do Balcão: escuro, "irmão do Telão", navegação lateral, números do mês no topo.

## Fase 6 — Telão animado com a marca da loja (2026-11-26)

Pedido do dono: monitor de 21" vertical; logo Jasmine Dresses só no Telão; transportadoras pequenas
no canto; 4 fundos animados com etiquetas caindo; sacos viram envelopes de segurança; Top 15; troca
de posição longa e fluida; prêmio desenhado, não só texto.

- [x] Sacos de segurança → envelopes de segurança (código, telas, CSV, docs; chaves antigas no JSON).
- [x] RN-24 — Telão mostra o Top 15; 11º–15º sem prêmio.
- [x] RN-53 — fundo animado escolhido nas Configurações (3 escuros + 1 claro).
- [x] Marca Jasmine, selo Ponto de Coleta, medalhas com louro, prêmio com ícones (tudo em vetor).
- [x] Troca de posição animada, contagem do total, "+N", etiquetas estourando no pódio.
- [ ] Conferir no monitor de 21" de verdade: legibilidade a 3 m e fluidez das animações no PC da loja.
- [ ] Se o dono tiver os arquivos oficiais das logos, trocar os desenhos em vetor por eles.

Próximas candidatas só depois de ~2 semanas de uso real. Mudança em regra de prêmio passa por
`game-economy-balance` e `systems-thinker`.
