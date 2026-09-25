namespace Confere.Tests;

/// <summary>
/// Testes pedidos pelo Stryker: com 100% de cobertura, a primeira rodada de mutação deu 73%,
/// porque as tabelas (DDD, bancos, segmentos...) e as fronteiras (13 e 19 dígitos, 254 caracteres...)
/// eram executadas, mas não conferidas. As listas aqui são escritas de outro jeito que no código,
/// a partir das fontes oficiais, para um erro de digitação não se repetir dos dois lados.
/// </summary>
public class TabelasTests
{
    // Plano de numeração da Anatel, agrupado por UF (no código, a tabela é DDD → UF).
    private static readonly Dictionary<string, int[]> DddsPorUf = new()
    {
        ["SP"] = [11, 12, 13, 14, 15, 16, 17, 18, 19], ["RJ"] = [21, 22, 24], ["ES"] = [27, 28],
        ["MG"] = [31, 32, 33, 34, 35, 37, 38], ["PR"] = [41, 42, 43, 44, 45, 46], ["SC"] = [47, 48, 49],
        ["RS"] = [51, 53, 54, 55], ["DF"] = [61], ["GO"] = [62, 64], ["TO"] = [63], ["MT"] = [65, 66], ["MS"] = [67],
        ["AC"] = [68], ["RO"] = [69], ["BA"] = [71, 73, 74, 75, 77], ["SE"] = [79], ["PE"] = [81, 87], ["AL"] = [82],
        ["PB"] = [83], ["RN"] = [84], ["CE"] = [85, 88], ["PI"] = [86, 89], ["PA"] = [91, 93, 94], ["AM"] = [92, 97],
        ["RR"] = [95], ["AP"] = [96], ["MA"] = [98, 99],
    };

    [Fact]
    public void Todos_os_67_ddds_com_a_uf_certa_e_nenhum_a_mais()
    {
        var esperado = DddsPorUf.SelectMany(p => p.Value.Select(ddd => (ddd, p.Key))).ToList();
        Assert.Equal(67, esperado.Count);
        foreach (var (ddd, uf) in esperado)
            Assert.Equal(uf, Telefone.Validar($"{ddd}987654321").Detalhes["UF"]);

        var existentes = esperado.Select(e => e.ddd).ToHashSet();
        for (var ddd = 10; ddd <= 99; ddd++)
            if (!existentes.Contains(ddd))
                Assert.False(Telefone.EhValido($"{ddd}987654321"), $"DDD {ddd} não deveria existir");
    }

    [Theory]
    [InlineData("001", "Banco do Brasil")] [InlineData("033", "Santander")] [InlineData("041", "Banrisul")]
    [InlineData("070", "BRB")] [InlineData("077", "Inter")] [InlineData("104", "Caixa Econômica Federal")]
    [InlineData("208", "BTG Pactual")] [InlineData("212", "Banco Original")] [InlineData("237", "Bradesco")]
    [InlineData("260", "Nubank")] [InlineData("290", "PagBank")] [InlineData("323", "Mercado Pago")]
    [InlineData("336", "C6 Bank")] [InlineData("341", "Itaú Unibanco")] [InlineData("380", "PicPay")]
    [InlineData("422", "Safra")] [InlineData("748", "Sicredi")] [InlineData("756", "Sicoob")]
    public void Nome_do_banco_pelo_codigo_da_compe(string codigo, string nome) =>
        Assert.Equal($"{codigo} - {nome}", Boleto.Validar(Boleto.GerarBancario(new Random(1), banco: codigo)).Detalhes["Banco"]);

    [Theory]
    [InlineData('1', "Prefeituras")] [InlineData('2', "Saneamento")] [InlineData('3', "Energia elétrica e gás")]
    [InlineData('4', "Telecomunicações")] [InlineData('5', "Órgãos governamentais")] [InlineData('6', "Carnês e assemelhados")]
    [InlineData('7', "Multas de trânsito")] [InlineData('9', "Uso exclusivo do banco")] [InlineData('8', "Desconhecido")]
    public void Segmentos_da_arrecadacao(char segmento, string nome) =>
        Assert.Equal(nome, Boleto.Validar(Boleto.GerarArrecadacao(new Random(2), segmento)).Detalhes["Segmento"]);

    [Theory]
    [InlineData('0', "RS")] [InlineData('1', "DF, GO, MS, MT e TO")] [InlineData('2', "AC, AM, AP, PA, RO e RR")]
    [InlineData('3', "CE, MA e PI")] [InlineData('4', "AL, PB, PE e RN")] [InlineData('5', "BA e SE")]
    [InlineData('6', "MG")] [InlineData('7', "ES e RJ")] [InlineData('8', "SP")] [InlineData('9', "PR e SC")]
    public void Todas_as_regioes_fiscais_do_cpf(char nonoDigito, string regiao)
    {
        var nove = "12345678" + nonoDigito;
        Assert.Equal(regiao, Cpf.Validar(nove + Cpf.Verificadores(nove)).Detalhes["Região fiscal"]);
    }

