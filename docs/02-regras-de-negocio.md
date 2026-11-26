# 02 — Regras de negócio

Cada regra tem um código `RN-xx`. Código de `RemessaVip.Core/Regras` e seus testes citam o
código da regra no nome do teste (ex.: `RN23_empate_fica_na_frente_quem_chegou_primeiro`).

As perguntas P-01 a P-08 foram respondidas em 2026-11-26 (ver
[07-perguntas-abertas.md](07-perguntas-abertas.md)); nenhuma regra abaixo é suposição.
Regra marcada **⚙️** tem valor padrão decidido pelo sistema e **é editável pelo
dono nas Configurações** a qualquer momento.

---

## Competência (mês)

**RN-01 — Mês de calendário.** A competição vale do dia 1 às 00:00 até o último dia
às 23:59:59, no fuso do computador da loja. Identificador da competência: `AAAA-MM`.

**RN-02 — Virada automática.** Quando o relógio passa para um mês novo, o app:
1. encerra a competência anterior e **congela o resultado final** dela (RN-33) — os
   lançamentos ficam somente leitura (`INV-03`);
2. começa a nova com todos zerados;
3. o título do Telão passa a ser o do mês novo.
O app verifica a virada ao abrir e a cada minuto enquanto aberto (o PC pode ficar
ligado na virada).

**RN-03 — Título.** `RANKING DE {NOME DO MÊS EM MAIÚSCULAS}` (ex.: `RANKING DE
NOVEMBRO`). Nome do mês em pt-BR, sem o ano. (O subtítulo `DESTAQUES DO MÊS` saiu do Telão
em 11/2026 para dar lugar à marca da loja e ao Top 15.)

## Lançamentos

**RN-10 — O que é.** Um lançamento é: cliente, quantidade de pacotes, data/hora,
e se foi cancelado. Quantidade inteira de **1 a 9.999** (`INV-07`).

**RN-11 — Data.** Por padrão, agora. O atendente pode escolher outro dia **do mês
corrente** (esqueceu de lançar ontem). Data futura ou de mês encerrado é recusada.

**RN-12 — Correção.** Não se edita a quantidade de um lançamento: cancela-se o errado
e lança-se o certo. Cancelar é permitido só na competência aberta. O lançamento
cancelado continua no arquivo (`INV-02`) e some da soma.

**RN-13 — Desfazer rápido.** `Ctrl+Z` no Balcão cancela o **último lançamento feito
nesta sessão**, com aviso visível do que foi desfeito.

## Total e ranking

**RN-20 — Total do mês.** Soma das quantidades dos lançamentos **não cancelados** do
cliente na competência (`INV-01`).

**RN-21 — Quem entra no ranking.** Clientes ativos com total do mês **maior que zero**.
Cliente inativo não aparece no Telão (os lançamentos dele continuam guardados).

**RN-22 — Ordenação.** Por total do mês, do maior para o menor.

**RN-23 — Desempate (P-04).** Com totais iguais, fica na frente **quem atingiu
aquele total primeiro** (data/hora do último lançamento válido mais antiga). Se ainda
empatar, ordem alfabética do nome de exibição. As posições são sempre sequenciais
(1º, 2º, 3º… — nunca dois "3º").

**RN-24 — Telão mostra o Top 15.** O 11º ao 15º aparecem no Telão **sem prêmio** (quem está
perto do Top 10 se vê e corre atrás); o prêmio continua só no Top 10 (RN-30, RN-31). Do 16º
para baixo aparece só no Balcão. (Era Top 10 até 11/2026; decidido pelo dono em 26/11/2026.)

**RN-25 — Linha de corte ⚙️ (P-01).** Se houver 10 ou mais no ranking, o Telão mostra
no rodapé quantos pacotes tem o 10º colocado: *"Para entrar no TOP 10: mais de 1.250
pacotes"*. (Com menos de 10 no ranking, não mostra.) Ligado por padrão; liga/desliga
nas Configurações.

**RN-26 — Campeões do mês anterior ⚙️ (P-05).** Nos primeiros **3 dias** do mês
(editável; 0 desliga), o Telão alterna a cada **~20 s** entre o ranking do mês novo e
a tela **"CAMPEÕES DE {MÊS ANTERIOR}"** com o Top 3 do resultado congelado (RN-33):
posição, nome, pacotes e prêmio. Sem resultado anterior (primeiro mês de uso), não
alterna.

