---
name: boas-praticas
description: Boas práticas da casa para decidir como trabalhar — princípios (solução mais simples que não fura invariante, abstração depois do terceiro caso), como corrigir bug, adicionar funcionalidade e mudar arquitetura; fronteiras e contratos; o que testar e portões que não se afrouxam; design system por tokens; acessibilidade e UX. Use quando pedirem "boas práticas", "como devo fazer isso", "onde coloco essa regra", "o que precisa de teste", "padrão de frontend", "acessibilidade", "contrato de API", "arquitetura", ou antes de revisar/implementar algo e precisar da régua.
---

# boas-praticas — a régua de decisão

As convenções dizem *como escrever*; isto diz *como decidir*. São cinco referências;
carregue só a que o momento pede.

| Leia | Quando |
|---|---|
| [reference/como-trabalhar.md](reference/como-trabalhar.md) | antes de corrigir um bug, adicionar funcionalidade ou mudar arquitetura; ao escolher entre "simples" e "genérico"; ao decidir onde um pedaço de lógica mora |
| [reference/arquitetura.md](reference/arquitetura.md) | ao tocar fronteira entre camadas, contrato compartilhado, fixture, documento de referência, formato de erro/API, migração, autorização ou dinheiro |
| [reference/testes.md](reference/testes.md) | ao decidir o que precisa de teste, como escrevê-lo, se um teste prova algo (mutação) ou se é tentador afrouxar um portão |
| [reference/frontend-design-system.md](reference/frontend-design-system.md) | ao criar/revisar tela ou componente: tokens, cor semântica, escalas (z-index, raio, sombra), armadilhas silenciosas (classe concatenada, `transition-all`, dark mode), estados, tom do produto |
| [reference/acessibilidade-ux.md](reference/acessibilidade-ux.md) | ao criar/revisar fluxo, formulário ou diálogo: contraste, alvo de toque, foco, rótulos, feedback, papéis e permissões |

## Uso

1. Identifique o tipo de decisão e leia a referência da tabela (mais de uma, se a
   mudança cruza assuntos — ex.: tela nova com regra de permissão = design system +
   acessibilidade + arquitetura).
2. Aplique a regra literal; onde o `CLAUDE.md` do projeto registrar exceção (com motivo,
   dono e data), a exceção vence.
3. Divergência de desenho que a régua não resolve: pergunte no formato 3 opções + custo
   + 1 recomendação (`regras/02-quando-perguntar.md` do SkillTree).

As skills de revisão aplicam estas réguas: `design-reviewer` (design system),
`ux-reviewer` (acessibilidade/UX), `test-writer` (testes), `systems-thinker` (como
trabalhar/arquitetura).

## Sinais de alerta

- "É só uma listagem" para pular uma invariante.
- Helper genérico escrito no primeiro uso.
- Editar teste para fazê-lo passar.
- Hex de cor dentro de componente.

## Verificação

Para cada regra aplicada, você consegue apontar a linha da referência que a sustenta e
a evidência no código (teste, `arquivo:linha`, captura).
