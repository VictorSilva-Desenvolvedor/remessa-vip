# BACKLOG

Dívida técnica, ideia adiada e problema achado fora do tópico que não foi
corrigido na hora (regra 4). Item resolvido sai daqui no mesmo commit que o resolve.

Propostas de produto (B-xx) só entram no roteiro com aprovação do dono — ver
[docs/07-perguntas-abertas.md](docs/07-perguntas-abertas.md).

---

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

## 2026-11-26 — VIS-01 Restos claros e rigidez no Balcão escuro

- Colunas do GridView são fixas: maximizado sobra espaço à direita; abaixo de ~1250 px a
  confirmação "Sim / Não" de Lançar corta um pouco. Solução: linhas em Grid com colunas `*`.
- Sugestões empurram o formulário; ideal seria lista flutuante sobre os campos.
- A faixa "prêmios não entregues" aparece em todas as abas (o doc 03 pede só em Lançar, discreta).
- Calendário e menu de contexto escuros foram vistos só fora do popup real; conferir no PC.
- **Por que não agora:** pedem código/decisão; primeira rodada do design escuro já entregue.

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

## 2026-11-26 — DIST-01 Instalador sem assinatura digital

- **Sintoma:** ao abrir o `RemessaVip-Setup-*.exe` baixado, o SmartScreen avisa "O Windows protegeu
  o computador" (é preciso "Mais informações → Executar assim mesmo").
- **Sugestão:** certificado de assinatura de código (pago) e `SignTool` no `gerar-instalador.ps1`.
- **Por que não agora:** custo; o manual explica o aviso.

## 2026-11-26 — Repositório remoto e CI

- **Sugestão:** ao criar remoto no GitHub, adicionar Actions com `dotnet build -warnaserror`
  + `dotnet test` em `windows-latest` rodando a cada push em `main` (a exceção da regra 6
  continua: commits direto em `main`).
- **Por que não agora:** projeto ainda local.