**RN-27 — Seta de subida (B-02).** No Telão, ao lado do nome de quem está numa posição melhor
do que estava à meia-noite de hoje, aparece uma seta dourada. Quem entrou no ranking hoje não
ganha seta (não tinha posição antes). A seta some na virada do dia.

## Prêmios

**RN-30 — Etiquetas ⚙️ (P-03).** A regra das etiquetas é **configurável**, separada
para o **Top 3** e para o **4º ao 10º**. Cada faixa escolhe um modo:

| Modo | Etiquetas | 2.360 pacotes | 248 | 99 |
|---|---|---|---|---|
| `centena` (padrão das duas faixas) | total **arredondado para baixo** na centena (`INV-05`) | 2.300 | 200 | 0 |
| `exato` | igual ao total de pacotes | 2.360 | 248 | 99 |

O padrão segue a mensagem do dono (2.360 → 2.300). Trocar o modo vale na hora para
o mês aberto; **não** altera meses encerrados (resultado congelado, RN-33).

**RN-31 — Envelopes de segurança (Top 3) ⚙️ (P-02).** Quantidade fixa por posição,
editável nas Configurações. Valores iniciais: 1º = 1.000, 2º = 700, 3º = 500.
(Até 11/2026 o prêmio se chamava "sacos de segurança"; no arquivo `config.json` a chave
continua `sacosPorPosicao` e, no resultado congelado, `sacos` — ver docs/05-dados.md.)

**RN-32 — Prêmio exibido é "parcial".** Durante o mês o Telão mostra quanto cada um
*vai ganhar se o mês acabasse agora*, com a configuração vigente. O valor definitivo
é o congelado no encerramento.

**RN-33 — Resultado final congelado.** Ao encerrar o mês (RN-02), o app grava no
arquivo do mês o resultado final do Top 10 — posição, cliente, pacotes, etiquetas e
envelopes **calculados com a configuração daquele momento**. Mudar a configuração depois
nunca muda um resultado congelado. O Balcão mostra esse resultado e exporta em CSV.

**RN-34 — Entrega do prêmio (P-07).** Na aba *Meses anteriores*, cada premiado tem
**"Marcar como entregue"**, que grava a data/hora da entrega (e pode ser desmarcado
em caso de clique errado). A lista mostra quantos faltam entregar e o Balcão avisa
"Há prêmios de Outubro não entregues" enquanto faltar algum. É a **única** alteração
permitida num mês encerrado (`INV-03`).

## Clientes

**RN-40 — Cadastro (P-06).** Cliente tem: nome de exibição (o que aparece no Telão,
até 24 caracteres), ativo/inativo e observação livre opcional (só no Balcão).
**Inativar** (botão na aba Clientes) tira do Telão na hora, guarda os lançamentos e
pode ser desfeito com **Reativar**. Cliente não é excluído. Sem CPF,
telefone ou endereço — isso tiraria o projeto da exceção de segurança.

**RN-41 — Cadastro na hora.** Se o atendente digita um nome que não existe, o Balcão
oferece "Cadastrar *Loja da Moda*" no próprio fluxo de lançamento, sem trocar de tela.

**RN-42 — Nome único.** Dois clientes ativos não podem ter o mesmo nome de exibição
(comparação sem diferenciar maiúscula/minúscula e acento).

**RN-43 — Renomear.** Renomear muda o nome em todo lugar, inclusive no histórico
(o vínculo é pelo id, não pelo nome).

## Exibição

**RN-50 — Números.** Formato pt-BR com separador de milhar: `5.178`.

**RN-51 — Nome longo.** Nome que não cabe é reduzido com reticências no Telão; nunca
quebra a linha nem diminui a fonte de uma linha só.

**RN-52 — Rodapé.** Frase motivacional configurável. Padrão: *"Seu resultado
constrói nossa parceria. Continue evoluindo!"*

**RN-53 — Fundo animado do Telão ⚙️.** Quatro fundos, escolhidos nas Configurações: *Preto e
dourado* (padrão), *Verde Jasmine*, *Rosa noturno* e *Claro (rosa e creme)*. Todos com etiquetas
caindo. Trocar o fundo vale na hora, inclusive com o Telão aberto. Não muda nenhum número.
(Decidido pelo dono em 26/11/2026.)
