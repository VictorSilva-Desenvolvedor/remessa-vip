# Como trabalhar

As convenções dizem *como escrever*. Isto diz *como decidir* — vale igual para
bug, funcionalidade nova e refatoração.

## Princípios

- **A solução mais simples que não fura invariante.** Simples é não inventar
  camada. Mas simplicidade nunca é atalho em invariante de negócio — "é só uma
  listagem" não dispensa a regra.
- **Abstração depois do terceiro caso.** Dois usos parecidos são coincidência; o
  helper genérico escrito no primeiro vira parâmetro que ninguém sabe para que
  serve.
- **Legibilidade acima de esperteza.** Nome sai do vocabulário canônico do
  domínio (tipos centrais), não de sinônimo improvisado. Função curta, uma
  responsabilidade.
- **Entrega é bloco completo e funcional.** Sem `TODO` como resposta final.
- **Consistência antes de gosto pessoal.** Antes de introduzir padrão, procure o
  que já existe. Dois padrões concorrentes com adoção quase igual é a dívida mais
  cara, porque ninguém sabe qual é o certo e unificar custa varredura.
- **Cada pedaço no seu lugar.** Regra, cálculo e preço em função pura na camada
  de lógica; estado em contexto/store; estilo em mapa de tokens; rótulo em
  constante; acesso na configuração de navegação. A view chama e renderiza.
- **Não duplicar regra que já vive na lib.** A view chama a função, não repete a
  condição.

## Ao corrigir um bug

1. **Reproduza** antes de mexer.
2. **Ache a causa raiz.** As falhas caras são silenciosas e a view quase nunca é
   a culpada (classe purgada, elo de seed quebrado, truncamento silencioso de
   lista, ordem de declaração).
3. **Corrija o mínimo.** Não reescreva o módulo para consertar uma condição.
4. **O conserto mora onde a regra mora**, com o ID da regra no comentário. ID não
   se renumera.
5. Se possível, **teste que reproduz o bug** entra junto.
6. **Explique em duas frases** o que mudou e por quê.

## Ao adicionar funcionalidade

1. Requisito ambíguo? Assuma a leitura mais razoável e **declare a suposição**.
2. **Toca invariante de negócio?** Então a invariante é o primeiro requisito, não
   ajuste no fim — e se houver divergência de desenho, regra 2.
3. Entenda **para onde o pedido vai**: que decisão alimenta, quem usa (qual
   papel), o que acontece depois. Proponha o que falta junto, sem bloquear.
4. Papel ou módulo novo entra conscientemente nas permissões — **nada herda
   acesso**.
5. Feche pelo portão de verificação do projeto.

## Ao mudar arquitetura

1. Explique o trade-off em relação ao documento de arquitetura.
2. Contrato de API mudou → atualize a especificação no mesmo trabalho.
3. Schema mudou → migração versionada + atualização do design de banco.
4. Dependência pesada nova (banco, broker, serviço) só com o documento de
   arquitetura atualizado.
5. Não introduzir linguagem nova sem discussão prévia.

## O que evitar

- Dependência nova sem necessidade clara. Biblioteca a mais é superfície a mais.
- Decidir acesso na view por comparação de papel solta.
- Mudança fora do escopo misturada no commit.
- Comentário que parafraseia a linha seguinte.
- Infra de escala (Kubernetes, microsserviço novo, serviço pago) em fase de
  bootstrap — novo domínio vira pacote no monólito até o gatilho documentado.
- Custo: preferir ferramentas gratuitas; dependência paga exige decisão explícita.
