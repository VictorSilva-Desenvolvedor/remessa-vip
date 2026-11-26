---
name: instrucoes-de-projeto
description: Monta os arquivos de instrução de um projeto novo para assistentes e agentes de IA — CLAUDE.md, GEMINI.md (ou .gemini/rules), AGENTS.md (Copilot, Codex, Cursor) e BACKLOG.md — a partir de modelos que referenciam as regras do SkillTree em vez de reescrevê-las e registram só o específico do projeto (visão, stack, comandos, fronteiras, invariantes, exceções). Use quando pedirem "criar CLAUDE.md", "configurar o projeto para o Claude/Gemini/Copilot", "AGENTS.md", "instruções do repositório", "começar projeto novo", "criar BACKLOG", "regras do projeto".
---

# instrucoes-de-projeto — CLAUDE.md, GEMINI.md, AGENTS.md e BACKLOG

O SkillTree é a fonte canônica das regras gerais (`regras/`) e das skills. Cada
repositório aplica isso ao próprio contexto e escreve só o que é dele: stack, comandos,
fronteiras, invariantes de negócio e exceções.

## Modelos

| Modelo | Vira | Para quem |
|---|---|---|
| [templates/CLAUDE.template.md](templates/CLAUDE.template.md) | `CLAUDE.md` na raiz | Claude e qualquer assistente (base comum) |
| [templates/GEMINI.template.md](templates/GEMINI.template.md) | `GEMINI.md` na raiz ou `.gemini/rules/regras-engenharia.md` | Gemini / Antigravity, inclusive no papel de implementador do ciclo de revisão |
| [templates/AGENTS.template.md](templates/AGENTS.template.md) | `AGENTS.md` na raiz ou numa subpasta | Copilot, Codex, Cursor; Claude pode ler com um `CLAUDE.md` contendo só `@AGENTS.md` |
| [templates/BACKLOG.template.md](templates/BACKLOG.template.md) | `BACKLOG.md` na raiz | dívida, ideia adiada, problema fora do tópico (regra 4) |

## Como usar num projeto novo

1. **Copie** `templates/CLAUDE.template.md` para `CLAUDE.md` (e o do Gemini/AGENTS se
   essas ferramentas participarem).
2. **Preencha as seções de projeto:** visão (objetivo, entidade central, fase e o que
   ela proíbe, idioma), stack, comandos (com o portão obrigatório antes de commit),
   documentos de referência, arquitetura com `[CONTRATO]` marcado, invariantes
   `INV-xx`. Investigue o repositório (`package.json`, `pyproject.toml`, CI, README)
   para preencher com fatos, não com suposição.
3. **Referencie as regras do SkillTree** em vez de reescrevê-las (seção 7 do modelo);
   só registre **exceções**, cada uma com o que muda, motivo, quem decidiu, data e
   condições — exceção sem esses campos não existe.
4. **Crie `BACKLOG.md`** a partir de `templates/BACKLOG.template.md`.
5. **Divisão de trabalho entre ferramentas/agentes?** Crie `review/` com a skill
   `ciclo-de-revisao` e os donos com a skill `agente-dono-de-territorio`; preencha a
   seção 9 do CLAUDE.md e a seção 3–4 do GEMINI.md (território, turno, portão).
6. **Remova** todo `<placeholder>` restante: seção que não se aplica sai ou diz por quê.

*Pronto quando:* `grep -n "<" CLAUDE.md GEMINI.md AGENTS.md` não acha placeholder de
modelo, os comandos da seção 3 rodam de verdade e o portão passa.

## Sinais de alerta

- Copiar as regras gerais inteiras para o `CLAUDE.md` — elas divergem com o tempo.
- Comando escrito de memória que não roda.
- Exceção "temporária" sem data nem dono.
- `// TODO` no código em vez da seção "Pendências conhecidas".

## Exemplo

- Ruim: "Rode os testes antes de commitar."
- Bom: "**Portão obrigatório:** `pnpm test && pnpm lint && pnpm typecheck` limpos antes
  de qualquer commit."