    [Theory]
    [InlineData("01000000", "Grande São Paulo e interior de SP")] [InlineData("19999999", "Grande São Paulo e interior de SP")]
    [InlineData("20000000", "RJ e ES")] [InlineData("30000000", "MG")] [InlineData("40000000", "BA e SE")]
    [InlineData("50000000", "PE, AL, PB e RN")] [InlineData("60000000", "Norte e parte do Nordeste")]
    [InlineData("70000000", "Centro-Oeste, TO e RO")] [InlineData("80000000", "PR e SC")] [InlineData("90000000", "RS")]
    public void Todas_as_regioes_postais(string cep, string regiao) => Assert.Equal(regiao, Cep.Validar(cep).Detalhes["Região postal"]);

    [Theory]
    [InlineData("01000", "SP")] [InlineData("20000", "RJ")] [InlineData("29000", "ES")] [InlineData("30000", "MG")]
    [InlineData("40000", "BA")] [InlineData("49000", "SE")] [InlineData("50000", "PE")] [InlineData("57000", "AL")]
    [InlineData("58000", "PB")] [InlineData("59000", "RN")] [InlineData("60000", "CE")] [InlineData("64000", "PI")]
    [InlineData("65000", "MA")] [InlineData("66000", "PA")] [InlineData("68900", "AP")] [InlineData("69000", "AM")]
    [InlineData("69300", "RR")] [InlineData("69400", "AM")] [InlineData("69900", "AC")] [InlineData("70000", "DF")]
    [InlineData("72800", "GO")] [InlineData("73000", "DF")] [InlineData("73700", "GO")] [InlineData("76800", "RO")]
    [InlineData("77000", "TO")] [InlineData("78000", "MT")] [InlineData("78899", "MT")] [InlineData("79000", "MS")]
    [InlineData("80000", "PR")] [InlineData("88000", "SC")] [InlineData("90000", "RS")]
    public void Inicio_de_cada_faixa_de_cep(string prefixo, string uf) => Assert.Equal(uf, Cep.Uf(prefixo + "000"));

    [Theory]
    [InlineData("78900")] // entre MT (até 78899) e MS (a partir de 79000)
    [InlineData("00999")]
    public void Buracos_entre_faixas_de_cep(string prefixo) => Assert.Null(Cep.Uf(prefixo + "000"));

    [Theory]
    [InlineData("gmial.com", "gmail.com")] [InlineData("gmal.com", "gmail.com")] [InlineData("gmai.com", "gmail.com")]
    [InlineData("gnail.com", "gmail.com")] [InlineData("gmail.con", "gmail.com")] [InlineData("gmail.co", "gmail.com")]
    [InlineData("gmail.com.br", "gmail.com")] [InlineData("gamil.com", "gmail.com")] [InlineData("hotmial.com", "hotmail.com")]
    [InlineData("hotmal.com", "hotmail.com")] [InlineData("hotmail.con", "hotmail.com")] [InlineData("hotmai.com", "hotmail.com")]
    [InlineData("outlok.com", "outlook.com")] [InlineData("outlook.con", "outlook.com")] [InlineData("yahoo.con", "yahoo.com")]
    [InlineData("yaho.com.br", "yahoo.com.br")] [InlineData("uol.con.br", "uol.com.br")] [InlineData("bol.con.br", "bol.com.br")]
    [InlineData("icloud.con", "icloud.com")]
    public void Todas_as_correcoes_de_dominio(string errado, string certo) => Assert.Equal($"x@{certo}", Email.Sugestao($"x@{errado}"));

    [Fact]
    public void Email_informa_o_dominio() => Assert.Equal("empresa.com.br", Email.Validar("ana@Empresa.com.br").Detalhes["Domínio"]);
}

public class FronteirasTests
{
    [Fact]
    public void Cartao_aceita_exatamente_13_e_19_digitos()
    {
        foreach (var tamanho in new[] { 13, 19 })
        {
            var corpo = "4" + new string('1', tamanho - 2);
            Assert.True(Cartao.EhValido(corpo + Digitos.Modulo10(corpo)), $"{tamanho} dígitos");
        }
    }

