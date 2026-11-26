using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RemessaVip.App.Infra;
using RemessaVip.App.Telao;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Balcao;

/// <summary>Um monitor na lista. <see cref="Nome"/> nulo = "Automático".</summary>
public sealed record OpcaoDeMonitor(string? Nome, string Texto, bool Principal = false);

public sealed record OpcaoDeEtiquetas(ModoEtiquetas Modo, string Texto);

public sealed record OpcaoDeFundo(FundoDoTelao Fundo, string Texto);

/// <summary>
/// Aba "Configurações" (docs/03-telas.md). Edita uma cópia; só vale ao clicar em Salvar. Mudanças
/// valem na hora para o mês aberto e nunca alteram meses encerrados (INV-08).
/// </summary>
public sealed partial class ConfiguracoesViewModel : ObservableObject
{
    // Um mês tem no máximo 31 dias: mais que isso seria "o mês inteiro", que não é o que se quer dizer.
    private const int MaximoDeDias = 31;

    /// <summary>Campos que o dono edita: mexer em qualquer um apaga o aviso anterior e recalcula "há mudanças".</summary>
    private static readonly HashSet<string> CamposEditaveis =
    [
        nameof(Monitor), nameof(AbrirTelaoAoIniciar), nameof(Fundo), nameof(EtiquetasTop3), nameof(EtiquetasDemais),
        nameof(Envelopes1), nameof(Envelopes2), nameof(Envelopes3), nameof(Frase), nameof(MostrarLinhaDeCorte),
        nameof(DiasCampeoes), nameof(IniciarComWindows),
    ];

    private readonly ServicoDeRanking _servico;
    private readonly BalcaoViewModel _balcao;
    private readonly ControleDoTelao _telao;

    /// <summary>Verdadeiro enquanto é o código (e não o dono) que mexe nos campos: não conta como edição.</summary>
    private bool _porCodigo;

    /// <summary>Estado do "iniciar com o Windows" na última leitura/gravação (fica no registro, não no config.json).</summary>
    private bool _iniciarSalvo;

