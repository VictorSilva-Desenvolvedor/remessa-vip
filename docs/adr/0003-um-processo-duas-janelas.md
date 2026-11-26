# 0003 — Um processo, duas janelas

- **Status:** Aceita
- **Data:** 2026-11-26

## Contexto

O Telão (monitor vertical do cliente) e o Balcão (monitor do atendente) estão no
**mesmo computador**. O Telão tem que mudar no instante do lançamento.

## Alternativas consideradas

| Opção | Prós | Contras |
|---|---|---|
| **Um processo, duas `Window`** | Estado compartilhado em memória, atualização instantânea, um `.exe` | Fechar o processo fecha os dois |
| Dois programas lendo o mesmo arquivo | Independentes | `FileSystemWatcher` instável, concorrência de arquivo, atraso |
| Programa + servidor local + navegador | Telão em qualquer tela da rede | Peças demais para uma conveniência |

## Decisão

Um processo WPF. Uma instância de `ServicoDeRanking` (singleton na DI) publica um
snapshot imutável a cada mudança; `TelaoViewModel` e `BalcaoViewModel` assinam. O
Telão é uma `Window` sem borda posicionada nos limites do monitor configurado.
Instância única garantida por mutex.

## Consequências

- Sem sincronização, sem rede, sem atraso.
- Se o app fechar, o Telão some: por isso "iniciar com o Windows" e confirmação ao
  fechar o Balcão.
- Telão em outro PC/TV da rede fica fora do escopo (BACKLOG).
