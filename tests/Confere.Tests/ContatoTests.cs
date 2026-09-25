namespace Confere.Tests;

public class CepTests
{
    [Theory]
    [InlineData("01310-100", "SP")] // Av. Paulista
    [InlineData("20040-020", "RJ")]
    [InlineData("70040-010", "DF")]
    [InlineData("69005-000", "AM")]
    [InlineData("69301-000", "RR")]
    [InlineData("69900-000", "AC")]
    [InlineData("76801-000", "RO")]
    [InlineData("90010-000", "RS")]
    [InlineData("88010000", "SC")]
    public void Informa_a_uf_pela_faixa(string cep, string uf)
    {
        var r = Cep.Validar(cep);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal(uf, r.Detalhes["UF"]);
    }

    [Theory]
    [InlineData(null, "Informe o CEP.")]
    [InlineData("0131A-100", "O CEP só pode ter números e hífen.")]
    [InlineData("01310-10", "O CEP tem 8 dígitos; foram informados 7.")]
    [InlineData("00000-000", "CEP fora das faixas usadas pelos Correios.")]
    [InlineData("00999-999", "CEP fora das faixas usadas pelos Correios.")]
    public void Recusa_cep_invalido(string? cep, string erro) => Assert.Equal(erro, Cep.Validar(cep).Erro);

    [Theory]
    [InlineData("01000000", "SP")] // primeira faixa, início
    [InlineData("99999999", "RS")] // última faixa, fim
    [InlineData("68899999", "PA")] // fronteira PA/AP
    [InlineData("68900000", "AP")]
    [InlineData("72799999", "DF")] // fronteira DF/GO
    [InlineData("72800000", "GO")]
    public void Respeita_as_fronteiras_das_faixas(string cep, string uf) => Assert.Equal(uf, Cep.Uf(cep));

    [Fact]
    public void Formata_e_informa_a_regiao()
    {
        var r = Cep.Validar("01310100");
        Assert.Equal("01310-100", r.Formatado);
        Assert.Equal("Grande São Paulo e interior de SP", r.Detalhes["Região postal"]);
        Assert.Null(Cep.Uf("123"));
    }
}

public class TelefoneTests
{
    [Theory]
    [InlineData("(11) 98765-4321", "11987654321", "Celular", "SP")]
    [InlineData("+55 21 99876-5432", "21998765432", "Celular", "RJ")]
    [InlineData("5561912345678", "61912345678", "Celular", "DF")]
    [InlineData("011 98765-4321", "11987654321", "Celular", "SP")] // 0 de longa distância
    [InlineData("(47) 3456-7890", "4734567890", "Fixo", "SC")]
    [InlineData("0 51 3222-1111", "5132221111", "Fixo", "RS")]
    public void Aceita_formatos_comuns(string telefone, string normalizado, string tipo, string uf)
    {
        var r = Telefone.Validar(telefone);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal(normalizado, r.Normalizado);
        Assert.Equal(tipo, r.Detalhes["Tipo"]);
        Assert.Equal(uf, r.Detalhes["UF"]);
        Assert.Equal($"+55{normalizado}", r.Detalhes["Internacional (E.164)"]);
    }

    [Theory]
    [InlineData(null, "Informe o telefone.")]
    [InlineData("11 9876A-4321", "O telefone só pode ter números, espaços, parênteses, hífen e +.")]
    [InlineData("+1 212 555 0100", "Só telefones do Brasil (+55).")]
    [InlineData("98765-4321", "Informe DDD + número (10 ou 11 dígitos).")]
    [InlineData("(20) 98765-4321", "DDD 20 não existe.")]
    [InlineData("(11) 88765-4321", "Celular com 9 dígitos começa com 9.")]
    [InlineData("(11) 8765-4321", "Parece um celular sem o 9 na frente. Desde 2016 todo celular tem 9 dígitos.")]
    [InlineData("(11) 1765-4321", "Telefone fixo começa com 2, 3, 4 ou 5.")]
    public void Recusa_com_a_mensagem_certa(string? telefone, string erro) => Assert.Equal(erro, Telefone.Validar(telefone).Erro);

    [Fact]
    public void Formata_fixo_e_celular()
    {
        Assert.Equal("(11) 98765-4321", Telefone.Formatar("11987654321"));
        Assert.Equal("(11) 3456-7890", Telefone.Formatar("1134567890"));
        Assert.Equal("123", Telefone.Formatar("123"));
        Assert.True(Telefone.EhCelular("11987654321"));
        Assert.False(Telefone.EhCelular("1134567890"));
    }

    [Fact]
    public void Gera_fixo_e_celular_validos()
    {
        var r = new Random(1);
        Assert.Equal("Fixo", Telefone.Validar(Telefone.Gerar(r, celular: false)).Detalhes["Tipo"]);
        Assert.Equal("Celular", Telefone.Validar(Telefone.Gerar(r, celular: true)).Detalhes["Tipo"]);
    }
}

