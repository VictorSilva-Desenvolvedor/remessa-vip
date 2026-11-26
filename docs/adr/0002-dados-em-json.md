# 0002 — Dados em arquivos JSON, um por mês

- **Status:** Aceita
- **Data:** 2026-11-26

## Contexto

O dono pediu algo "bem editável". O volume é minúsculo (~600 lançamentos/mês).
Ele precisa conseguir achar, copiar e, em último caso, olhar os dados sem programa
especial. Segurança forte não é requisito (exceção no CLAUDE.md).

## Alternativas consideradas

| Opção | Prós | Contras |
|---|---|---|
| **JSON em Documentos\RemessaVip** | Legível no Bloco de Notas, backup = copiar pasta, zero dependência | Sem transação; precisa de gravação atômica feita à mão |
| SQLite | Transação, consulta | Arquivo binário: "editável" só com ferramenta; dependência nativa |
| Planilha Excel como fonte | O dono já conhece | Ler/gravar `.xlsx` é frágil, arquivo aberto no Excel trava a gravação |
| Um JSON só com tudo | Simples | Cresce para sempre; mês encerrado misturado com o aberto |

## Decisão

`clientes.json` + `config.json` + um `meses/AAAA-MM.json` por competência, com
gravação atômica (`.tmp` + `File.Move` com sobrescrita) e backup diário. Totais nunca gravados —
sempre calculados (`INV-01`). Formatos em [../05-dados.md](../05-dados.md).

## Consequências

- Mês encerrado vira arquivo que nunca mais muda (`INV-03`) — fácil de arquivar.
- Edição manual é possível, mas só com o app fechado; o app valida ao abrir.
- Exportação para Excel é por CSV (RN-33), não usando Excel como banco.
- Se um dia houver mais de um PC, esta decisão cai (ver BACKLOG).
