using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Regras;

public class ExportacaoTests
{
    private static MesDeLancamentos Encerrado(params Premiado[] premiados) =>
        new(Novembro, true, [], new ResultadoFinal(Em(2026, 12, 1, 0, 0, 5), ConfiguracaoPremios.Padrao.Etiquetas, premiados));

    [Fact]
    public void RN33_csv_com_cabecalho_separador_ponto_e_virgula_e_entrega()
    {
        var csv = ExportacaoCsv.Gerar(Encerrado(
            new Premiado(1, Guid.NewGuid(), "Loja da Moda", 5178, 5100, 1000, Em(2026, 12, 2, 10, 0)),
            new Premiado(2, Guid.NewGuid(), "Bazar", 90, 0, 700, null)));

        Assert.Equal(
            "Posicao;Cliente;Pacotes;Etiquetas;Envelopes;EntregueEm\r\n"
            + "1;Loja da Moda;5178;5100;1000;02/12/2026\r\n"
            + "2;Bazar;90;0;700;\r\n",
            csv);
    }

    [Fact]
    public void Nome_com_ponto_e_virgula_ou_aspas_vai_entre_aspas()
    {
        var csv = ExportacaoCsv.Gerar(Encerrado(new Premiado(1, Guid.NewGuid(), "Casa; \"Cia\"", 10, 0, 0, null)));

        Assert.Contains("1;\"Casa; \"\"Cia\"\"\";10;0;0;", csv);
    }

    [Fact]
    public void INV03_mes_aberto_nao_exporta()
    {
        Assert.Throws<OperacaoInvalidaException>(() => ExportacaoCsv.Gerar(MesDeLancamentos.Vazio(Novembro)));
    }

    [Fact]
    public void Nome_do_arquivo_traz_a_competencia()
    {
        Assert.Equal("resultado-2026-11.csv", ExportacaoCsv.NomeDoArquivo(Novembro));
    }
}

public class FraseDoRodapeTests
{
    [Theory]
    [InlineData("Continue evoluindo!")]
    [InlineData("123456789012345678901234567890123456789012345678901234567890")]
    public void RN52_frase_de_1_a_60_letras_e_valida(string frase)
    {
        Assert.Null(Validacoes.FraseDoRodape(frase));
    }

    [Theory]
    [InlineData("", "Escreva a frase do rodapé.")]
    [InlineData("   ", "Escreva a frase do rodapé.")]
    [InlineData("1234567890123456789012345678901234567890123456789012345678901", "A frase pode ter no máximo 60 letras.")]
    public void RN52_frase_vazia_ou_longa_e_recusada(string frase, string mensagem)
    {
        Assert.Equal(mensagem, Validacoes.FraseDoRodape(frase));
    }
}
