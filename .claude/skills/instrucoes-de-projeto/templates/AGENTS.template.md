# AGENTS.md — <Nome do Projeto / subpasta>

Instruções para agentes de código genéricos (Copilot, Codex, Cursor, Claude via
`@AGENTS.md`). Para Claude, o `CLAUDE.md` da mesma pasta pode conter só
`@AGENTS.md` para reaproveitar este arquivo.

## Antes de escrever código

- <Framework> nesta versão tem mudanças que quebram o que você aprendeu: leia a
  documentação versionada em `<caminho ou URL versionada>` antes de codar.
  Respeite avisos de depreciação.
- Leia o `CLAUDE.md` da raiz: as regras de lá valem aqui.

## Regras essenciais (SkillTree)

- Sem coautoria nem assinatura de IA em commit/PR/tag.
- Dúvida de desenho: 3 opções + custo + 1 recomendação, e esperar.
- Commits atômicos com teste junto.
- Problema fora do tópico: corrige em commit próprio ou registra em `BACKLOG.md`.
- Tipagem estrita, sem `catch` vazio, sem placeholder, idempotente.
- Nada de segredo em código, log ou commit.

## Comandos desta pasta

```
<dev>
<build>
<testes>
<typecheck>
```

## Território

<o que este agente pode e não pode editar>
