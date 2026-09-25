namespace Confere.Tests;

public class CartaoTests
{
    // Números de teste públicos das bandeiras (não são cartões reais).
    [Theory]
    [InlineData("4111 1111 1111 1111", "Visa")]
    [InlineData("5555-5555-5555-4444", "Mastercard")]
    [InlineData("2223003122003222", "Mastercard")] // faixa 2-series
    [InlineData("378282246310005", "American Express")]
    [InlineData("6362970000457013", "Elo")]
    [InlineData("6062825624254001", "Hipercard")]
    [InlineData("6011111111111117", "Discover")]
    [InlineData("30569309025904", "Diners Club")]
    public void Identifica_a_bandeira(string numero, string bandeira)
    {
        var r = Cartao.Validar(numero);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal(bandeira, r.Detalhes["Bandeira"]);
    }

    [Theory]
    [InlineData(null, "Informe o número do cartão.")]
    [InlineData("4111.1111.1111.1111", "O número do cartão só tem dígitos (espaços e hífens são ignorados).")]
    [InlineData("411111111111", "Cartões têm de 13 a 19 dígitos; foram informados 12.")]
    [InlineData("41111111111111111111", "Cartões têm de 13 a 19 dígitos; foram informados 20.")]
    [InlineData("4111111111111112", "Número inválido (falhou no verificador de Luhn).")]
    public void Recusa_com_a_mensagem_certa(string? numero, string erro) => Assert.Equal(erro, Cartao.Validar(numero).Erro);

    [Fact]
    public void Mascara_e_formata()
    {
        Assert.Equal("**** **** **** 1111", Cartao.Mascarar("4111111111111111"));
        Assert.Equal("4111 1111 1111 1111", Cartao.Formatar("4111111111111111"));
        Assert.Equal("3782 822463 10005", Cartao.Formatar("378282246310005"));
        Assert.Equal("", Cartao.Mascarar("1234"));
    }

    [Fact]
    public void Bandeira_desconhecida_ou_curta()
    {
        Assert.Null(Cartao.Bandeira("12345"));
        Assert.Equal("Não identificada", Cartao.Validar("7" + "00000000000000" + Digitos.Modulo10("700000000000000")).Detalhes["Bandeira"]);
    }

    [Theory]
    [InlineData("Visa")]
    [InlineData("Mastercard")]
    [InlineData("Elo")]
    [InlineData("American Express")]
    [InlineData("Hipercard")]
    public void Gera_numeros_validos_da_bandeira(string bandeira)
    {
        var numero = Cartao.Gerar(new Random(11), bandeira);
        Assert.Equal(bandeira, Cartao.Validar(numero).Detalhes["Bandeira"]);
    }
}

public class BoletoTests
{
    private static readonly DateOnly Hoje = new(2026, 9, 24);

    // Linhas montadas pela referência em Python (tests/referencia).
    private const string Itau = "34191234546789012345767890123457716000000123456";
    private const string BancoDoBrasil = "00190000090000000000000000000018310000000009990";
    private const string Energia = "836100000006879000010006000000000000000000000018";

    [Fact]
    public void Extrai_banco_valor_e_vencimento_do_boleto_bancario()
    {
        var r = Boleto.Validar(Itau, Hoje);

        Assert.True(r.Valido, r.Erro);
        Assert.Equal("341 - Itaú Unibanco", r.Detalhes["Banco"]);
        Assert.Equal("R$ 1.234,56", r.Detalhes["Valor"]);
        Assert.Equal("15/10/2026", r.Detalhes["Vencimento"]);
        Assert.Equal("34191.23454 67890.123457 67890.123457 7 16000000123456", r.Formatado);
    }

    [Fact]
    public void Aceita_a_linha_com_pontos_e_espacos() =>
        Assert.True(Boleto.Validar("34191.23454 67890.123457 67890.123457 7 16000000123456", Hoje).Valido);

    [Fact]
    public void Fator_1000_depois_de_2025_e_22_de_fevereiro_de_2025()
    {
        var r = Boleto.Validar(BancoDoBrasil, new DateOnly(2025, 3, 1));
        Assert.Equal("001 - Banco do Brasil", r.Detalhes["Banco"]);
        Assert.Equal("22/02/2025", r.Detalhes["Vencimento"]);
        Assert.Equal("R$ 99,90", r.Detalhes["Valor"]);
    }

    [Theory]
    [InlineData(9999, "2025-01-01", "2025-02-21")] // último dia do ciclo antigo
    [InlineData(1000, "2025-03-01", "2025-02-22")] // primeiro dia do ciclo novo
    [InlineData(1000, "2000-06-01", "2000-07-03")] // o mesmo fator, perto de 2000, é do ciclo antigo
    [InlineData(1598, "2026-09-24", "2026-10-13")]
    [InlineData(500, "2026-09-24", "1999-02-19")]  // fator abaixo de 1000 só existe no ciclo antigo
    public void Interpreta_o_fator_pelo_ciclo_mais_proximo(int fator, string hoje, string vencimento) =>
        Assert.Equal(DateOnly.Parse(vencimento), Boleto.Vencimento(fator, DateOnly.Parse(hoje)));

    [Fact]
    public void Fator_zero_e_boleto_sem_vencimento()
    {
        Assert.Null(Boleto.Vencimento(0, Hoje));
        var linha = Boleto.GerarBancario(new Random(1), 10m, new DateOnly(2026, 10, 1));
        Assert.Equal(new DateOnly(2026, 10, 1), Boleto.Vencimento(int.Parse(linha[33..37]), Hoje));
    }

