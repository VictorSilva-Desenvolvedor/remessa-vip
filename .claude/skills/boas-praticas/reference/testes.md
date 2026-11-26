# Testes

## O que precisa de teste

Lógica de risco, em ordem de prioridade:

1. Tudo que decide **valor monetário** (preço, boleto, comissão, split, desconto).
2. **Parsers** que alimentam cobrança real ou dado estruturado (fatura, PDF,
   manifesto HLS/DASH).
3. **Validações/regras** que decidem se uma ação é permitida (aprovação,
   elegibilidade, permissão, invariante de negócio).
4. **Segurança**: redaction de segredo, criptografia, OAuth/refresh.
5. **Idempotência e deduplicação**.
6. Mapeadores e transformações entre camadas.

Não persiga cobertura de tudo — o que é novo/mudou e é lógica pura extraível.
Lógica de risco presa em componente de UI → recomendar extrair para função pura.

## Como

- Seguir o padrão de teste que o projeto já usa (runner, estilo, local do
  arquivo). Não introduzir framework novo sem combinar antes.
- Nome do teste descreve **cenário + resultado esperado**, no idioma do projeto.
- Helper de entrada com defaults (`entrada({ ...override })`) para cada teste
  especificar só o que importa.
- Cobrir: caminho feliz, zero/vazio, borda, sinal invertido, e bugs que já
  existiram (`git log -p`).
- Comentário só quando a regra de negócio não fica óbvia pelo assert.
- **Rodar antes de reportar.** Teste não confirmado passando não é entregue.
- Rodar também o typecheck para garantir que o teste compila.

## Teste que prova pouco

Para teste estático que sustenta uma regra, faça **mutação**: introduza
localmente a violação que ele promete pegar, rode, confirme que reprova, e
**reverta** (`git status` limpo). Teste que mede a si mesmo e salvaguarda que
não guarda nada só aparecem assim.

## Portões não se afrouxam

- Teste que falha é defeito do código, nunca do teste. **Editar o teste para
  fazê-lo passar é violação de contrato.**
- Seletor de smoke não se troca para "encontrar" o elemento; classe-gancho não
  se renomeia para escapar da verificação; erro de tipo não vira `any`.
- Duplo de teste não substitui sonda contra a API real (regra 8).

## Sem suíte ainda?

Declarar no `CLAUDE.md` qual é o portão (typecheck, smoke, captura de tela) e
quando cada um roda. Quando a suíte entrar, começar pela camada de funções
puras.

## Verificação de UI

- Compilar não é evidência de que a interface está correta: **executar o app**.
- Regressão visual (baseline pixel a pixel) não avalia se a tela ficou boa nem se
  a funcionalidade funciona ponta a ponta — são duas auditorias separadas:
  design e funcional (clicar de fato no fluxo).
- Critério visual avaliado sem abrir a imagem da captura não conta.
