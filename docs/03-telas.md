# 03 — Telas

Duas janelas no mesmo programa. Cada uma no seu monitor.

```
 Monitor do atendente (horizontal)          Monitor do cliente (vertical 1080×1920)
┌───────────────────────────────┐          ┌──────────────────┐
│ BALCÃO                         │  mesmo   │   RANKING DE     │
│ Cliente: [Loja da Mo|      ]   │  PC,     │   NOVEMBRO       │
│ Pacotes: [ 200 ]   [Enter]     │  mesmo   │  1º 2º 3º cards  │
│ ✓ +200 Loja da Moda → 4º       │ processo │  4º … 10º lista  │
│ Lançamentos de hoje …          │ ───────▶ │  linha de corte  │
└───────────────────────────────┘ ao vivo  └──────────────────┘
```

---

## Telão (o cliente vê)

**Objetivo:** ser lido de relance, a 2–4 m, por quem está esperando no balcão.

### Comportamento

- Tela cheia, sem borda, sem barra de título, sem cursor, sempre no monitor escolhido
  nas configurações (lembrado entre aberturas).
- Não recebe foco sozinho: clique sem querer não tira o teclado do Balcão. **Clicar no Telão e
  apertar ESC fecha o Telão** (outra tecla devolve o teclado ao Balcão). Reabrir pelo botão do Balcão.
- Não reage a outro clique. Nunca mostra diálogo ou erro técnico (regra de
  fronteira 5 do CLAUDE.md). Se algo der errado, continua mostrando o último ranking válido.
- Atualiza **no mesmo instante** do lançamento no Balcão.
- **Tela toda animada (pedido do dono, 11/2026):** fundo com etiquetas caindo (RN-53), luzes
  passeando, medalhas com reflexo, aura pulsando no 1º, ícones de prêmio flutuando, reflexo descendo
  pela lista a cada ~11 s e entrada em cascata ao abrir. Enfeites a 30 quadros/s.
- **Troca de posição (o foco):** as posições são fixas e cada conteúdo novo desliza do lugar antigo
  ao novo. Quem **sobe** viaja por cima de todos em 1,3–2,2 s (mais longe = mais tempo), cresce um
  pouco no meio, passa 10 px do lugar e assenta, com um clarão que acompanha a viagem. Quem é
  **empurrado** desce em ~1 s, um instante depois. Quem **entra** no Telão vem de baixo da tela.
  Chegar ao **pódio** solta etiquetas coloridas do cartão (mais para quem vira 1º). O total
  "corre" do valor antigo ao novo (~1,4 s) e um "+400" sobe e some ao lado dele (cancelamento:
  "−30"). Código em `Telao/RankingDoTelaoView.xaml.cs`.
- **Monitor: 21" vertical (informado pelo dono em 11/2026); resolução ainda a confirmar (P-08).** O layout é desenhado numa
  superfície de referência **1080×1920** e escalado proporcionalmente para o monitor
  real (ex.: `Viewbox` com `Stretch=Uniform`, faixas laterais pretas se a proporção não
  for 9:16). Conferir em 1080×1920, 2160×3840 e 1200×1920, com escala do Windows de
  100% a 150%. Na Fase 4, ajustar no monitor de verdade.
- **Campeões do mês anterior (RN-26):** nos primeiros dias do mês, alterna a cada ~20 s
  com uma tela "CAMPEÕES DE OUTUBRO" (Top 3 congelado, mesmos cards do pódio). Transição
  em fade de ~400 ms; nunca alterna enquanto uma animação de troca de posição está rodando.

- **Abrir/fechar:** abre sozinho ao iniciar (configuração `telao.abrirAoIniciar`) e pelo botão
  "Abrir/Fechar Telão" no topo do Balcão. Monitor: o configurado; se não houver, o primeiro que
  não é o principal, preferindo um na vertical. Só com o monitor principal, abre como janela de
  prévia redimensionável.
