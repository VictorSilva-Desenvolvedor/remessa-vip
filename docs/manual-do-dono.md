# Remessa VIP — manual do balcão

Uma página para quem usa no dia a dia. O programa tem duas janelas:

- **Balcão** — no seu monitor. É onde você lança os pacotes.
- **Telão** — no monitor vertical virado para o cliente. Só mostra; não precisa mexer.

![Telão com o ranking do mês](manual/telao-ranking.png)

---

## Instalar (uma vez)

1. Abra o arquivo **`RemessaVip-Setup-1.1.0.exe`** (mande por WhatsApp, pendrive ou e-mail).
   - Como o arquivo não tem assinatura digital, o Windows pode mostrar "O Windows protegeu o
     computador". Clique em **Mais informações** → **Executar assim mesmo**.
2. Siga o assistente: **Avançar** → marque se quer atalho na Área de Trabalho → **Instalar**.
   Não pede senha de administrador.
3. No fim, deixe marcado **Abrir o Remessa VIP agora**. O Balcão aparece e o Telão abre sozinho
   no monitor vertical.
4. Na aba **Configurações**, confira o monitor do Telão (o botão **Identificar** mostra o número de
   cada monitor) e deixe marcado **Abrir o Remessa VIP quando o Windows ligar**. Clique em **Salvar**.

**Atualizar para uma versão nova:** abra o instalador novo por cima; ele fecha o programa, troca e
mantém tudo. **Desinstalar:** Configurações do Windows → Aplicativos → Remessa VIP. Os dados (ranking,
clientes, cópias) continuam em `Documentos\RemessaVip`.

## Lançar pacotes (o dia todo)

![Balcão: aba Lançar](manual/balcao-lancar.png)

Na aba **Lançar**, só com o teclado:

1. Digite parte do nome do cliente → **Enter** (ou Tab).
2. Digite a quantidade de pacotes → **Enter**.
3. Pronto: aparece em verde `✓ +200 para Loja da Moda — total 3.200 — agora em 4º (subiu 2)` e o
   Telão já mudou.

- **Cliente novo:** digite o nome inteiro; aparece **＋ Cadastrar "Nome"** → Enter. Ele só é
  cadastrado quando você confirmar o lançamento (desistiu com Esc? nada é criado).
- **Esqueceu de lançar ontem:** marque **Lançar em outro dia deste mês** e escolha o dia.

## Corrigir um engano

- **Acabou de lançar errado:** aperte **Ctrl+Z**. O último lançamento é desfeito.
- **Foi um lançamento mais antigo de hoje:** em **Lançamentos de hoje**, clique em **Cancelar** na
  linha e confirme em **Sim**.
- **Foi em outro dia do mês:** aba **Clientes** → escolha o cliente → **Cancelar** no lançamento → **Sim**.
- Depois, lance de novo o número certo. (Lançamento não se edita; cancela e lança de novo.)
- **Nome do cliente errado:** aba **Clientes** → escolha o cliente → corrija → **Salvar nome**.
- **Cliente que não deve mais aparecer:** aba **Clientes** → **Inativar**. Dá para reativar depois.

## Quando o cliente pergunta "quanto eu tô?"

Aba **Ranking**: mostra todo mundo (inclusive do 11º para baixo) e quanto falta para subir uma posição.

## Telão

- **Fechar:** clique no Telão e aperte **ESC**. Ou use o botão **Fechar Telão** no topo do Balcão.
- **Abrir de novo:** botão **Abrir Telão** no topo do Balcão.
- **Clicou no Telão sem querer?** Ele fica com o teclado até você apertar uma tecla: **ESC** fecha o Telão; qualquer
  outra tecla devolve o teclado ao Balcão (essa primeira tecla não é digitada, então aperte de novo).
