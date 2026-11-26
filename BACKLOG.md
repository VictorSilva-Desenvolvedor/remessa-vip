# BACKLOG

Dívida técnica, ideia adiada e problema achado fora do tópico que não foi
corrigido na hora (regra 4). Item resolvido sai daqui no mesmo commit que o resolve.

Propostas de produto (B-xx) só entram no roteiro com aprovação do dono — ver
[docs/07-perguntas-abertas.md](docs/07-perguntas-abertas.md).

---

## 2026-11-26 — B-02 Indicador de subida

- **Sugestão:** seta ↑ discreta ao lado de quem subiu de posição hoje.
- **Por que não agora:** precisa guardar a posição do início do dia; validar com uso real.

## 2026-11-26 — B-03 "Revelação do mês"

- **Sintoma (hipótese):** o Top 3 tende a ser sempre os mesmos grandes; os pequenos
  param de olhar (laço de reforço do "rico fica mais rico").
- **Sugestão:** destaque para maior crescimento % sobre o mês anterior (mínimo de
  pacotes para valer). Analisar com a skill `game-economy-balance`.
- **Por que não agora:** muda regra de prêmio — decisão do dono.

## 2026-11-26 — B-04 Meta coletiva

- **Sugestão:** "Este mês a agência já enviou 18.430 pacotes" no rodapé.
- **Por que não agora:** pode expor volume do negócio; decisão do dono.

## 2026-11-26 — Telão em outro PC/TV

- **Sintoma:** ADR-0003 assume um PC só.
- **Sugestão:** se surgir, expor o snapshot por HTTP local e um Telão em navegador.
- **Por que não agora:** não há pedido; adiciona rede e segunda peça.

## 2026-11-26 — Repositório remoto e CI

- **Sugestão:** ao criar remoto no GitHub, adicionar Actions com `dotnet build -warnaserror`
  + `dotnet test` em `windows-latest` rodando a cada push em `main` (a exceção da regra 6
  continua: commits direto em `main`).
- **Por que não agora:** projeto ainda local.
