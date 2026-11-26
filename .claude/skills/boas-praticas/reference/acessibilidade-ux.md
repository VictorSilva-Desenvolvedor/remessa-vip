# Acessibilidade e UX

## Contraste e tamanho

- Texto funcional: contraste mínimo **4.5:1** (WCAG AA). Cinza claro
  (ex.: `stone-400` sobre branco ≈ 2.6:1) só para traço decorativo, nunca para
  texto que carrega informação sozinho.
- **Desabilitado não é invisível**: botão desabilitado continua legível
  (~5:1), só lê como desligado.
- Piso de **11px** para texto de interface, mesmo rótulo decorativo; 12px+ para
  leitura longa.
- Conferir contraste também no tema escuro e em cor de marca sobre branco.

## Alvo de toque

- Mínimo **44×44px** para botão e botão-ícone (WCAG 2.5.5, Apple, Google).
- Elemento clicável (linha, card) não é só um ícone de 16px.

## Teclado e foco

- Anel de foco próprio com `focus-visible` (não `focus`), via `outline` para
  funcionar sobre qualquer fundo.
- Todo `role="dialog"`/`role="menu"`: foco vai para o primeiro focável ao abrir,
  **Tab/Shift+Tab presos dentro**, **Esc fecha**, foco volta para quem abriu. Um
  hook único para isso — não duplicar a lógica por tela.
- `aria-modal="true"` promete conteúdo inerte por trás: cumprir a promessa.

## Rótulos

- Todo `input`/`select` tem `label` associado (não só placeholder).
- Botão sem texto visível tem `aria-label`.

## Fluxo e navegação

- Menos passos até a ação principal, sem esconder informação.
- Campos do geral para o específico, do obrigatório para o opcional.
- Modal e wizard têm caminho de volta/cancelar.
- Ação primária óbvia; ação destrutiva/secundária não compete com ela.

## Feedback

- Loading em toda chamada assíncrona — nunca tela "morta".
- Mensagem de erro compreensível por quem não é dev; nunca vazar
  `error.message` técnico.
- Sucesso só depois de validar o resultado real da integração.
- Ação destrutiva ou irreversível pede confirmação.
- Toast/alerta pelo componente do sistema, nunca `alert()` nativo.

## Papéis e permissões

- Toda tela nova decide explicitamente quem fica de fora. Papel novo não herda
  acesso.
- A tela degrada bem para papéis com menos dados: sem seção vazia sem
  explicação, sem erro por dado que só existe para admin.
- Quem tem permissão específica vê tela funcional, não reaberta mas quebrada.
- Dado protegido (ex.: contato antes da compra) é mascarado pela regra na lib,
  não pela view.
