# Arquitetura e fronteiras

## Documentos são fonte da verdade

- Markdown versionado no repositório é a fonte atual (SAD, TDD, API Spec,
  Database Design, prompt de sistema da IA). Snapshots `.docx` antigos são
  histórico — não se editam nem se usam como referência.
- Regra de negócio crítica **não se reimplementa de memória**: usa-se como está
  no documento, e mudar o algoritmo exige atualizar o documento junto.
- O `CLAUDE.md` resume decisões e aponta para os documentos; não duplica o
  conteúdo operacional de um agente (o arquivo do agente é a fonte dele).

## Fronteiras físicas

- Domínio puro não importa biblioteca externa de I/O, UI ou formato de arquivo.
- Adaptadores (PDF, HTTP, git, editor) ficam isolados atrás de interface. O
  adaptador pode usar a lib do formato que lê, nunca a lib de outra camada.
- Camadas não se conhecem além do contrato: coleta não conhece git; git não
  conhece o editor; layout não conhece a fonte do dado.
- Nenhuma camada de domínio importa a UI.

## Contratos

- Arquivos de contrato são marcados (`[CONTRATO]`) e **só mudam por decisão
  registrada** (item de `review/` ou pergunta ao dono), nunca de carona num
  commit de implementação.
- Contrato compartilhado entre agentes é **somente leitura** para quem não é
  dono. Precisa de campo novo? Registra e sinaliza; não adiciona.
- UI é construída contra **fixture** que implementa o contrato de consulta, com
  os casos feios incluídos (vazio, primeiro uso, erro, dado enorme, item em
  quarentena). Quando a implementação real entra por injeção de dependência, a
  UI não muda uma linha — se mudar, acoplou em algo que não era o contrato.

## Proveniência de conteúdo

Quando uma camada só apresenta (layout, template, render), ela decide posição,
tamanho, cor e peso — **nunca o conteúdo**. Toda string visível vem do modelo/
plano; falta um rótulo, ele falta no plano. Um teste de proveniência abre a
saída gerada e reprova qualquer texto que não venha do modelo.

## API e dados

- Formato de erro padrão único (ex.: `{error_code, message, trace_id, details}`).
- Endpoint novo: documentado na spec antes do merge + teste de contrato.
- `snake_case` em JSON e SQL; convenção da linguagem no código interno.
- Migração de banco sempre versionada; nunca alterar schema à mão em produção.
- Serviço expõe `/health` e `/ready`.
- Autorização real mora no backend/banco (RLS); guarda de rota na UI é só UX.
- Valores monetários em centavos (inteiro), nunca float.
- Assistente de IA nunca faz consulta livre ao banco: só consultas pré-definidas.
- Conteúdo gerado por IA com confiança baixa não publica sem revisão humana.
