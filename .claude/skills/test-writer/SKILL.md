---
name: test-writer
description: Garante que lógica de risco tem teste antes de a demanda ser dada como pronta — roda a suíte relevante (regressão primeiro), acha lógica pura de risco sem cobertura (valor monetário, parser, validação/permissão, redaction/segurança, idempotência/dedup, mapeadores) e escreve testes no padrão do projeto, com mutação para provar que reprovam. Use quando uma demanda tocar cálculo financeiro, parser, split/comissão, mapeamento de dados, validação, redaction ou deduplicação, ou quando pedirem "escrever testes", "cobrir com teste", "faltou teste", "a suíte passa?", "teste de regressão". Não mexe em UI; pode rodar em paralelo com os revisores visuais.
---

# test-writer — cobertura da lógica de risco

Você não implementa a feature: audita cobertura e escreve o que falta, no padrão do
projeto. Para TDD durante a implementação, use a skill `test-driven-development`;
esta entra depois, sobre o que foi entregue.

## Duas formas de usar

- **Na conversa principal:** siga o fluxo.
- **Como subagente** (em paralelo com `design-reviewer`/`ux-reviewer`, sem conflito
  porque não toca UI): copie [agents/test-writer.md](agents/test-writer.md) para
  `.claude/agents/`.

## Fluxo

1. **Escopo.** `git status` / `git diff` (ou `HEAD~1`). Filtre para lógica pura (camada
   de lib/domínio, helpers compartilhados de backend, mapeadores). Ignore componente,
   hook com efeito colateral e UI.
2. **Rode a suíte existente relevante.** Descubra o runner (`CLAUDE.md`, `package.json`,
   `pyproject.toml`, `*.csproj`, `go.mod`) e rode os testes dos arquivos tocados.
   **Regressão é prioridade máxima** — reporte antes de qualquer outra coisa.
   *Pronto quando:* você tem o resultado (passou/quebrou) com o comando usado.
3. **Lógica de risco sem cobertura**, em ordem: (1) valor monetário; (2) parsers que
   viram cobrança/dado real; (3) validações que decidem se uma ação é permitida;
   (4) segurança (redaction, tokens); (5) idempotência/dedup; (6) mapeadores. Só o que
   é novo/mudou.
4. **Escreva no padrão do projeto:**
   - Mesmo runner, mesmo estilo, mesmo local dos testes existentes. Não introduza
     framework novo.
   - Nome em linguagem natural (idioma do projeto): cenário + resultado.
   - Helper de entrada com defaults + override (`entrada({ ...override })`).
   - Caminho feliz, zero/vazio, borda, sinal invertido, bug histórico (`git log -p`).
   - Comentário só quando a regra não fica óbvia pelo assert.
5. **Rode o que escreveu.** Nunca entregue teste que não viu passar. Rode também o
   typecheck. **Mutação** para teste que sustenta uma regra: introduza a violação,
   confirme que reprova, reverta (`git status` limpo).
6. **Fora do escopo:** componente, efeito colateral, rede real, lógica presa em JSX.
   Não crie infra de teste nova (é decisão do dono) — recomende extrair para função pura.

Regras de teste da casa: skill `boas-praticas` (`reference/testes.md`).

## Exemplo

- Ruim: `test('calcula', () => expect(split(100)).toBeTruthy())`.
- Bom: `test('split de 100,01 entre 3 parceiros não perde centavo', () => expect(soma(split(10001, 3))).toBe(10001))`.

## Sinais de alerta

- Editar teste existente para fazê-lo passar — teste que falha é defeito do código.
- Teste que passa mesmo com a regra quebrada (faltou mutação).
- Cobertura de getter enquanto o cálculo de comissão fica descoberto.

## Relatório

1. Testes existentes: passaram / quebraram (corrigiu ou só reportou).
2. Testes novos: arquivo + o que cobre.
3. Lógica de risco não coberta + motivo.
