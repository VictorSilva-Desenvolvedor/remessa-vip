# 01 — O problema

Resumo das conversas com o dono da agência (nov/2026). Fonte primária: as mensagens dele; o
mockup em [referencias/mockup-ranking-novembro.webp](referencias/mockup-ranking-novembro.webp)
é ilustrativo ("não tão espalhafatoso").

## Quem é

O dono tem uma agência/conveniência onde vendedores (lojas, revendedores) deixam
pacotes para envio. Esses clientes vão lá **todo dia** — faz parte da rotina deles.

## O que ele quer

Uma **tabela de ranking mensal**, num **monitor vertical perto do balcão, virado
para o cliente**, no estilo "cardápio do McDonald's". Nada impresso.

- Mostra os clientes do mês com a **quantidade de pacotes** entregue.
- Top 3 em destaque, com o **prêmio** que vão ganhar.
- 4º ao 10º em lista: posição, nome, pacotes e quantas etiquetas vão ganhar.
  Exemplo dele: `4º  LOJA DA MODA | 2360 pacotes  …  + 2300 etiquetas`.
- Título: **"RANKING DE {MÊS}"** — ele gostou do jeito do mockup e não quer mudar.

## Como ele trabalha

- Ele sabe o número **na hora** em que termina de atender: "tinha 3000 e hoje trouxe
  mais 200 → adiciono 200 no nome dele".
- Quer **atualizar de outro monitor**, ligado ao **mesmo computador**, sem mexer no
  monitor do cliente.
- O ranking já é o caderno dele: não precisa de outro controle.
- Pediu algo **fácil de mexer e atualizar manualmente, diariamente**. Ele se diz
  leigo no assunto — a interface precisa ser à prova de erro.

## Por que (o objetivo real)

1. **Competição subconsciente.** Os clientes já estão lá todo dia; ver o próprio
   nome subindo cria vontade de trazer mais.
2. **Imagem de organização.** Mostrar números expostos e um prêmio mensal passa uma
   estrutura que "ninguém mais faz".
3. **Ganhar clientes da concorrência.** Um vendedor entre duas agências a 2 km
   escolhe a que tem a "brincadeira" com prêmio todo mês.
4. **Trazer os "peixes grandes"** com o tempo.
5. **Sem tomar tempo de ninguém.** Ninguém pode ficar esperando por causa disso.

Comportamentos que ele espera:

- Quem está em **10º** vai querer ver todo dia quanto está a soma do mês.
- Quem está em **11º para baixo** vai ficar olhando se entrou no ranking.

## O que isso implica para o software

| Fala / objetivo | Requisito |
|---|---|
| "atualizar assim que atender o cliente" / "ninguém espera" | Lançar em ≤ 5 s, só teclado, sem confirmação extra |
| "de outro monitor no mesmo PC" | Duas janelas, um processo, cada uma no seu monitor |
| "na tela em tempo real" | Telão atualiza no instante do lançamento |
| "arquivo bem editável" | Dados em JSON legível numa pasta visível + tela de edição no Balcão |
| "ranking de mês X" | Competência mensal com virada automática |
| 11º quer ver se entrou | Linha de corte visível (RN-25) |
| leigo | Sem configuração técnica; erros em português simples |
| uso diário, conveniência pequena | Sem login/segurança pesada (exceção no CLAUDE.md) |