    private int _monitoresLigados;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AvisoDoMonitor))]
    private OpcaoDeMonitor? _monitor;

    [ObservableProperty]
    private bool _abrirTelaoAoIniciar;

    [ObservableProperty]
    private OpcaoDeFundo? _fundo;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Previa))]
    private OpcaoDeEtiquetas? _etiquetasTop3;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Previa))]
    private OpcaoDeEtiquetas? _etiquetasDemais;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErroDosEnvelopes), nameof(AvisoDosEnvelopes))]
    private string _envelopes1 = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErroDosEnvelopes), nameof(AvisoDosEnvelopes))]
    private string _envelopes2 = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErroDosEnvelopes), nameof(AvisoDosEnvelopes))]
    private string _envelopes3 = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ContadorDaFrase), nameof(ErroDaFrase))]
    private string _frase = "";

    [ObservableProperty]
    private bool _mostrarLinhaDeCorte;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ErroDosDias))]
    private string _diasCampeoes = "";

    [ObservableProperty]
    private bool _iniciarComWindows;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMensagem), nameof(MostrarAvisoDeMudancas))]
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

    /// <summary>RN-53: os quatro fundos animados do Telão.</summary>
    public IReadOnlyList<OpcaoDeFundo> Fundos { get; } =
    [
        new(FundoDoTelao.PretoDourado, "Preto e dourado"),
        new(FundoDoTelao.VerdeJasmine, "Verde Jasmine"),
        new(FundoDoTelao.RosaNoturno, "Rosa noturno"),
        new(FundoDoTelao.Claro, "Claro (rosa e creme)"),
    ];

    public IReadOnlyList<OpcaoDeEtiquetas> ModosDeEtiquetas { get; } =
    [
        new(ModoEtiquetas.Centena, "Arredondar para baixo na centena"),
        new(ModoEtiquetas.Exato, "Igual aos pacotes"),
    ];

    public string PastaDados => _balcao.PastaDados;
    public int TamanhoMaximoDaFrase => Validacoes.TamanhoMaximoDaFrase;
    public string ContadorDaFrase => $"{Frase.Trim().Length}/{Validacoes.TamanhoMaximoDaFrase}";
    public bool TemMensagem => Mensagem is not null;

    /// <summary>Algum campo está diferente do que está salvo (o que o dono digitou e ainda não gravou).</summary>
    public bool TemMudancas
    {
        get
        {
            var c = _servico.Configuracao;
            return Monitor?.Nome != c.Telao.Monitor
                || AbrirTelaoAoIniciar != c.Telao.AbrirAoIniciar
                || Fundo?.Fundo != c.Telao.Fundo
                || EtiquetasTop3?.Modo != c.Premios.Etiquetas.Top3
                || EtiquetasDemais?.Modo != c.Premios.Etiquetas.Demais
                || Envelopes1.Trim() != Envelopes(c, 0)
                || Envelopes2.Trim() != Envelopes(c, 1)
                || Envelopes3.Trim() != Envelopes(c, 2)
                || Frase.Trim() != c.FraseRodape
                || MostrarLinhaDeCorte != c.MostrarLinhaDeCorte
                || DiasCampeoes.Trim() != c.DiasCampeoesMesAnterior.ToString(Formatacao.Cultura)
                || IniciarComWindows != _iniciarSalvo;
        }
    }

    /// <summary>"Você mudou algo e não salvou": só aparece se não há outra mensagem na barra.</summary>
    public bool MostrarAvisoDeMudancas => TemMudancas && !TemMensagem;

    /// <summary>Erros mostrados junto de cada campo (<c>null</c> = está certo). Salvar só segue sem nenhum deles.</summary>
    public string? ErroDosEnvelopes =>
        ErroDoNumero(Envelopes1, "Envelopes do 1º lugar") ?? ErroDoNumero(Envelopes2, "Envelopes do 2º lugar") ?? ErroDoNumero(Envelopes3, "Envelopes do 3º lugar");

    public string? ErroDosDias =>
        LerNumero(DiasCampeoes, out var dias) && dias <= MaximoDeDias
            ? null
            : $"Dias dos campeões: digite um número de 0 a {MaximoDeDias} (0 desliga).";

    public string? ErroDaFrase => Validacoes.FraseDoRodape(Frase);

    /// <summary>Pista, não bloqueio: quase sempre é erro de digitação (ex.: 2º com mais envelopes que o 1º).</summary>
    public string? AvisoDosEnvelopes
    {
        get
        {
            if (!LerNumero(Envelopes1, out var primeiro) || !LerNumero(Envelopes2, out var segundo) || !LerNumero(Envelopes3, out var terceiro))
            {
                return null;
            }

            return segundo > primeiro ? "Confira: o 2º lugar está com mais envelopes que o 1º."
                : terceiro > segundo ? "Confira: o 3º lugar está com mais envelopes que o 2º."
                : null;
        }
    }

    /// <summary>O que acontece com o monitor escolhido, antes de o dono salvar e ver o Balcão sumir.</summary>
    public string? AvisoDoMonitor
    {
        get
        {
            if (Monitor is { Principal: true })
            {
                return "Este é o monitor principal do Windows, onde o Balcão costuma ficar. "
                    + "Se o Balcão estiver nele, o Telão em tela cheia vai cobri-lo.";
            }

            return _monitoresLigados <= 1 && Monitor?.Nome is null
                ? "Só há um monitor ligado: o Telão abre numa janela de prévia. Ligue o monitor vertical e abra o Telão de novo."
                : null;
        }
    }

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

    /// <summary>Volta os campos para o que está salvo (construtor e "Descartar mudanças").</summary>
    public void Recarregar()
    {
        var c = _servico.Configuracao;
        SemContarComoEdicao(() =>
        {
            MontarMonitores(c.Telao.Monitor);
            AbrirTelaoAoIniciar = c.Telao.AbrirAoIniciar;
            Fundo = Fundos.First(o => o.Fundo == c.Telao.Fundo);
            EtiquetasTop3 = ModosDeEtiquetas.First(o => o.Modo == c.Premios.Etiquetas.Top3);
            EtiquetasDemais = ModosDeEtiquetas.First(o => o.Modo == c.Premios.Etiquetas.Demais);
            Envelopes1 = Envelopes(c, 0);
            Envelopes2 = Envelopes(c, 1);
            Envelopes3 = Envelopes(c, 2);
            Frase = c.FraseRodape;
            MostrarLinhaDeCorte = c.MostrarLinhaDeCorte;
            DiasCampeoes = c.DiasCampeoesMesAnterior.ToString(Formatacao.Cultura);
            _iniciarSalvo = InicioComWindows.Ligado();
            IniciarComWindows = _iniciarSalvo;
            Mensagem = null;
        });
        NotificarMudancas();
    }

    /// <summary>Descartar é pedido do dono: confirma na barra o que aconteceu (Recarregar sozinho fica mudo).</summary>
    [RelayCommand]
    private void Descartar()
    {
        Recarregar();
        Ok("Voltei ao que estava salvo.");
    }

    [RelayCommand]
    private void Salvar()
    {
        // Os erros já estão escritos junto de cada campo; aqui só se recusa seguir com eles.
        if (ErroDosEnvelopes is not null || ErroDosDias is not null || ErroDaFrase is not null
            || !LerNumero(Envelopes1, out var s1) || !LerNumero(Envelopes2, out var s2)
            || !LerNumero(Envelopes3, out var s3) || !LerNumero(DiasCampeoes, out var dias))
        {
            Erro("Falta acertar o que está em vermelho. Depois clique em Salvar de novo.");
            return;
        }

        var anterior = _servico.Configuracao;
        var nova = anterior with
        {
            Telao = new ConfiguracaoTelao(Monitor?.Nome, AbrirTelaoAoIniciar, Fundo?.Fundo ?? FundoDoTelao.PretoDourado),
            Premios = new ConfiguracaoPremios(
                new RegraEtiquetas(EtiquetasTop3?.Modo ?? ModoEtiquetas.Centena, EtiquetasDemais?.Modo ?? ModoEtiquetas.Centena),
                [s1, s2, s3]),
            FraseRodape = Frase,
            MostrarLinhaDeCorte = MostrarLinhaDeCorte,
            DiasCampeoesMesAnterior = dias,
            IniciarComWindows = IniciarComWindows,
        };

        // Falha de disco vai para a faixa vermelha do topo (Executar); sem esta linha a aba ficaria muda.
        var recusada = false;
        if (!_balcao.Executar(() => _servico.AtualizarConfiguracao(nova), texto =>
            {
                recusada = true;
                Erro(texto);
            }))
        {
            if (!recusada)
            {
                Erro("Não consegui salvar as configurações. Nada foi alterado: veja o aviso vermelho no topo da janela.");
            }

            return;
        }

        // O monitor vem antes do registro do Windows: se o Windows recusar o início automático, o Telão
        // já foi para o monitor certo (antes, esse erro deixava o Telão no monitor antigo).
        var reabriu = anterior.Telao.Monitor != nova.Telao.Monitor && _telao.Aberto;
        if (reabriu)
        {
            _telao.Reabrir();

            // O Telão novo nasce sem foco, mas pode cobrir o Balcão se estiverem no mesmo monitor.
            Application.Current?.MainWindow?.Activate();
        }

        var falhaDoWindows = AplicarInicioComWindows();

        SemContarComoEdicao(() =>
        {
            Frase = _servico.Configuracao.FraseRodape;
        });
        NotificarMudancas();

        if (falhaDoWindows is not null)
        {
            Erro(falhaDoWindows);
            return;
        }

        Ok(!_telao.Aberto
            ? "Configurações salvas. O Telão está fechado: elas valem quando você abri-lo."
            : reabriu
                ? "Configurações salvas. O Telão foi para o monitor escolhido."
                : "Configurações salvas. O Telão já está mostrando.");
    }

    [RelayCommand]
    private void IdentificarMonitores()
    {
        // Atualiza a lista antes: o número que aparece em cada tela tem que bater com o "Monitor N" da lista
        // (um monitor ligado depois de o programa abrir ainda não estava nela).
        var selecionado = Monitor?.Nome;
        var ligados = SemContarComoEdicao(() => MontarMonitores(selecionado));
        Infra.IdentificarMonitores.Mostrar(ligados);
    }

    [RelayCommand]
    private void AbrirPasta()
    {
        try
        {
            Directory.CreateDirectory(PastaDados);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{PastaDados}\"") { UseShellExecute = true });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or Win32Exception or InvalidOperationException)
        {
            RegistroDeErros.Anotar(PastaDados, e);
            Erro($"Não consegui abrir a pasta. Ela fica em: {PastaDados}");
        }
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_porCodigo || e.PropertyName is null || !CamposEditaveis.Contains(e.PropertyName))
        {
            return;
        }

        // "Configurações salvas" (ou um erro antigo) deixa de valer assim que o dono mexe de novo.
        Mensagem = null;
        NotificarMudancas();
    }

    private void NotificarMudancas()
    {
        OnPropertyChanged(nameof(TemMudancas));
        OnPropertyChanged(nameof(MostrarAvisoDeMudancas));
    }

    private void SemContarComoEdicao(Action acao) => SemContarComoEdicao(() =>
    {
        acao();
        return 0;
    });

    private T SemContarComoEdicao<T>(Func<T> acao)
    {
        var antes = _porCodigo;
        _porCodigo = true;
        try
        {
            return acao();
        }
        finally
        {
            _porCodigo = antes;
        }
    }

    /// <summary>Remonta a lista com os monitores de agora e mantém <paramref name="selecionado"/> escolhido.</summary>
    private IReadOnlyList<Infra.Monitores.Monitor> MontarMonitores(string? selecionado)
    {
        var ligados = Infra.Monitores.Listar();
        _monitoresLigados = ligados.Count;

        Monitores.Clear();
        // Curto de propósito: a caixa mostra o texto escolhido cortado quando não cabe (janela estreita).
        Monitores.Add(new OpcaoDeMonitor(null, "Automático (o outro monitor)"));
        for (var i = 0; i < ligados.Count; i++)
        {
            var dados = ligados[i].Dados;
            var tipo = dados.Principal ? "principal" : dados.Vertical ? "vertical" : "horizontal";
            Monitores.Add(new OpcaoDeMonitor(dados.Nome, $"Monitor {i + 1} — {dados.Largura}×{dados.Altura} ({tipo})", dados.Principal));
        }

        if (selecionado is not null && Monitores.All(m => m.Nome != selecionado))
        {
            Monitores.Add(new OpcaoDeMonitor(selecionado, $"{selecionado.Replace(@"\\.\", "")} (desligado agora)"));
        }

        Monitor = Monitores.First(m => m.Nome == selecionado);
        OnPropertyChanged(nameof(AvisoDoMonitor));
        return ligados;
    }

    /// <summary>Liga/desliga o início com o Windows. Devolve a mensagem de erro, ou <c>null</c> se deu certo.</summary>
    private string? AplicarInicioComWindows()
    {
        try
        {
            InicioComWindows.Aplicar(IniciarComWindows);
            _iniciarSalvo = IniciarComWindows;
            return null;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            RegistroDeErros.Anotar(PastaDados, e);
            return "Salvei as configurações, mas o Windows não deixou ligar/desligar o início automático. "
                + "Tente de novo ou chame quem cuida do computador.";
        }
    }

    private static string Envelopes(ConfiguracaoApp c, int indice) =>
        (indice < c.Premios.EnvelopesPorPosicao.Count ? c.Premios.EnvelopesPorPosicao[indice] : 0).ToString(Formatacao.Cultura);

    /// <summary>Só dígitos: sem sinal, sem ponto de milhar, sem espaço (o campo já barra a digitação, mas colar passa).</summary>
    private static bool LerNumero(string texto, out int valor) =>
        int.TryParse(texto.Trim(), NumberStyles.None, Formatacao.Cultura, out valor);

    private static string? ErroDoNumero(string texto, string campo) =>
        LerNumero(texto, out _) ? null : $"{campo}: digite só números (0 se não houver).";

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