    [Theory]
    [InlineData("510000", "Mastercard")] [InlineData("559999", "Mastercard")]
    [InlineData("222100", "Mastercard")] [InlineData("272099", "Mastercard")]
    [InlineData("509999", "Elo")]         // logo antes dos 51: faixa da Elo
    [InlineData("560000", null)]          // logo depois dos 55
    [InlineData("222099", null)]          // logo antes da faixa 2-series
    [InlineData("272100", null)]          // logo depois
    public void Faixas_da_mastercard(string bin, string? bandeira) => Assert.Equal(bandeira, Cartao.Bandeira(bin + "0000000000"));

    [Fact]
    public void Bandeira_precisa_de_6_digitos()
    {
        Assert.Equal("Visa", Cartao.Bandeira("411111"));
        Assert.Null(Cartao.Bandeira("41111"));
    }

    [Fact]
    public void Comeca_com_34_mas_tem_16_digitos_nao_e_amex()
    {
        Assert.Null(Cartao.Bandeira("3400000000000000"));
        Assert.Equal("3400 0000 0000 0000", Cartao.Formatar("3400000000000000"));
    }

    [Fact]
    public void Quinze_digitos_que_nao_sao_amex_seguem_em_grupos_de_4() =>
        Assert.Equal("3500 0000 0000 000", Cartao.Formatar("350000000000000"));

    [Fact]
    public void Mascara_a_partir_de_13_digitos() => Assert.Equal("**** **** **** 1111", Cartao.Mascarar("4111111111111"));

    [Fact]
    public void Amex_gera_os_dois_prefixos()
    {
        var prefixos = Enumerable.Range(0, 40).Select(s => Cartao.Gerar(new Random(s), "American Express")[..2]).ToHashSet();
        Assert.Equal(["34", "37"], prefixos.Order());
    }

    [Fact]
    public void Luhn_nao_aceita_letra_mesmo_quando_a_conta_fecharia()
    {
        // Com uma letra no meio, a conta do módulo 10 ainda "funciona" (código ASCII); o Luhn tem de recusar.
        var corpo = "4A" + new string('0', 13);
        Assert.False(Cartao.Luhn(corpo + Digitos.Modulo10(corpo)));
    }

    [Fact]
    public void Email_com_exatamente_254_caracteres_e_parte_local_de_64()
    {
        var local64 = new string('a', 64);
        Assert.True(Email.EhValido($"{local64}@x.com"));
        var dominio = string.Join('.', Enumerable.Repeat(new string('b', 60), 4)); // 243 caracteres
        var email = $"{new string('a', 254 - dominio.Length - 5)}@{dominio}.com";
        Assert.Equal(254, email.Length);
        Assert.True(Email.EhValido(email));
    }

    [Fact]
    public void Chave_pix_de_email_com_exatamente_77_caracteres()
    {
        var chave = new string('a', 64) + "@exemplos.com"; // 64 é o máximo antes do @
        Assert.Equal(77, chave.Length);
        Assert.True(ChavePix.EhValido(chave));
    }

    [Fact]
    public void Chave_pix_com_11_caracteres_e_letras_nao_e_cpf() =>
        Assert.Equal("Não é CPF, CNPJ, celular (+55...), e-mail nem chave aleatória.", ChavePix.Validar("ABCDEFGHIJ1").Erro);

    [Theory]
    [InlineData("(11) 6765-4321")]
    [InlineData("(11) 7765-4321")]
    [InlineData("(11) 9765-4321")]
    public void Celular_antigo_sem_o_9_com_qualquer_inicio(string telefone) =>
        Assert.StartsWith("Parece um celular sem o 9", Telefone.Validar(telefone).Erro);

    [Fact]
    public void Telefone_gerado_por_padrao_e_celular() => Assert.True(Telefone.EhCelular(Telefone.Gerar(new Random(4))));

    [Fact]
    public void Cnpj_gerado_numerico_so_tem_digitos() => Assert.All(Enumerable.Range(0, 20), s => Assert.True(Cnpj.Gerar(new Random(s)).All(char.IsAsciiDigit)));

    [Fact]
    public void Cnpj_alfanumerico_sempre_tem_letra_na_raiz() =>
        Assert.All(Enumerable.Range(0, 50), s => Assert.Contains(Cnpj.Gerar(new Random(s), alfanumerico: true)[..8], char.IsAsciiLetter));

    /// <summary>Cada gerador usa a semente recebida: mesma semente, mesmo valor; sementes diferentes, valores diferentes.</summary>
    [Fact]
    public void Geradores_respeitam_a_semente()
    {
        foreach (var v in Validadores.Todos)
        {
            Assert.Equal(v.Gerar(new Random(42)), v.Gerar(new Random(42)));
            Assert.True(Enumerable.Range(0, 5).Select(s => v.Gerar(new Random(s))).Distinct().Count() > 1, v.Tipo);
        }
        Assert.Equal(Cnpj.Gerar(new Random(1), true), Cnpj.Gerar(new Random(1), true));
        Assert.Equal(Boleto.GerarArrecadacao(new Random(1)), Boleto.GerarArrecadacao(new Random(1)));
        Assert.Equal(Telefone.Gerar(new Random(1), false), Telefone.Gerar(new Random(1), false));
        Assert.Equal(Cartao.Gerar(new Random(1), "Elo"), Cartao.Gerar(new Random(1), "Elo"));
    }

