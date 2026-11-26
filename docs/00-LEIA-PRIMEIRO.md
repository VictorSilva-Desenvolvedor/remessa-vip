# Leia primeiro — o caminho a seguir

Este é o mapa do projeto **Remessa VIP**. Quem chega (pessoa ou agente) lê nesta ordem:

1. [../CLAUDE.md](../CLAUDE.md) — regras do repositório, stack, fronteiras, invariantes.
2. [01-problema.md](01-problema.md) — o que o dono precisa e por quê.
3. [02-regras-de-negocio.md](02-regras-de-negocio.md) — como o ranking e os prêmios funcionam.
4. [03-telas.md](03-telas.md) — Telão (cliente vê) e Balcão (atendente usa).
5. [04-arquitetura.md](04-arquitetura.md) e [05-dados.md](05-dados.md) — como é construído.
6. [06-roteiro.md](06-roteiro.md) — **o que fazer agora**, fase por fase.
7. [07-perguntas-abertas.md](07-perguntas-abertas.md) — o que ainda depende do dono.
8. [../BACKLOG.md](../BACKLOG.md) — ideias adiadas e dívidas.

## Onde estamos

| Fase | Situação |
|---|---|
| Fase 0 — Preparação | ✅ concluída (2026-11-26) |
| Fase 1 — Núcleo (regras + dados) | ✅ concluída (2026-11-26) — 127 testes |
| Fase 2 — Balcão (lançar) | ✅ concluída (2026-11-26) — falta cronometrar no PC da loja |
| Fase 3 — Telão | ✅ concluída (2026-11-26) — falta conferir no monitor vertical real |
| Fase 4 — Operação na loja | ✅ código pronto (2026-11-26) — falta o dia de uso na loja |
| Fase 5 — Melhorias | ✅ primeira rodada (2026-11-26): UX-01..04, seta de subida, Balcão escuro |
| Fase 6 — Telão animado | ✅ (2026-11-26): marca Jasmine, Top 15, 4 fundos, envelopes, troca de posição animada — falta ver no monitor de 21" |

> Quem concluir uma fase atualiza esta tabela no mesmo commit.

## O sistema em uma frase

Um programa Windows com **duas janelas** no mesmo PC: o **Telão** (monitor vertical
virado para o cliente) mostra o ranking do mês ao vivo; o **Balcão** (monitor do
atendente) serve para lançar "+200 pacotes para a Loja da Moda" em poucos segundos.

## Glossário

| Termo | Significado |
|---|---|
| **Cliente** | Vendedor/loja que traz pacotes para a agência enviar. Aparece no ranking pelo *nome de exibição*. |
| **Lançamento** | Registro de uma entrega: cliente + quantidade de pacotes + data/hora. |
| **Competência** | O mês do ranking (ex.: `2026-11`). |
| **Total do mês** | Soma dos lançamentos válidos do cliente na competência. |
| **Telão** | Janela em tela cheia no monitor vertical, só exibição. |
| **Balcão** | Janela de trabalho do atendente (lançar, clientes, configurações). |
| **Etiquetas** | Prêmio: pacotes do mês arredondados para baixo na centena. |
| **Envelopes de segurança** | Prêmio extra fixo do 1º, 2º e 3º lugares. |
| **Linha de corte** | Total do 10º colocado — quanto alguém precisa para entrar no Top 10. |
