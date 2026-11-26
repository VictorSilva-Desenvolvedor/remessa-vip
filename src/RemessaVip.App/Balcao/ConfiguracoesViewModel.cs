using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RemessaVip.App.Infra;
using RemessaVip.App.Telao;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Balcao;

/// <summary>Um monitor na lista. <see cref="Nome"/> nulo = "Automático".</summary>
public sealed record OpcaoDeMonitor(string? Nome, string Texto);

public sealed record OpcaoDeEtiquetas(ModoEtiquetas Modo, string Texto);

/// <summary>
/// Aba "Configurações" (docs/03-telas.md). Edita uma cópia; só vale ao clicar em Salvar. Mudanças
/// valem na hora para o mês aberto e nunca alteram meses encerrados (INV-08).
/// </summary>
public sealed partial class ConfiguracoesViewModel : ObservableObject
{
    private readonly ServicoDeRanking _servico;
    private readonly BalcaoViewModel _balcao;
    private readonly ControleDoTelao _telao;

    [ObservableProperty]
    private OpcaoDeMonitor? _monitor;

    [ObservableProperty]
    private bool _abrirTelaoAoIniciar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Previa))]
    private OpcaoDeEtiquetas? _etiquetasTop3;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Previa))]
    private OpcaoDeEtiquetas? _etiquetasDemais;

    [ObservableProperty]
    private string _sacos1 = "";

    [ObservableProperty]
    private string _sacos2 = "";

    [ObservableProperty]
    private string _sacos3 = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ContadorDaFrase))]
    private string _frase = "";

    [ObservableProperty]
    private bool _mostrarLinhaDeCorte;

    [ObservableProperty]
    private string _diasCampeoes = "";

    [ObservableProperty]
    private bool _iniciarComWindows;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMensagem))]
    private string? _mensagem;

    [ObservableProperty]
    private bool _mensagemDeErro;

    public ConfiguracoesViewModel(ServicoDeRanking servico, BalcaoViewModel balcao, ControleDoTelao telao)
    {
        _servico = servico;
        _balcao = balcao;
        _telao = telao;
        Recarregar();
    }

    public ObservableCollection<OpcaoDeMonitor> Monitores { get; } = [];

    public IReadOnlyList<OpcaoDeEtiquetas> ModosDeEtiquetas { get; } =
    [
        new(ModoEtiquetas.Centena, "Arredondar para baixo na centena"),
        new(ModoEtiquetas.Exato, "Igual aos pacotes"),
    ];

    public string PastaDados => _balcao.PastaDados;
    public int TamanhoMaximoDaFrase => Validacoes.TamanhoMaximoDaFrase;
    public string ContadorDaFrase => $"{Frase.Trim().Length}/{Validacoes.TamanhoMaximoDaFrase}";
    public bool TemMensagem => Mensagem is not null;

    /// <summary>"2.360 pacotes → 2.300 etiquetas no Top 3 · 2.300 do 4º ao 10º".</summary>
    public string Previa
    {
        get
        {
            const int Exemplo = 2360;
            var regra = new RegraEtiquetas(EtiquetasTop3?.Modo ?? ModoEtiquetas.Centena, EtiquetasDemais?.Modo ?? ModoEtiquetas.Centena);
            var config = ConfiguracaoPremios.Padrao with { Etiquetas = regra };
            return $"Exemplo: {Formatacao.Numero(Exemplo)} pacotes → "
                + $"{Formatacao.Numero(CalculadoraDePremios.Etiquetas(Exemplo, 1, config))} etiquetas no Top 3 · "
                + $"{Formatacao.Numero(CalculadoraDePremios.Etiquetas(Exemplo, 4, config))} do 4º ao 10º";
        }
    }

    /// <summary>Volta os campos para o que está salvo (botão Descartar e ao abrir a aba).</summary>
    [RelayCommand]
    public void Recarregar()
    {
        var c = _servico.Configuracao;

        Monitores.Clear();
        Monitores.Add(new OpcaoDeMonitor(null, "Automático (o monitor que não é o principal, de preferência o vertical)"));
        foreach (var (m, i) in Infra.Monitores.Listar().Select((m, i) => (m, i)))
        {
            var tipo = m.Dados.Principal ? "principal" : m.Dados.Vertical ? "vertical" : "horizontal";
            Monitores.Add(new OpcaoDeMonitor(m.Dados.Nome, $"Monitor {i + 1} — {m.Dados.Largura}×{m.Dados.Altura} ({tipo})"));
        }

        if (c.Telao.Monitor is { } salvo && Monitores.All(m => m.Nome != salvo))
        {
            Monitores.Add(new OpcaoDeMonitor(salvo, $"{salvo.Replace(@"\\.\", "")} (desligado agora)"));
        }

        Monitor = Monitores.First(m => m.Nome == c.Telao.Monitor);
        AbrirTelaoAoIniciar = c.Telao.AbrirAoIniciar;
        EtiquetasTop3 = ModosDeEtiquetas.First(o => o.Modo == c.Premios.Etiquetas.Top3);
        EtiquetasDemais = ModosDeEtiquetas.First(o => o.Modo == c.Premios.Etiquetas.Demais);
        Sacos1 = Sacos(c, 0);
        Sacos2 = Sacos(c, 1);
        Sacos3 = Sacos(c, 2);
        Frase = c.FraseRodape;
        MostrarLinhaDeCorte = c.MostrarLinhaDeCorte;
        DiasCampeoes = c.DiasCampeoesMesAnterior.ToString(Formatacao.Cultura);
        IniciarComWindows = InicioComWindows.Ligado();
        Mensagem = null;
    }

    [RelayCommand]
    private void Salvar()
    {
        if (!Numero(Sacos1, "sacos do 1º", out var s1) || !Numero(Sacos2, "sacos do 2º", out var s2)
            || !Numero(Sacos3, "sacos do 3º", out var s3) || !Numero(DiasCampeoes, "dias de campeões", out var dias))
        {
            return;
        }

        var anterior = _servico.Configuracao;
        var nova = anterior with
        {
            Telao = new ConfiguracaoTelao(Monitor?.Nome, AbrirTelaoAoIniciar),
            Premios = new ConfiguracaoPremios(
                new RegraEtiquetas(EtiquetasTop3?.Modo ?? ModoEtiquetas.Centena, EtiquetasDemais?.Modo ?? ModoEtiquetas.Centena),
                [s1, s2, s3]),
            FraseRodape = Frase,
            MostrarLinhaDeCorte = MostrarLinhaDeCorte,
            DiasCampeoesMesAnterior = dias,
            IniciarComWindows = IniciarComWindows,
        };

        if (!_balcao.Executar(() => _servico.AtualizarConfiguracao(nova), Erro))
        {
            return;
        }

        try
        {
            InicioComWindows.Aplicar(IniciarComWindows);
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            RegistroDeErros.Anotar(PastaDados, e);
            Erro("Salvei, mas o Windows não deixou ligar/desligar o início automático.");
            return;
        }

        if (anterior.Telao.Monitor != nova.Telao.Monitor)
        {
            _telao.Reabrir();
        }

        Frase = _servico.Configuracao.FraseRodape;
        Ok("Configurações salvas. O Telão já está mostrando.");
    }

    [RelayCommand]
    private void IdentificarMonitores() => Infra.IdentificarMonitores.Mostrar(Infra.Monitores.Listar());

    [RelayCommand]
    private void AbrirPasta()
    {
        Directory.CreateDirectory(PastaDados);
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{PastaDados}\"") { UseShellExecute = true });
    }

    private static string Sacos(ConfiguracaoApp c, int indice) =>
        (indice < c.Premios.SacosPorPosicao.Count ? c.Premios.SacosPorPosicao[indice] : 0).ToString(Formatacao.Cultura);

    private bool Numero(string texto, string campo, out int valor)
    {
        if (int.TryParse(texto.Trim(), out valor) && valor >= 0)
        {
            return true;
        }

        Erro($"Confira {campo}: use um número inteiro (0 ou mais).");
        return false;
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