    [Fact]
    public void Boleto_gerado_sem_valor_fica_entre_10_e_5000_reais()
    {
        foreach (var s in Enumerable.Range(0, 30))
        {
            var centavos = long.Parse(Boleto.GerarBancario(new Random(s))[37..]);
            Assert.InRange(centavos, 1000, 500000);
        }
    }

    [Fact]
    public void Validar_sem_data_usa_hoje_e_com_data_usa_a_data()
    {
        // O mesmo fator 1000 é 22/02/2025 perto de hoje e 03/07/2000 perto de 2000.
        const string BancoDoBrasil = "00190000090000000000000000000018310000000009990";
        Assert.Equal("03/07/2000", Boleto.Validar(BancoDoBrasil, new DateOnly(2000, 6, 1)).Detalhes["Vencimento"]);
        Assert.Equal("22/02/2025", Boleto.Validar(BancoDoBrasil).Detalhes["Vencimento"]);
    }

    [Fact]
    public void Empate_de_distancia_entre_os_ciclos_fica_com_o_antigo()
    {
        // Fator 5000: 1997-10-07 + 5000 dias e 2025-02-22 + 4000 dias; "hoje" exatamente no meio.
        var antiga = new DateOnly(1997, 10, 7).AddDays(5000);
        var nova = new DateOnly(2025, 2, 22).AddDays(4000);
        var meio = DateOnly.FromDayNumber((antiga.DayNumber + nova.DayNumber) / 2);
        Assert.Equal(antiga.DayNumber + nova.DayNumber, meio.DayNumber * 2); // a soma é par: o meio é exato
        Assert.Equal(antiga, Boleto.Vencimento(5000, meio));
        Assert.Equal(nova, Boleto.Vencimento(5000, meio.AddDays(1)));
    }

    [Fact]
    public void Modulo_11_da_arrecadacao_com_resto_1_e_resto_10()
    {
        // Montada pela referência em Python: o DV geral sai de resto 1 (vira 0) e o 3º bloco de resto 10 (vira 1).
        var r = Boleto.Validar("858000000038085437164879059640235921563416858783");
        Assert.True(r.Valido, r.Erro);
        Assert.Equal("R$ 308,54", r.Detalhes["Valor"]);
    }
}

/// <summary>Detalhes e formatos que a segunda rodada do Stryker mostrou que ninguém conferia.</summary>
public class DetalhesTests
{
    [Fact]
    public void Telefone_informa_o_ddd() => Assert.Equal("47", Telefone.Validar("(47) 3456-7890").Detalhes["DDD"]);

    [Fact]
    public void Cartao_informa_o_numero_mascarado() =>
        Assert.Equal("**** **** **** 1111", Cartao.Validar("4111111111111111").Detalhes["Mascarado"]);

    [Fact]
    public void Quinze_digitos_sem_34_ou_37_nao_e_amex() =>
        Assert.Equal("Visa", Cartao.Bandeira("4" + new string('0', 14)));

    [Fact]
    public void Cartao_gerado_por_padrao_e_visa() =>
        Assert.All(Enumerable.Range(0, 20), s => Assert.Equal("Visa", Cartao.Bandeira(Cartao.Gerar(new Random(s)))));

    [Fact]
    public void Cnpj_alfanumerico_gerado_mistura_letras_e_numeros_na_raiz() =>
        Assert.Contains(Enumerable.Range(0, 50).Select(s => Cnpj.Gerar(new Random(s), alfanumerico: true)[..8]),
            raiz => raiz.Any(char.IsAsciiDigit));

    [Fact]
    public void Tipo_do_boleto_e_texto_do_vencimento()
    {
        var bancario = Boleto.Validar(Boleto.GerarBancario(new Random(1)));
        Assert.Equal("Boleto bancário", bancario.Detalhes["Tipo"]);
        Assert.Equal("Arrecadação (conta de consumo ou tributo)", Boleto.Validar(Boleto.GerarArrecadacao(new Random(1))).Detalhes["Tipo"]);
    }

    [Fact]
    public void Chave_pix_de_celular_e_formatada_com_o_55() =>
        Assert.Equal("+55 (11) 98765-4321", ChavePix.Validar("+5511987654321").Formatado);
}
