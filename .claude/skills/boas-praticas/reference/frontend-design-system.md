# Frontend e design system

## Tokens antes de pixels

- Cor, espaçamento, tipografia, raio e sombra vivem em tokens (CSS custom
  properties / `@theme` / arquivo de tokens). Tema claro e escuro saem do mesmo
  conjunto.
- **Nenhum valor de cor hardcoded em componente.** Um `#` fora do arquivo de
  tokens é bug.
- Descobrir a fonte de verdade antes de revisar (`tailwind.config.*`, `@theme`,
  `:root`, config inline no `index.html`) — não assumir.
- Design system (tokens) vem **antes** de qualquer tela. Tela antes do sistema
  gera retrabalho garantido.
- Onde houver mais de um lugar de tokens (web, mobile, design), mantê-los em
  sincronia.

## Cor tem nome de significado

- Status usa nomes semânticos: `sucesso`, `atencao`, `erro`, `info` — não
  `red-50` na view.
- A view escolhe o **tom**; o pigmento é problema de um **mapa** único
  (estado → classe completa). Quando "a cor de pendência" mudar, existe um lugar
  para mudar.
- Paleta de marca é decisão de marca: não "corrigir" por convenção de outro
  projeto.

## Escalas fixas

- **Camadas (z-index)**: tabela fixa (conteúdo elevado → overlay → diálogo →
  confirmação → toast). Nunca um valor arbitrário maior que o anterior; se falta
  camada, a tabela está errada — corrija-a e migre os usos.
- **Raio**: poucos degraus com lógica (superfície / controle / pílula).
- **Sombra**: uma por papel (repouso / flutuante).
- **Breakpoints**: seguir os que já existem.
- **Ícones**: uma única biblioteca, tamanho por propriedade, cor herdada.

## Um padrão por elemento

- Catálogo de classes/componentes num lugar só (`@layer components`,
  `src/components/ui`). Precisou de padrão novo? Adicione lá e use.
- Copiar cadeia de utilitárias de outra tela e ajustar "só o raio" é como nascem
  padrões concorrentes.
- Reuso: procurar componente existente antes de reinventar.

## Armadilhas silenciosas

- **Nunca montar nome de classe por concatenação** (`bg-${cor}-500`) com
  Tailwind/purge: a classe some em produção sem erro.
- `transition-all` anima layout e engasga lista grande: usar
  `transition-colors` ou nomear a propriedade.
- Dark mode por classe: a classe vai no `<html>`; regra de fundo escrita como
  `body.dark` nunca casa.
- Menu que fecha por clique fora: tudo dele mora dentro dele, senão o botão
  irmão desmonta no `mousedown` e o clique nunca acontece.
- Animação declarada é animação usada; se o último uso sumir, o keyframe sai.
- `prefers-reduced-motion` tratado uma vez, globalmente.

## Estados

Todo componente de dados tem loading, vazio e erro com tratamento visual
coerente com os vizinhos (skeleton, spinner, ilustração) — não um
"Carregando..." cru.

## Tipo de produto define o tom

- Ferramenta de dados: densidade alta, hierarquia clara, sem hero, sem animação
  decorativa, sem espaço morto.
- Ferramenta de fundo: zero pop-up, zero modal bloqueante, zero roubo de foco;
  notificação passiva.
- "Nenhum elemento sem função."
- Diff/dado estruturado tem estrutura visual, não é `<pre>` cru; conteúdo longo
  tem navegação.
- Fluxo de segurança (ex.: segredo em quarentena) deixa claro o que foi
  detectado, onde e a consequência de cada escolha — sem induzir ao clique fácil.

## Paridade

Se a mudança existe em web e mobile, a revisão acontece nos dois.
