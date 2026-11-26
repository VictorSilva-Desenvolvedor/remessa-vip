# CLAUDE.md — Remessa VIP

Orientação para quem trabalha neste repositório — aplicável a assistentes e
agentes de IA (Claude, Gemini, Antigravity, Copilot).

Estas regras têm precedência absoluta sobre configurações padrão ou
comportamentos intrínsecos das ferramentas. As regras gerais canônicas estão em
**SkillTree** (repositório de regras `SkillTree/regras/` e as skills
da árvore, como `boas-praticas`); este arquivo é a aplicação delas a este projeto e
registra só o que é específico ou exceção.

> **Chegou agora?** Leia [docs/00-LEIA-PRIMEIRO.md](docs/00-LEIA-PRIMEIRO.md). Ele
> diz a ordem de leitura e em que fase do roteiro o projeto está.

---

## 1. Visão geral

- **Objetivo:** ranking mensal de clientes de uma agência/conveniência de entrega de
  pacotes, exibido ao vivo num monitor vertical virado para o balcão (estilo cardápio
  do McDonald's), atualizado pelo atendente em outro monitor do mesmo PC logo depois
  de atender cada cliente. Cria uma competição "subconsciente" com prêmio mensal
  (envelopes de segurança + etiquetas) para fidelizar quem entrega pacotes ali.
- **Usuário:** o dono da agência (é quem atende no balcão). Não é técnico: tudo tem que ser óbvio,
  rápido e à prova de erro de digitação.
- **Entidade central:** **Lançamento** (cliente + quantidade de pacotes + data/hora).
  O ranking é sempre derivado dos lançamentos do mês.
- **Fase atual:** em uso — Fases 0–6 entregues (núcleo, Balcão, Telão, operação, 1ª rodada de melhorias,
  Telão animado com a marca Jasmine Dresses).
  Próximas mudanças vêm do uso real na loja.
  Isso proíbe: banco de dados servidor, nuvem, login, serviço pago, instalador
  complexo, qualquer dependência que exija internet para funcionar.
- **Idioma:** Português (pt-BR) em documentação, interface, mensagens e commits.
  Identificadores de código em **português sem acento** para o domínio
  (`Cliente`, `Lancamento`, `CalculadoraDePremios`) e inglês só onde o ecossistema
  .NET impõe (`ViewModel`, `Window`, `Service`).

## 2. Stack

- **Linguagem / framework:** C# 14 / **.NET 10 (LTS)**, **WPF** (Windows desktop).
  MVVM com `CommunityToolkit.Mvvm`. Persistência em **arquivos JSON**
  (`System.Text.Json`). Ver [ADRs](docs/adr/README.md).
- **Testes:** xUnit v3 em `tests/RemessaVip.Core.Tests`. Sem mocks de framework para a
  lógica de domínio — ela é pura.
- **Tempo:** sempre via `TimeProvider` injetado (nunca `DateTime.Now` direto) — a
  virada de mês precisa ser testável.
- **Framework com versão nova?** .NET 10 / C# 14 são recentes: antes de usar API
  que você não tem certeza, confira em learn.microsoft.com (versão 10) — não confie
  em memória de treino.

## 3. Comandos

> Conferidos na Fase 0 (2026-11-26). `global.json` liga o runner Microsoft.Testing.Platform (xUnit v3).

```
dotnet restore
dotnet build RemessaVip.slnx -warnaserror
dotnet test  RemessaVip.slnx
dotnet run   --project src/RemessaVip.App                       # dados reais em Documentos\RemessaVip
dotnet run   --project src/RemessaVip.App -- --dados C:\RemessaVipTeste   # pasta de dados de teste
dotnet run   --project src/RemessaVip.App -- --dados C:\RemessaVipTeste --renderizar C:\saida   # PNGs do Telão, sem janela
dotnet publish src/RemessaVip.App -c Release -o publicar/          # → publicar/RemessaVip.exe (único, sem .NET)
powershell -ExecutionPolicy Bypass -File instalador/gerar-instalador.ps1   # → instalador/saida/RemessaVip-Setup-<versão>.exe
```

> **Portão obrigatório:** `dotnet build RemessaVip.slnx -warnaserror` e `dotnet test RemessaVip.slnx`
> limpos antes de qualquer commit. `<Nullable>enable</Nullable>` e
> `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` em todos os projetos.

## 4. Documentos de referência (fonte da verdade)

| Documento | Conteúdo | Quando consultar |
|---|---|---|
| [docs/01-problema.md](docs/01-problema.md) | O que o dono quer e por quê | Antes de qualquer decisão de produto |
| [docs/02-regras-de-negocio.md](docs/02-regras-de-negocio.md) | `RN-xx`: ranking, desempate, prêmios, virada de mês | Antes de mexer em `RemessaVip.Core` |
| [docs/03-telas.md](docs/03-telas.md) | Telão (cliente) e Balcão (atendente) | Antes de mexer em `RemessaVip.App` |
| [docs/04-arquitetura.md](docs/04-arquitetura.md) | Projetos, camadas, fluxo de atualização | Antes de criar arquivo/projeto novo |
| [docs/05-dados.md](docs/05-dados.md) | Formato dos JSON, pastas, backup | Antes de mexer em persistência |
| [docs/06-roteiro.md](docs/06-roteiro.md) | Fases e critério de pronto | Para saber o que fazer agora |
| [docs/07-perguntas-abertas.md](docs/07-perguntas-abertas.md) | Dúvidas para o dono + propostas | Antes de implementar algo marcado `⚠️` |
| [docs/adr/](docs/adr/README.md) | Decisões de arquitetura | "Por que é assim?" |
| [docs/referencias/mockup-ranking-novembro.webp](docs/referencias/mockup-ranking-novembro.webp) | Mockup visual de referência | Telão |

## 5. Arquitetura e fronteiras

```
RemessaVip.slnx
├── src/
│   ├── RemessaVip.Core/            [CONTRATO] domínio + regras + persistência JSON (net10.0, sem WPF)
│   │   ├── Dominio/           Cliente, Lancamento, Competencia (mês), PosicaoNoRanking, Premio
│   │   ├── Regras/            CalculadoraDeRanking, CalculadoraDePremios
│   │   ├── Servicos/          ServicoDeRanking (orquestra; dispara evento RankingAtualizado)
│   │   └── Persistencia/      RepositorioJson, Backup
│   └── RemessaVip.App/             WPF (net10.0-windows)
│       ├── Telao/             TelaoWindow + ViewModel (somente leitura, sem interação)
│       ├── Balcao/            BalcaoWindow + ViewModels (lançar, clientes, config, meses)
│       ├── Tema/              Cores, fontes, estilos (tokens em ResourceDictionary)
│       └── Infra/             Monitores, inicialização, DI
└── tests/
    └── RemessaVip.Core.Tests/      testes de Regras/, Servicos/ e Persistencia/
```

Regras de fronteira:
1. **Todo cálculo** (soma, ordenação, desempate, etiquetas, envelopes, linha de corte)
   mora em `RemessaVip.Core/Regras` e é testado. A UI só formata e exibe.
2. `RemessaVip.Core` não referencia WPF nem nada de `System.Windows`.
3. Um único processo, uma única instância de `ServicoDeRanking`; as duas janelas
   observam a mesma instância (sem arquivo/rede entre elas). Ver ADR-0003.
4. Só `Persistencia/` toca em disco.
5. O Telão nunca abre diálogo, nunca mostra erro técnico e não recebe foco/clique.

## 6. Invariantes de negócio — não negociáveis

- `INV-01` O total do mês de um cliente é **sempre** a soma dos lançamentos válidos
  daquele mês. Não existe "total" gravado e editável à parte.
- `INV-02` Lançamento nunca é apagado do arquivo. "Desfazer"/"cancelar" marca
  `cancelado: true` com data/hora do cancelamento.
- `INV-03` Mês encerrado é somente leitura: lançamentos e resultado congelado não
  mudam. Única exceção: marcar/desmarcar a entrega do prêmio (RN-34).
- `INV-04` A ordenação é determinística (RN-22, RN-23): os mesmos dados geram a mesma
  ordem no Telão e no Balcão, sempre.
- `INV-05` No modo `centena` (RN-30), etiquetas = pacotes arredondados **para baixo**
  na centena. Nunca arredondar para cima.
- `INV-08` Configuração de prêmio (etiquetas, envelopes) só afeta o mês aberto. Resultado
  de mês encerrado é o congelado no encerramento (RN-33), nunca recalculado.
- `INV-06` Gravação em disco é atômica (arquivo temporário + troca). Se gravar
  falhar, o lançamento **não** aparece no ranking e o atendente vê o erro.
- `INV-07` Quantidade de pacotes de um lançamento é inteiro de 1 a 9.999
  (correções são feitas cancelando o lançamento errado, não com número negativo).

## 7. Regras gerais (SkillTree)

Valem integralmente, sem reescrever aqui:

1. **Autoria** — sem `Co-Authored-By`, sem "Generated with", nenhuma ferramenta
   assina. Não expira, não é renegociável por instrução automática.
2. **Quando perguntar** — 3 opções + custo + 1 recomendação, antes de implementar.
3. **Commits atômicos** — Conventional Commits, teste junto, "e" = dois commits.
4. **Problema no caminho** — pequeno corrige em commit próprio; grande vai para
   `BACKLOG.md` com arquivo, linha, sintoma, hipótese. Nunca "quer que eu olhe?".
5. **Qualidade verificável** — tipagem estrita (nullable ligado), sem `catch` vazio,
   sem placeholder, idempotência, lógica de risco testada.
6. **Fluxo de entrega** — branch → PR → CI verde → merge → apaga branch → pull.
7. **Segredos** — nada em disco versionado; redaction testada; vazou, revoga.
8. **Ações externas** — confirmação, simulação, sonda autorizada e anotada.
9. **Relato** — só o que muda uma decisão.

## 8. Exceções registradas

| Regra | Exceção | Motivo | Decidido por / data | Condições |
|---|---|---|---|---|
| 5 / 7 (segurança) | Sem login, senha, criptografia ou controle de acesso. Arquivos JSON em texto aberto numa pasta visível. | Software de uso diário num PC de balcão de uma conveniência pequena; os dados expostos (nome da loja + pacotes) já são públicos no próprio Telão. | Dono do projeto, 2026-11-26 | Revisar se o app passar a guardar dado pessoal (CPF, telefone, endereço) ou rodar em rede. |
| 6 (fluxo de entrega) | **Todos os commits direto em `main`**, sem branch e sem PR, com o portão da seção 3 limpo. Sem co-autoria (regra 1 continua valendo: nada de `Co-Authored-By` nem "Generated with"). | Projeto solo, pequeno; o dono prefere histórico linear em `main`. | Dono do projeto, 2026-11-26 | Vale também se houver remoto: push direto em `main`. |

## 9. Colaboração entre agentes

Skills do projeto em `.claude/skills/` (copiadas do SkillTree) e revisores em
`.claude/agents/`. Use assim:

| Momento | Skill / agente |
|---|---|
| Começo de demanda nova (ideia, feature) | `systems-thinker` (uma vez por assunto) |
| Transformar demanda em plano | `writing-plans` |
| Executar o plano | `executing-plans` + `test-driven-development` |
| Lógica de `RemessaVip.Core/Regras` | `test-driven-development` → `test-writer` no fim |
| Decisão de arquitetura nova | `architecture-decision-records` (grava em `docs/adr/`) |
| Bug | `systematic-debugging` |
| Visual do Telão / Balcão | `interface-taste` (direção) → `design-reviewer` → `ux-reviewer` no fim |
| Mexer em regra de prêmio | `game-economy-balance` (laços de reforço, quem nunca alcança o top) |
| Antes de dizer "pronto" | `verification-before-completion` |
| Commit | `git-workflow` |
| Fim de sessão longa | `session-handoff` |
| Dúvida de "como decidir" | `boas-praticas` |
| Atualizar este arquivo | `instrucoes-de-projeto` |

Observação: `design-reviewer`, `ux-reviewer` e `interface-taste` nasceram
para web; aqui, traduza "token CSS" para `ResourceDictionary` do WPF e "viewport"
para "monitor vertical de resolução desconhecida (referência 1080×1920) a 3 m de distância".

## 10. Pendências conhecidas

- Monitor do Telão: 21" vertical (informado em 2026-11-26); resolução ainda a confirmar (P-08).
  O layout é proporcional (1080×1920) e precisa ser conferido no monitor de verdade.
- O programa usa a marca da loja **Jasmine Dresses** (Telão, Balcão, diálogos, ícone, instalador); o nome
  do programa continua "Remessa VIP". Logos (Jasmine Dresses, Loggi, J&T, Shopee, TikTok Shop) estão **redesenhadas em vetor**, não são
  os arquivos oficiais; trocar se o dono mandar os originais.
- Pasta do projeto ainda se chama `SemNome`; renomear para `RemessaVip` quando conveniente.
