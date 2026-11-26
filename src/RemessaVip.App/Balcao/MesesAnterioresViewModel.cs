using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RemessaVip.App.Infra;
using RemessaVip.Core;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Balcao;

public sealed record OpcaoDeMes(Competencia Competencia, string Texto);

public sealed record LinhaDePremiado(
    Guid ClienteId,
    string Posicao,
    string Nome,
    string Pacotes,
    string Etiquetas,
    string Envelopes,
    bool TemPremio,
    bool Entregue,
    string Situacao)
{
    public string TextoDoBotao => Entregue ? "Desmarcar" : "Marcar entregue";
}

/// <summary>Aba "Meses anteriores": resultado congelado (RN-33), entrega dos prêmios (RN-34) e CSV.</summary>
public sealed partial class MesesAnterioresViewModel : ObservableObject
{
    // Duplo clique em "Marcar entregue": o 1º clique troca o botão por "Desmarcar" no mesmo lugar e o 2º
    // desfaria na hora. Dentro deste tempo, um segundo pedido para o mesmo cliente é tratado como o mesmo clique.
    private static readonly TimeSpan IntervaloMinimoDaEntrega = TimeSpan.FromMilliseconds(800);

    private readonly ServicoDeRanking _servico;
    private readonly BalcaoViewModel _balcao;
    private Guid _ultimaEntregaDe;
    private long _ultimaEntregaEm;

    [ObservableProperty]
    private OpcaoDeMes? _mes;