- **Imagem sem janela:** `RemessaVip.exe --dados <pasta> --renderizar <saída>` gera
  `telao-ranking.png`, `telao-campeoes.png` e `telao-fundo-<fundo>.png` (os quatro fundos, RN-53)
  em 1080×1920, sem abrir nada e com as animações paradas — para revisão e manual.

### Layout (de cima para baixo) — referência: mockup

| Bloco | Conteúdo | Notas |
|---|---|---|
| Marca | Logo **Jasmine Dresses** (cabide + vestido de pétalas + nome cursivo) à esquerda; selo pequeno "Ponto de Coleta" com Loggi, J&T Express, Shopee e TikTok Shop à direita | Redesenhados em vetor (não são os arquivos oficiais). O símbolo também é o ícone do programa e a marca do Balcão e do instalador |
| Título | Coroa, `RANKING DE` + `NOVEMBRO` | RN-03 |
| Cards 1º–3º | Medalha com louro e coroa (ouro/prata/bronze) · nome · pacotes (grande) · painel de prêmio **desenhado**: envelope + quantidade, etiqueta + quantidade | RN-30, RN-31 |
| Lista 4º–10º | `4º │ Nome │ 2.360 │ [etiqueta] +2.300` | Legenda PACOTES / ETIQUETAS uma vez, acima |
| Faixa do Top 10 | Entre o 10º e o 11º: "Para entrar no TOP 10: mais de 1.180 pacotes" (sem linha de corte: "O TOP 10 GANHA PRÊMIO") | RN-25 |
| Lista 11º–15º | Igual, **sem prêmio**, um pouco mais apagada | RN-24 |
| Rodapé | Troféu + frase | RN-52 |

Posições vazias (mês começando, menos de 10 clientes): linha com `—` discreta, não
some — o espaço vazio também convida a entrar.

### Direção visual

- Quatro paletas (RN-53) com as mesmas chaves em `Telao/Paletas/*.xaml`; um acento para o que se
  ganha (dourado nas escuras, verde-oliva no claro); prata/bronze só nas medalhas do 2º/3º.
- **Animado, mas o texto manda** (mudou em 11/2026, a pedido do dono: "o ranking estava fraco"):
  etiquetas caindo e brilhos ficam **atrás** dos cartões, translúcidos; os cartões são quase opacos.
- Tipografia de display pesada e condensada para números; números com algarismos
  tabulares (não "dançam" quando mudam).
- Tamanhos mínimos na superfície de referência de 1080 px de largura: posição/total da lista ≥ 44 px; nomes da
  lista ≥ 40 px; números dos cards ≥ 72 px.
- Contraste texto/fundo ≥ 7:1 (lido de longe, com reflexo da loja).
- Tokens (fontes, tamanhos, raios, durações, formas, metais) em `Telao/TemaTelao.xaml`; cores que
  mudam com o fundo em `Telao/Paletas/` (os do Balcão ficam em `Tema/Tema.xaml`); nada de cor solta em XAML de tela. Use a skill `interface-taste` para fechar a direção antes
  de construir.

---

## Balcão (o atendente usa)

**Objetivo:** lançar uma entrega em **até 5 segundos, só com o teclado**, sem tirar
o olho do cliente por mais que isso.

### Estrutura e visual (Fase 5)

- **Escuro, "irmão do Telão":** grafite, um único acento dourado (ação principal e o que é do
  ranking), Bahnschrift. Tokens e contrastes medidos em `Tema/Tema.xaml`.
- **Barra lateral:** marca (coroa + REMESSA VIP), navegação com ícones (Lançar, Ranking, Clientes,
  Meses anteriores, Configurações; a atual com barra dourada), cartão do Telão (situação + Abrir/
  Fechar) e a dica do Ctrl+Z.
- **Cabeçalho da área:** data de hoje, "RANKING DE {MÊS}" em dourado e três números do mês: no
  ranking, pacotes no mês e líder. Abaixo, as faixas de erro de gravação e de prêmios pendentes.
