# 04 — Arquitetura

Simples de propósito: um PC, um usuário, dezenas de clientes, centenas de lançamentos
por mês. Nada de servidor, banco ou rede.

## Decisões (detalhe em [adr/](adr/README.md))

| ADR | Decisão |
|---|---|
| [0001](adr/0001-wpf-net10.md) | WPF sobre .NET 10 LTS, publicado como `.exe` único |
| [0002](adr/0002-dados-em-json.md) | Dados em arquivos JSON legíveis, um por mês |
| [0003](adr/0003-um-processo-duas-janelas.md) | Um processo, duas janelas, estado em memória compartilhado |

## Projetos

| Projeto | Alvo | Responsabilidade | Depende de |
|---|---|---|---|
| `src/RemessaVip.Core` | `net10.0` | Domínio, regras, serviço, persistência JSON | nada além do BCL |
| `src/RemessaVip.App` | `net10.0-windows` (WPF) | Janelas Telão e Balcão, tema, monitores, composição | `RemessaVip.Core`, `CommunityToolkit.Mvvm` |
| `tests/RemessaVip.Core.Tests` | `net10.0` | Testes de `RemessaVip.Core` | `RemessaVip.Core`, xUnit v3, `Microsoft.Extensions.TimeProvider.Testing` |

Pacotes extras só com motivo registrado (regra "abstração depois do terceiro caso").

## RemessaVip.Core por dentro

```
Dominio/
  Cliente            record: Id (Guid), NomeExibicao, Ativo, Observacao
  Lancamento         record: Id, ClienteId, Pacotes, DataHora, Cancelado, CanceladoEm
  Competencia        struct: Ano, Mes; Atual(TimeProvider); Nome ("NOVEMBRO"); Contem(DateTimeOffset)
  PosicaoNoRanking   record: Posicao, Cliente, TotalPacotes, Etiquetas, Envelopes, AlcancouEm
  ConfiguracaoPremios record: ModoEtiquetasTop3, ModoEtiquetasDemais (Centena|Exato), EnvelopesPorPosicao
  ResultadoFinal     record: EncerradoEm, Premiados (congelados, com EntregueEm)

Regras/              (funções puras, 100% testadas)
  CalculadoraDeRanking   (clientes, lançamentos, competência) → lista ordenada   RN-20..24
  CalculadoraDePremios   (total, posição, config) → etiquetas, envelopes             RN-30, RN-31
  LinhaDeCorte           (ranking) → int?                                         RN-25
  Encerramento           congela Top 10 + marca entrega                           RN-33, RN-34
  CampeoesDoMesAnterior  (data, config, resultado anterior) → mostrar?            RN-26
  Validacoes             quantidade, data, nome único                              RN-10, RN-11, RN-42

Servicos/
  ServicoDeRanking       único ponto de escrita: Lancar, Cancelar, DesfazerUltimo,
                         CadastrarCliente, Renomear…; grava via repositório e só
                         então recalcula e dispara RankingAtualizado(snapshot)
  (virada de mês)        ServicoDeRanking.VerificarVirada(): App chama a cada minuto (RN-02)

Persistencia/
  IRepositorio           interface usada pelo serviço (testes usam pasta temporária)
  RepositorioJson        lê/grava os arquivos de docs/05-dados.md, gravação atômica
  Backup                 cópia diária, mantém 60 dias
```

## Fluxo de um lançamento

```
Balcão (ViewModel)
   │ Lancar(clienteId, 200)
   ▼
ServicoDeRanking ──valida (RN-10/11)──▶ erro? → volta mensagem ao Balcão
   │ grava mês via RepositorioJson (temp + File.Move)      INV-06
   │ falhou? → exceção tratada → Balcão mostra faixa vermelha, ranking NÃO muda
   ▼
recalcula CalculadoraDeRanking → snapshot imutável
   │ evento RankingAtualizado(snapshot)
   ├──▶ TelaoViewModel  (Dispatcher) → anima mudanças
   └──▶ BalcaoViewModel → mensagem "✓ +200 … agora em 4º (subiu 2)"
```

O snapshot é imutável e o mesmo para as duas janelas (`INV-04`). Volume pequeno:
recalcular tudo a cada lançamento é barato e mais simples que atualização incremental.

## RemessaVip.App por dentro

```
App.xaml(.cs)         Composição à mão (poucas peças, sem contêiner de DI); instância única;
                      timer de 1 min para a virada; `--dados <pasta>` para teste/demonstração
Infra/Monitores       lista monitores (Win32 EnumDisplayMonitors ou
                      System.Windows.Forms.Screen), posiciona o Telão em tela cheia
Infra/InicioComWindows atalho na pasta Inicializar do usuário
Tema/Tema.xaml        tokens: cores, fontes, tamanhos, raios, durações
Telao/                TelaoWindow, TelaoViewModel, controles CardTop3, LinhaRanking
Balcao/               BalcaoWindow + abas (Lancar, Ranking, Clientes, Meses, Configuracoes)
```

- Telão: `WindowStyle=None`, `ResizeMode=NoResize`, `Topmost=false`,
  `ShowActivated=false`, `Focusable=false`, cursor oculto; posicionado pelos limites
  do monitor escolhido; se o monitor sumir, não abre e o Balcão avisa.
- Fechar o Balcão fecha o app inteiro (pergunta antes). Fechar o Telão não fecha nada.
- Uma instância só (mutex nomeado): abrir de novo traz o Balcão para a frente.

## Distribuição

`dotnet publish` self-contained single-file → `RemessaVip.exe` (não exige instalar .NET), que o
**instalador** (`instalador/RemessaVip.iss`, Inno Setup 6) empacota em `RemessaVip-Setup-<versão>.exe`
(~42 MB) — o arquivo para compartilhar. Instala só para o usuário (sem administrador) em
`AppData\Local\Programs\Remessa VIP`, cria atalhos, abre o programa ao terminar; instalar por cima
atualiza (fecha o programa pelo mutex da instância única). Desinstalar remove o `Run` do Windows e
mantém `Documentos\RemessaVip`. Assistente no mesmo visual escuro; ícone e imagens gerados por
`instalador/gerar-imagens.py`. Gerar tudo: `instalador/gerar-instalador.ps1`.