    [Fact]
    public void Aceita_o_codigo_de_barras_e_devolve_a_linha_digitavel()
    {
        var codigo = Boleto.Validar(Itau, Hoje).Detalhes["Código de barras"];
        var r = Boleto.Validar(codigo, Hoje);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal(Itau, r.Normalizado);
    }

    [Theory]
    [InlineData("34191234556789012345767890123457716000000123456", "O dígito do 1º campo não confere. Confira a digitação.")]
    [InlineData("34191234546789012345867890123457716000000123456", "O dígito do 2º campo não confere. Confira a digitação.")]
    [InlineData("34191234546789012345767890123458716000000123456", "O dígito do 3º campo não confere. Confira a digitação.")]
    [InlineData("34191234546789012345767890123457816000000123456", "O dígito verificador geral não confere.")]
    [InlineData("34101234536789012345767890123457716000000123456", "Código de moeda inválido (boletos em real usam 9).")]
    [InlineData("3419123454678901234576789012345771600000012345", "Boleto bancário tem 47 dígitos, conta de consumo/tributo tem 48 e o código de barras tem 44; foram informados 46.")]
    [InlineData("34191.23454/67890", "A linha digitável só tem números (pontos e espaços são ignorados).")]
    [InlineData(null, "Informe a linha digitável ou o código de barras.")]
    public void Aponta_onde_esta_o_erro(string? linha, string erro) => Assert.Equal(erro, Boleto.Validar(linha, Hoje).Erro);

    [Fact]
    public void Valida_conta_de_consumo_e_informa_o_segmento()
    {
        var r = Boleto.Validar(Energia);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal("Energia elétrica e gás", r.Detalhes["Segmento"]);
        Assert.Equal("R$ 87,90", r.Detalhes["Valor"]);
        Assert.Equal("83610000000-6 87900001000-6 00000000000-0 00000000001-8", r.Formatado);

        var codigo = r.Detalhes["Código de barras"];
        Assert.Equal(Energia, Boleto.Validar(codigo).Normalizado);
    }

    [Theory]
    [InlineData("836100000007879000010006000000000000000000000018", "O dígito do 1º bloco não confere. Confira a digitação.")]
    [InlineData("836100000006879000010007000000000000000000000018", "O dígito do 2º bloco não confere. Confira a digitação.")]
    [InlineData("835100000006879000010006000000000000000000000018", "Identificador de valor inválido (3º dígito deve ser 6, 7, 8 ou 9).")]
    public void Aponta_o_bloco_errado_na_conta_de_consumo(string linha, string erro) => Assert.Equal(erro, Boleto.Validar(linha).Erro);

    [Fact]
    public void Gera_boleto_bancario_com_o_valor_e_vencimento_pedidos()
    {
        var linha = Boleto.GerarBancario(new Random(5), 250.75m, new DateOnly(2027, 1, 10), "237");
        var r = Boleto.Validar(linha, Hoje);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal("237 - Bradesco", r.Detalhes["Banco"]);
        Assert.Equal("R$ 250,75", r.Detalhes["Valor"]);
        Assert.Equal("10/01/2027", r.Detalhes["Vencimento"]);
    }

    [Fact]
    public void Gera_conta_de_consumo_valida() =>
        Assert.True(Boleto.Validar(Boleto.GerarArrecadacao(new Random(9), '4')).Valido);
}

public class ChavePixTests
{
    [Theory]
    [InlineData("529.982.247-25", "CPF", "52998224725")]
    [InlineData("11222333000181", "CNPJ", "11222333000181")]
    [InlineData("12.ABC.345/01DE-35", "CNPJ", "12ABC34501DE35")]
    [InlineData("+55 11 98765-4321", "Celular", "+5511987654321")]
    [InlineData("Ana@Exemplo.com", "E-mail", "Ana@exemplo.com")]
    [InlineData("123E4567-E89B-12D3-A456-426614174000", "Aleatória (EVP)", "123e4567-e89b-12d3-a456-426614174000")]
    public void Identifica_o_tipo_de_chave(string chave, string tipo, string normalizada)
    {
        var r = ChavePix.Validar(chave);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal(tipo, r.Detalhes["Tipo de chave"]);
        Assert.Equal(normalizada, r.Normalizado);
    }

    [Theory]
    [InlineData(null, "Informe a chave PIX.")]
    [InlineData("529.982.247-24", "Parece um CPF, mas dígitos verificadores não conferem. Se for celular, comece com +55.")]
    [InlineData("11222333000182", "Parece um CNPJ, mas dígitos verificadores não conferem.")]
    [InlineData("+55 11 3456-7890", "Chave de telefone precisa ser de celular.")]
    [InlineData("+55 20 98765-4321", "DDD 20 não existe.")]
    [InlineData("ana@exemplo", "Domínio inválido (ex.: empresa.com.br).")]
    [InlineData("qualquer coisa", "Não é CPF, CNPJ, celular (+55...), e-mail nem chave aleatória.")]
    public void Recusa_com_a_mensagem_certa(string? chave, string erro) => Assert.Equal(erro, ChavePix.Validar(chave).Erro);

    [Fact]
    public void Email_como_chave_tem_no_maximo_77_caracteres() =>
        Assert.Equal("Chave de e-mail tem no máximo 77 caracteres.", ChavePix.Validar(new string('a', 70) + "@exemplo.com").Erro);
}