- **Sem um segundo monitor ligado**, o Telão abre como uma janela de prévia no seu monitor.
- **Trocar o monitor do Telão:** aba **Configurações** → **Monitor** → **Salvar**. Se o Telão estiver aberto, ele muda
  de monitor sozinho. Escolher o monitor em que o Balcão está faz o Telão cobrir o Balcão.
- **Vai desligar ou trocar o monitor do Telão de lugar?** Feche o Telão antes (botão **Fechar Telão**) e abra de novo
  depois que o monitor estiver ligado.

## Seta de subida

No Telão, quem subiu de posição hoje ganha uma setinha dourada ao lado do nome. Ela some à
meia-noite.

## Virada do mês (dia 1º)

Não precisa fazer nada. À meia-noite do dia 1º o programa:

- fecha o mês que acabou e guarda o resultado final (os prêmios ficam valendo como estavam);
- começa o ranking novo, zerado;
- nos 3 primeiros dias, o Telão alterna com **"CAMPEÕES DE {MÊS}"** — quem ganhou o mês que passou.

![Tela de campeões do mês anterior](manual/telao-campeoes.png)

## Entregar os prêmios

1. Aba **Meses anteriores** → escolha o mês.
2. Ao entregar o prêmio a alguém, clique **uma vez** em **Marcar entregue** na linha dele. Clicou sem querer?
   Clique em **Desmarcar** na mesma linha.
3. Enquanto faltar entregar, o Balcão mostra um aviso amarelo no topo. O aviso é só do mês que acabou de fechar;
   os meses mais antigos você confere nesta aba.
4. **Exportar para Excel (CSV)** gera uma planilha com a lista, na pasta `exportacoes` (dentro de
   `Documentos\RemessaVip`). O botão **Abrir planilha** abre no Excel. Se o Excel já estiver com essa planilha
   aberta, feche-o antes de exportar de novo; o programa avisa na própria aba.

## Mudar prêmios e textos

Aba **Configurações** → **Salvar**. Vale na hora para o mês atual; meses fechados não mudam.

Nada vale antes de clicar em **Salvar**: enquanto houver mudança sem salvar, aparece um aviso amarelo embaixo.
**Descartar mudanças** volta tudo para o que estava salvo. Número errado (ou frase em branco) aparece em
vermelho junto do campo e o **Salvar** só segue depois de acertar.

- **Etiquetas:** "arredondar para baixo na centena" (2.360 → 2.300) ou "igual aos pacotes".
- **Envelopes de segurança** do 1º, 2º e 3º.
- **Frase do rodapé** (até 60 letras).
- **"Para entrar no TOP 10"** ligado ou desligado.
- **Fundo animado** do Telão: Preto e dourado, Verde Jasmine, Rosa noturno ou Claro. Vale na hora.
- **Dias mostrando os campeões** (0 desliga; no máximo 31).

## Onde estão os dados

Na pasta **Documentos\RemessaVip** (botão **Abrir pasta** em Configurações).

- Copiar essa pasta para um pendrive guarda tudo.
- Há cópias automáticas dos últimos 60 dias na subpasta `backup`.
- Se algum arquivo estragar, ao abrir o programa ele pergunta se pode voltar para a última cópia
  boa. A cópia de um dia guarda os dados como estavam no **começo** desse dia. Responda **Sim**: tudo o que foi
  lançado daquele dia até agora precisa ser lançado de novo. Responda **Não**: o programa fecha e nada é mexido.
  Os arquivos com problema ficam guardados na subpasta `backup` (nome começando com `quebrado`).
- Se o aviso disser que o arquivo "pode estar aberto em outro programa", ele **não** está estragado: feche o que
  estiver usando a pasta e abra o Remessa VIP de novo.

## Se der problema

- **Faixa vermelha no topo do Balcão:** o último lançamento **não** foi salvo. Tente de novo; se
  continuar, chame quem cuida do computador.
- Detalhes técnicos de qualquer erro ficam em `Documentos\RemessaVip\erros.log`.
