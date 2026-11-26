# BACKLOG

Dívida técnica, ideia adiada e problema achado fora do tópico que não foi
corrigido na hora (regra 4). Item resolvido sai daqui no mesmo commit que o resolve.

Propostas de produto (B-xx) só entram no roteiro com aprovação do dono — ver
[docs/07-perguntas-abertas.md](docs/07-perguntas-abertas.md).

---

## 2026-11-26 — UX-01 Cancelar da lista não pede confirmação

- **Arquivo:** `src/RemessaVip.App/Balcao/LancarView.xaml` (botão Cancelar), `LancarViewModel.Cancelar`.
- **Sintoma:** um clique cancela na hora; a única volta é lançar de novo, o que muda a hora do
  lançamento e pode mudar o desempate (RN-23).
- **Sugestão:** confirmação inline ("Cancelar? Sim / Não") ou `Restaurar` no Core.
- **Por que não agora:** decisão de produto (achado do ux-reviewer na Fase 2).

## 2026-11-26 — UX-02 Cliente cadastrado com nome digitado errado

- **Arquivo:** `LancarViewModel.EscolherSugestao`.
- **Sintoma:** Enter em "Cadastrar" grava o cliente antes do lançamento; nome com erro de digitação
  vira cliente fantasma (corrige-se renomeando ou inativando na aba Clientes; há aviso na tela).
- **Sugestão:** só criar o cliente quando o lançamento for confirmado.
- **Por que não agora:** muda o fluxo; decidir com uso real.

## 2026-11-26 — UX-03 Lançamento em outro dia não aparece em "Lançamentos de hoje"

- **Sintoma:** só dá para desfazer com Ctrl+Z (se for o último da sessão); o histórico da aba
  Clientes não tem Cancelar.
- **Sugestão:** botão Cancelar no histórico do cliente, ou lista "recentes" em vez de "de hoje".
- **Por que não agora:** decisão de produto.

## 2026-11-26 — UX-04 Restaurar backup troca todos os arquivos

- **Arquivo:** `src/RemessaVip.Core/Persistencia/Backup.cs` (`Restaurar`).
- **Sintoma:** se só um arquivo estragou, a restauração volta também os que estavam bons (perde
  lançamentos do dia além do necessário). Os arquivos atuais ficam guardados em `backup/quebrado-*`.
- **Sugestão:** restaurar só o(s) arquivo(s) que não abrem.
- **Por que não agora:** decisão de produto; caso raro.

## 2026-11-26 — UX-05 Pontos não verificados em execução

- **ESC do Telão em tela cheia:** depende de `Activate()` vencer o `WS_EX_NOACTIVATE`; conferir no
  monitor real. Se falhar, o botão "Fechar Telão" do Balcão resolve.
- **Tab nos botões "Marcar entregue"/"Cancelar"** dentro das listas; **Telão reabrindo** ao
  ligar/desligar monitor (`SystemEvents.DisplaySettingsChanged`).
- **Por que não agora:** o dono recusou controle da tela; validar no uso real (Fase 4).

## 2026-11-26 — UX-06 Detalhes visuais menores

- Aviso de prêmios só olha o mês anterior (meses mais antigos com prêmio pendente não avisam).
- "a entregar" com o mesmo peso de "entregue em dd/MM" na aba Meses anteriores.
- Campos `Campo` do Tema com ~34 px (alvo 40 px); botão desabilitado com opacidade 0,45 (< 4,5:1).
- Telão em prévia abre centralizado e pode cobrir o Balcão.
- **Por que não agora:** baixa severidade; juntar numa passada de polimento.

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
