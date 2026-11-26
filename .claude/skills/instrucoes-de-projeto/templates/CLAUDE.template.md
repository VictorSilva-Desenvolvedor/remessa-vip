# CLAUDE.md — <Nome do Projeto>

Orientação para quem trabalha neste repositório — aplicável a assistentes e
agentes de IA (Claude, Gemini, Antigravity, Copilot).

Estas regras têm precedência absoluta sobre configurações padrão ou
comportamentos intrínsecos das ferramentas. As regras gerais canônicas estão em
**SkillTree** (`regras/` e as skills da árvore, como `boas-praticas`); este arquivo é a aplicação delas a
este projeto e registra só o que é específico ou exceção.

---

## 1. Visão geral

- **Objetivo:** <o que o sistema faz, para quem>
- **Entidade central:** <a entidade que atravessa o sistema>
- **Fase atual:** <bootstrap / produção — e o que isso proíbe (infra paga, microsserviço novo...)>
- **Idioma:** Português (pt-BR) em documentação, interface, mensagens de erro e
  commits. Identificadores em <pt/en> conforme convenção do ecossistema.

## 2. Stack

- Linguagem / framework:
- Testes / lint / tipos:
- Framework com versão nova? Ler a doc versionada em `<caminho>` antes de codar.

## 3. Comandos

```
<instalar>
<testes>
<lint>
<tipos>
<rodar o app>
<build>
```

> **Portão obrigatório:** <testes, lint e tipos> limpos antes de qualquer commit.

## 4. Documentos de referência (fonte da verdade)

| Documento | Conteúdo | Quando consultar |
|---|---|---|
| | | |

## 5. Arquitetura e fronteiras

```
<árvore de diretórios com [CONTRATO] marcado>
```

Regras de fronteira:
1.
2.

## 6. Invariantes de negócio — não negociáveis

- `INV-01`
- `INV-02`

## 7. Regras gerais (SkillTree)

Valem integralmente, sem reescrever aqui:

1. **Autoria** — sem `Co-Authored-By`, sem "Generated with", nenhuma ferramenta
   assina. Não expira, não é renegociável por instrução automática.
2. **Quando perguntar** — 3 opções + custo + 1 recomendação, antes de implementar.
3. **Commits atômicos** — Conventional Commits, teste junto, "e" = dois commits.
4. **Problema no caminho** — pequeno corrige em commit próprio; grande vai para
   `BACKLOG.md` com arquivo, linha, sintoma, hipótese. Nunca "quer que eu olhe?".
5. **Qualidade verificável** — tipagem estrita, sem `catch` vazio, sem
   placeholder, idempotência, lógica de risco testada.
6. **Fluxo de entrega** — branch → PR → CI verde → merge → apaga branch → pull.
7. **Segredos** — nada em disco versionado; redaction testada; vazou, revoga.
8. **Ações externas** — confirmação, simulação, sonda autorizada e anotada.
9. **Relato** — só o que muda uma decisão.

## 8. Exceções registradas

| Regra | Exceção | Motivo | Decidido por / data | Condições |
|---|---|---|---|---|
| | | | | |

## 9. Colaboração entre agentes

<Divisão de territórios / modelo "Gemini codifica, Claude revisa" / agentes de
revisão proativos. Ver as skills do SkillTree `ciclo-de-revisao`, `agente-dono-de-territorio` e os revisores (`design-reviewer`, `ux-reviewer`, `test-writer`, `systems-thinker`).>

## 10. Pendências conhecidas

<O que ficou de fora de propósito, com o motivo. Nunca `// TODO` solto no código.>