    [ObservableProperty]
    private string _resumo = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMensagem))]
    private string? _mensagem;

    [ObservableProperty]
    private bool _mensagemDeErro;

    [ObservableProperty]
    private string? _ultimoArquivo;

    public MesesAnterioresViewModel(ServicoDeRanking servico, BalcaoViewModel balcao)
    {
        _servico = servico;
        _balcao = balcao;
        Atualizar();
    }

    public ObservableCollection<OpcaoDeMes> Meses { get; } = [];
    public ObservableCollection<LinhaDePremiado> Premiados { get; } = [];

    public bool TemMeses => Meses.Count > 0;
    public bool TemMensagem => Mensagem is not null;

    partial void OnMesChanged(OpcaoDeMes? value)
    {
        // Mensagem e "Abrir planilha" eram do mês anterior: não podem ficar parados embaixo de outro mês.
        Mensagem = null;
        UltimoArquivo = null;
        Mostrar();
    }

    /// <summary>
    /// Relê a lista de meses (na virada aparece um novo) mantendo o escolhido. Só mexe na lista quando ela
    /// mudou: a cada lançamento o Balcão chama isto, e refazer a lista fecharia a caixa de mês aberta e
    /// apagaria a mensagem da tela.
    /// </summary>
    public void Atualizar()
    {
        var encerrados = _servico.MesesEncerrados();
        if (!encerrados.SequenceEqual(Meses.Select(m => m.Competencia)))
        {
            var escolhido = Mes?.Competencia;
            Meses.Clear();
            foreach (var competencia in encerrados)
            {
                Meses.Add(new OpcaoDeMes(competencia, Formatacao.Mes(competencia)));
            }

            OnPropertyChanged(nameof(TemMeses));
            Mes = Meses.FirstOrDefault(m => m.Competencia == escolhido) ?? Meses.FirstOrDefault();
        }

        Mostrar();
    }

    [RelayCommand]
    private void AlternarEntrega(LinhaDePremiado linha)
    {
        if (Mes is not { } mes)
        {
            return;
        }

        if (linha.ClienteId == _ultimaEntregaDe && Stopwatch.GetElapsedTime(_ultimaEntregaEm) < IntervaloMinimoDaEntrega)
        {
            return;
        }

        if (_balcao.Executar(() => _servico.MarcarEntrega(mes.Competencia, linha.ClienteId, !linha.Entregue), Erro))
        {
            _ultimaEntregaDe = linha.ClienteId;
            _ultimaEntregaEm = Stopwatch.GetTimestamp();

            // A planilha já exportada não tem esta entrega: o botão "Abrir planilha" levaria a uma versão velha.
            UltimoArquivo = null;
            Mostrar();
            Ok(linha.Entregue
                ? $"{linha.Nome}: entrega desmarcada. O prêmio voltou para \"a entregar\"."
                : $"{linha.Nome}: prêmio marcado como entregue. Foi sem querer? Clique em Desmarcar na linha dele.");
        }
    }

    [RelayCommand]
    private void Exportar()
    {
        if (Mes is not { } mes)
        {
            return;
        }

        // Fora do Executar de propósito: ele manda toda falha de gravação para a faixa vermelha do topo
        // ("o lançamento NÃO entrou no ranking"), e aqui o motivo útil é "feche a planilha no Excel".
        try
        {
            var caminho = _servico.ExportarCsv(mes.Competencia);
            UltimoArquivo = caminho;
            Ok($"Planilha salva: {Path.GetFileName(caminho)} (pasta \"exportacoes\", dentro da pasta dos dados). "
                + "Clique em Abrir planilha para ver no Excel.");
        }
        catch (FalhaAoGravarException e)
        {
            // A mensagem já vem em português simples e cita o Excel: "se ele estiver aberto, feche e tente de novo".
            RegistroDeErros.Anotar(_balcao.PastaDados, e);
            UltimoArquivo = null;
            Erro(e.Message);
        }
        catch (DadosInvalidosException e)
        {
            RegistroDeErros.Anotar(_balcao.PastaDados, e);
            UltimoArquivo = null;
            Erro($"Não consegui ler o resultado deste mês. {e.Message}");
        }
        catch (OperacaoInvalidaException e)
        {
            UltimoArquivo = null;
            Erro(e.Message);
        }
    }

    [RelayCommand]
    private void AbrirPlanilha()
    {
        if (UltimoArquivo is not { } arquivo)
        {
            return;
        }

        if (!File.Exists(arquivo))
        {
            Erro("A planilha não está mais na pasta. Clique em Exportar de novo.");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(arquivo) { UseShellExecute = true });
        }
        catch (Exception e) when (e is Win32Exception or IOException or InvalidOperationException)
        {
            // Sem programa associado a .csv o Windows recusa; o arquivo existe e o dono pode abri-lo à mão.
            RegistroDeErros.Anotar(_balcao.PastaDados, e);
            Erro($"Não consegui abrir a planilha. Ela está em: {arquivo}");
        }
    }

    private void Mostrar()
    {
        Premiados.Clear();
        if (Mes is not { } mes)
        {
            Resumo = "Ainda não há mês encerrado. O primeiro aparece aqui no dia 1º do mês que vem.";
            return;
        }

        ResultadoFinal? resultado;
        try
        {
            resultado = _servico.ResultadoDe(mes.Competencia).ResultadoFinal;
        }
        catch (DadosInvalidosException e)
        {
            // Arquivo do mês editado à mão com o programa aberto: avisa na aba em vez de estourar na atualização do ranking.
            RegistroDeErros.Anotar(_balcao.PastaDados, e);
            Resumo = "Não consegui ler o resultado deste mês. O arquivo dele está com problema (detalhes em erros.log).";
            return;
        }

        if (resultado is null)
        {
            Resumo = "Este mês não tem resultado guardado.";
            return;
        }

        foreach (var p in resultado.Premiados)
        {
            var situacao = !p.TemPremio ? "sem prêmio"
                : p.EntregueEm is { } quando ? $"entregue em {quando:dd/MM}"
                : "a entregar";
            Premiados.Add(new LinhaDePremiado(
                p.ClienteId,
                Formatacao.Posicao(p.Posicao),
                p.NomeExibicao,
                Formatacao.Numero(p.Pacotes),
                p.Etiquetas > 0 ? Formatacao.Numero(p.Etiquetas) : "—",
                p.Envelopes > 0 ? Formatacao.Numero(p.Envelopes) : "—",
                p.TemPremio,
                p.EntregueEm is not null,
                situacao));
        }

        var comPremio = resultado.Premiados.Count(p => p.TemPremio);
        Resumo = comPremio == 0
            ? "Ninguém ganhou prêmio neste mês."
            : resultado.FaltamEntregar == 0
                ? $"Todos os {comPremio} prêmios foram entregues."
                : $"Faltam entregar: {resultado.FaltamEntregar} de {comPremio}.";
    }

    private void Ok(string texto)
    {
        MensagemDeErro = false;
        Mensagem = texto;
    }

    private void Erro(string texto)
    {
        MensagemDeErro = true;
        Mensagem = texto;
    }
}