public class EmailTests
{
    [Theory]
    [InlineData("ana@empresa.com.br")]
    [InlineData("ana.souza+rh@sub.empresa.com")]
    [InlineData("o'brien@exemplo.org")]
    [InlineData("  Ana@Exemplo.COM ")]
    public void Aceita_emails_validos(string email) => Assert.True(Email.EhValido(email));

    [Theory]
    [InlineData(null, "Informe o e-mail.")]
    [InlineData("ana.empresa.com", "O e-mail precisa de um único @ entre o nome e o domínio.")]
    [InlineData("ana@@empresa.com", "O e-mail precisa de um único @ entre o nome e o domínio.")]
    [InlineData("@empresa.com", "O e-mail precisa de um único @ entre o nome e o domínio.")]
    [InlineData("ana@", "O e-mail precisa de um único @ entre o nome e o domínio.")]
    [InlineData(".ana@empresa.com", "Caracteres inválidos antes do @ (ou ponto no começo, no fim ou repetido).")]
    [InlineData("ana..souza@empresa.com", "Caracteres inválidos antes do @ (ou ponto no começo, no fim ou repetido).")]
    [InlineData("ana souza@empresa.com", "Caracteres inválidos antes do @ (ou ponto no começo, no fim ou repetido).")]
    [InlineData("ana@empresa", "Domínio inválido (ex.: empresa.com.br).")]
    [InlineData("ana@-empresa.com", "Domínio inválido (ex.: empresa.com.br).")]
    [InlineData("ana@empresa..com", "Domínio inválido (ex.: empresa.com.br).")]
    [InlineData("ana@empresa.c", "A terminação do domínio precisa ter só letras (ex.: .com, .br).")]
    [InlineData("ana@empresa.c0m", "A terminação do domínio precisa ter só letras (ex.: .com, .br).")]
    public void Recusa_com_a_mensagem_certa(string? email, string erro) => Assert.Equal(erro, Email.Validar(email).Erro);

    [Fact]
    public void Recusa_partes_longas_demais()
    {
        Assert.Equal("A parte antes do @ tem no máximo 64 caracteres.", Email.Validar(new string('a', 65) + "@x.com").Erro);
        Assert.Equal("E-mail longo demais (máximo de 254 caracteres).", Email.Validar("a@" + new string('b', 250) + ".com").Erro);
    }

    [Theory]
    [InlineData("maria@gmial.com", "maria@gmail.com")]
    [InlineData("maria@HOTMIAL.com", "maria@hotmail.com")]
    [InlineData("maria@gmail.con", "maria@gmail.com")]
    [InlineData("maria@gmail.com", null)]
    public void Sugere_correcao_de_dominio(string email, string? sugestao) => Assert.Equal(sugestao, Email.Sugestao(email));

    [Fact]
    public void Normaliza_o_dominio_em_minusculas_mantendo_o_nome() =>
        Assert.Equal("Ana@exemplo.com", Email.Validar("Ana@Exemplo.COM").Normalizado);
}

public class PlacaTests
{
    [Theory]
    [InlineData("ABC-1234", "Antigo (cinza)", "ABC-1234")]
    [InlineData("abc 1234", "Antigo (cinza)", "ABC-1234")]
    [InlineData("BRA2E19", "Mercosul", "BRA2E19")]
    [InlineData("bra-2e19", "Mercosul", "BRA2E19")]
    public void Aceita_os_dois_padroes(string placa, string padrao, string formatada)
    {
        var r = Placa.Validar(placa);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal(padrao, r.Detalhes["Padrão"]);
        Assert.Equal(formatada, r.Formatado);
    }

    [Theory]
    [InlineData(null, "Informe a placa.")]
    [InlineData("AB-1234", "A placa tem 7 caracteres: 3 letras e 4 números (ABC-1234) ou ABC1D23 (Mercosul).")]
    [InlineData("ABC_1234", "A placa tem 7 caracteres: 3 letras e 4 números (ABC-1234) ou ABC1D23 (Mercosul).")]
    [InlineData("1BC1234", "Formato inválido: use ABC-1234 ou ABC1D23.")]
    [InlineData("ABC12D4", "Formato inválido: use ABC-1234 ou ABC1D23.")]
    public void Recusa_placa_invalida(string? placa, string erro) => Assert.Equal(erro, Placa.Validar(placa).Erro);

    [Theory]
    [InlineData("ABC-1234", "ABC1C34")]
    [InlineData("XYZ-9087", "XYZ9A87")]
    [InlineData("KLM-4999", "KLM4J99")]
    public void Converte_para_mercosul(string antiga, string mercosul)
    {
        Assert.Equal(mercosul, Placa.ParaMercosul(antiga));
        Assert.Equal(mercosul, Placa.Validar(antiga).Detalhes["Equivalente Mercosul"]);
        Assert.Equal(antiga, Placa.Validar(mercosul).Detalhes["Equivalente antigo"]);
    }

    [Fact]
    public void Nao_converte_o_que_nao_e_placa_antiga()
    {
        Assert.Null(Placa.ParaMercosul("BRA2E19"));
        Assert.Null(Placa.ParaMercosul(null));
    }
}
