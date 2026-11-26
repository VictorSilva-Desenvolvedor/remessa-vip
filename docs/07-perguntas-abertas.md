# 07 — Perguntas abertas e propostas

Quando surgir dúvida nova de negócio, registre aqui com a suposição em uso e marque a
regra com ⚠️ em [02-regras-de-negocio.md](02-regras-de-negocio.md) até a resposta.

## Abertas

*(nenhuma)*

## Respondidas (2026-11-26, pelo dono do projeto)

| # | Pergunta | Resposta | Onde |
|---|---|---|---|
| P-01 | Mostrar "Para entrar no TOP 10: mais de X pacotes"? | Sim, com liga/desliga nas Configurações | RN-25 |
| P-02 | Sacos 1.000 / 700 / 500? | Sim, como padrão, editável | RN-31 |
| P-03 | Etiquetas: centena para baixo ou igual aos pacotes? | O sistema decide o padrão e é **editável quando quiser** → modo configurável por faixa (Top 3 / 4º–10º), padrão "centena para baixo" | RN-30 |
| P-04 | Empate | Fica na frente quem chegou primeiro ao total | RN-23 |
| P-05 | Campeões do mês anterior no começo do mês? | Sim, alternando nos 3 primeiros dias (editável) | RN-26 |
| P-06 | Como tirar um cliente do Telão? | Botão Inativar (reversível) | RN-40 |
| P-07 | Marcar prêmio entregue? | Sim | RN-34 |
| P-08 | Resolução do monitor vertical | Ainda não se sabe → layout proporcional, conferir no monitor real na Fase 4 | doc 03 |
| — | Fluxo de git (regra 6) | Todos os commits direto em `main`, sem co-autoria | CLAUDE.md §8 |
| — | Nome do software | **Remessa VIP** (identificador `RemessaVip`) | — |

Consequência das respostas P-02/P-03 (prêmio editável): o resultado de um mês é
**congelado** no encerramento (RN-33, `INV-08`), para que mudar a configuração não
reescreva prêmios já anunciados.

## Propostas (além do pedido)

Não entram sem aprovação. Detalhe no [BACKLOG.md](../BACKLOG.md).

| # | Ideia | Por quê |
|---|---|---|
| B-02 | Seta ↑ ao lado de quem subiu hoje | Reforça movimento; quem é ultrapassado vê |
| B-03 | "Revelação do mês" (maior crescimento vs. mês anterior) | O 1º tende a ser sempre o mesmo "peixe grande"; dá chance a quem é pequeno |
| B-04 | Meta coletiva da loja ("este mês: 18.430 pacotes") | Sensação de comunidade, mostra movimento da agência |

B-01 (campeões do mês anterior) foi aprovada e virou a RN-26.
