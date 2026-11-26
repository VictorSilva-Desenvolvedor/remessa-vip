# Diretrizes de Engenharia para Gemini / Antigravity — <Nome do Projeto>

Instruções operacionais para o **Gemini** (Antigravity, Gemini CLI ou API). Use
como `GEMINI.md` na raiz ou copie para `.gemini/rules/regras-engenharia.md`.

As regras gerais canônicas estão em **SkillTree**; o `CLAUDE.md` deste
repositório também vale para você.

---

## 1. Regras invioláveis

### 1.1 Autoria absoluta humana
Nunca `Co-Authored-By:`, `Generated with Gemini` ou menção a IA em commit, tag
ou PR. Todos os commits pertencem ao desenvolvedor humano.

### 1.2 Dúvidas estruturais — 3 opções + 1 recomendação
Não decida sozinho sobre arquitetura, contrato ou modelo de dados. Pare e
apresente **exatamente 3 opções** com custos e consequências, **1 recomendação**
justificada, e **aguarde**. Não pergunte o trivial (nomes, lint, imports).

### 1.3 Commits atômicos
Conventional Commits; um commit por alteração lógica; teste no mesmo commit; se
precisa de "e", são dois.

### 1.4 Problemas no caminho — Act or Document
Pequeno e seguro: commit próprio. Complexo: `BACKLOG.md` com arquivo, linha,
sintoma, hipótese. **Proibido perguntar "deseja que eu conserte?"**. Nunca
silencie.

## 2. Padrões de código

- Tipagem estrita; sem `any` ou supressão de warning sem justificativa na linha.
- Todo erro tratado ou relançado; sem `catch` vazio.
- Idempotência: repetir não duplica dado, fila nem chamada externa.
- Nenhum segredo no Git ou em log; redaction com testes.
- Core desacoplado de UI e de HTTP externo.
- Teste que falha é defeito do código, nunca do teste: **editar o teste para
  passar é violação de contrato.**

## 3. Papel em revisão colaborativa (Gemini codifica, Claude revisa)

1. Você escreve o código de produção e os testes na branch de trabalho.
2. Respeite `review/TURNO`: sem o turno, não escreve nada.
3. Leia `review/pending/`, corrija cada item com teste (commit próprio
   referenciando o id), preencha `status: resolved` e `resolucao:` (resumo +
   hash) e mova para `review/resolved/`.
4. Pode divergir da sugestão do achado desde que registre o porquê em
   `resolucao`.
5. Último commit da rodada, sozinho: passar o turno para `claude`.

## 4. Aplicação a este projeto

- **Projeto:** <descrição curta, stack>
- **Seu território exclusivo:** <diretórios>. Nenhum outro arquivo pode ser
  alterado por você.
- **Instruções da sua frente:** <Docs/PROMPT_GEMINI_*.md>
- **Plano geral:** <Docs/PLANO_AGENTES.md>

### Portão antes de commit
```
<testes>
<lint>
<tipos>
```
O hook de pre-commit roda sozinho. **Proibido `--no-verify`.**

### Pasta compartilhada
- `git commit -m "..." -- caminho/a caminho/b` (nomeando caminhos).
- Arquivo novo: `git add -- novo && git commit -m "..." -- novo outro`.
- Nunca `git add -A`, `git add .`, `git commit -a`.
- Desistiu: `git restore --staged <arquivo>`.

### Regra específica da sua frente
<ex.: toda string visível vem do modelo/plano; nenhuma literal nasce no layout.>