- Imagens de cada aba: `RemessaVip.exe --dados <pasta> --renderizar <saída>` (sem abrir janela).

### Aba "Lançar" (abre nela, foco no campo Cliente)

Fluxo principal:

1. Digita parte do nome → lista de sugestões filtra na hora (sem diferenciar acento
   e maiúscula; os clientes do topo do mês aparecem primeiro).
2. `Enter` escolhe a primeira sugestão (setas trocam). Nome que não existe → opção
   **"Cadastrar *Fulano*"** (RN-41).
3. Foco pula para **Pacotes**. Digita `200` → `Enter`.
4. Lançado. Mensagem verde grande por ~6 s (avisos de desfeito/erro: ~8 s):
   `✓ +200 para Loja da Moda — total 3.200 — agora em 4º (subiu 2)`.
5. Campos limpam e o foco volta para **Cliente**.

Abaixo: **Lançamentos de hoje** (hora, cliente, pacotes, botão *Cancelar*).
`Ctrl+Z` desfaz o último (RN-13), com mensagem mostrando o que foi desfeito. Vale em qualquer
campo da aba Lançar; nas caixas de texto das outras abas, Ctrl+Z desfaz a digitação. Segurar a
tecla não repete. `Tab` no campo Cliente aceita a sugestão marcada, como o `Enter`.

Validações com mensagem em português simples, no próprio campo (nada de janela
modal no fluxo principal): "Digite um número de 1 a 9.999", "Escolha um cliente".

Campo de data opcional (recolhido por padrão): "Lançar em outro dia deste mês".

### Aba "Ranking"

Mesmo ranking do Telão, **completo** (11º para baixo também), com total, etiquetas,
distância para o de cima ("faltam 120 para passar a Loja X"). Útil para responder o
cliente que pergunta "quanto eu tô?".

### Aba "Clientes"

Lista com busca. Cadastrar, renomear, observação. Botão **Inativar** (tira do Telão
na hora) / **Reativar** — RN-40. Inativos aparecem num filtro "Mostrar inativos".
Ver histórico de lançamentos de um cliente no mês.

### Aba "Meses anteriores"

Escolhe o mês → resultado final congelado (RN-33) → botão **Exportar CSV**.
Cada premiado tem **Marcar como entregue** / **Desmarcar** (RN-34), com a data da
entrega. No topo: "Faltam entregar: 3 de 10". Enquanto faltar algum, a aba Lançar
mostra um aviso discreto "Há prêmios de Outubro não entregues".

### Aba "Configurações"

As mudanças só valem ao clicar em **Salvar** (há aviso de "mudanças não salvas" e botão
**Descartar**); aí valem na hora para o mês aberto e aparecem no Telão. Meses encerrados
não mudam (`INV-08`).

- Monitor do Telão (lista os monitores; botão "Identificar" mostra o número em cada um).
- Abrir / fechar o Telão.
- **Etiquetas** — modo do Top 3 e modo do 4º–10º: "Arredondar para baixo na centena"
  (padrão) ou "Igual aos pacotes", com prévia ("2.360 pacotes → 2.300 etiquetas") — RN-30.
- Envelopes por posição (1º/2º/3º, padrão 1.000/700/500) — RN-31.
- Frase do rodapé — RN-52.
- Mostrar linha de corte (liga/desliga, padrão ligado) — RN-25.
- Dias mostrando os campeões do mês anterior (padrão 3; 0 desliga) — RN-26.
- Pasta dos dados (só exibe e abre no Explorer; trocar é avançado).
- Iniciar com o Windows (liga/desliga).

### Erros

- Falha ao gravar: faixa vermelha fixa no topo do Balcão — "Não consegui salvar o
  último lançamento. Ele NÃO entrou no ranking. Tente de novo." (`INV-06`).
- Arquivo de dados ilegível ao abrir: o app abre o último backup bom e avisa qual.
