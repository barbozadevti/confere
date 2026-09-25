using System.Globalization;
using System.Text.RegularExpressions;

namespace Confere;

/// <summary>Cartão de pagamento: 13 a 19 dígitos, verificador de Luhn e bandeira pelo início do número.</summary>
public static class Cartao
{
    public const string Tipo = "cartao";

    // Faixas de BIN (6 primeiros dígitos) da Elo, que se misturam com Visa e Mastercard e por isso vêm antes.
    private static readonly (int De, int Ate)[] Elo =
    [
        (401178, 401179), (431274, 431274), (438935, 438935), (451416, 451416), (457393, 457393),
        (457631, 457632), (504175, 504175), (506699, 506778), (509000, 509999), (627780, 627780),
        (636297, 636297), (636368, 636368), (650031, 650033), (650035, 650051), (650405, 650439),
        (650485, 650538), (650541, 650598), (650700, 650718), (650720, 650727), (650901, 650920),
        (651652, 651679), (655000, 655019), (655021, 655058),
    ];

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe o número do cartão.");
        var numero = Digitos.Limpar(valor, char.IsAsciiDigit, "- ");
        if (numero is null)
            return Resultado.Falha(Tipo, "O número do cartão só tem dígitos (espaços e hífens são ignorados).");
        if (numero.Length is < 13 or > 19)
            return Resultado.Falha(Tipo, $"Cartões têm de 13 a 19 dígitos; foram informados {numero.Length}.");
        if (!Luhn(numero))
            return Resultado.Falha(Tipo, "Número inválido (falhou no verificador de Luhn).");

        var bandeira = Bandeira(numero);
        return Resultado.Ok(Tipo, numero, Formatar(numero), new Dictionary<string, string>
        {
            ["Bandeira"] = bandeira ?? "Não identificada",
            ["Mascarado"] = Mascarar(numero),
        });
    }

    /// <summary>Luhn: o último dígito é o verificador em módulo 10 dos anteriores.</summary>
    public static bool Luhn(string digitos) =>
        digitos.Length > 1 && digitos.All(char.IsAsciiDigit) && Digitos.Modulo10(digitos.AsSpan(0, digitos.Length - 1)) == digitos[^1] - '0';

    public static string? Bandeira(string? valor)
    {
        var n = Digitos.Somente(valor);
        if (n.Length < 6)
            return null;
        var bin = int.Parse(n[..6]);
        bool Comeca(params string[] prefixos) => prefixos.Any(n.StartsWith);

        if (Elo.Any(f => bin >= f.De && bin <= f.Ate))
            return "Elo";
        if (Comeca("606282", "3841"))
            return "Hipercard";
        if (Comeca("34", "37") && n.Length == 15)
            return "American Express";
        if (Comeca("36", "38", "300", "301", "302", "303", "304", "305"))
            return "Diners Club";
        if (Comeca("6011", "65", "644", "645", "646", "647", "648", "649"))
            return "Discover";
        if (bin is >= 510000 and <= 559999 or >= 222100 and <= 272099)
            return "Mastercard";
        if (Comeca("4"))
            return "Visa";
        return null;
    }

    /// <summary>Mostra só os 4 últimos dígitos: "**** **** **** 1234".</summary>
    public static string Mascarar(string? valor)
    {
        var n = Digitos.Somente(valor);
        return n.Length < 13 ? "" : $"**** **** **** {n[^4..]}";
    }

    /// <summary>Grupos de 4 (Amex: 4-6-5).</summary>
    public static string Formatar(string? valor)
    {
        var n = Digitos.Somente(valor);
        if (n.Length == 15 && n[0] == '3' && n[1] is '4' or '7')
            return $"{n[..4]} {n[4..10]} {n[10..]}";
        return string.Join(' ', n.Chunk(4).Select(g => new string(g)));
    }

    // Stryker disable once String : equivalente; bandeira desconhecida também gera Visa.
    public static string Gerar(Random? aleatorio = null) => Gerar(aleatorio, "Visa");

    /// <summary>Número fictício válido no Luhn para a bandeira (Visa, Mastercard, Elo, American Express ou Hipercard).</summary>
    public static string Gerar(Random? aleatorio, string bandeira)
    {
        var r = aleatorio ?? Random.Shared;
        var (prefixo, tamanho) = bandeira switch
        {
            "Mastercard" => ($"5{r.Next(1, 6)}", 16),
            "Elo" => ("636368", 16),
            // Stryker disable once Equality : equivalente; inverter o sorteio só troca a proporção entre 34 e 37.
            "American Express" => (r.Next(2) == 0 ? "34" : "37", 15),
            "Hipercard" => ("606282", 16),
            _ => ("4", 16),
        };
        var corpo = prefixo + Digitos.Aleatorios(r, tamanho - prefixo.Length - 1);
        return corpo + Digitos.Modulo10(corpo);
    }
}

/// <summary>
/// Boleto: linha digitável bancária (47 dígitos), de arrecadação/convênio (48 dígitos, começa com 8)
/// ou código de barras (44). Confere todos os dígitos verificadores e extrai banco, valor e vencimento.
/// </summary>
public static class Boleto
{
    public const string Tipo = "boleto";

    // Febraban: o fator de vencimento chegou a 9999 em 21/02/2025 e recomeçou em 1000 no dia seguinte.
    private static readonly DateOnly BaseAntiga = new(1997, 10, 7);
    private static readonly DateOnly BaseNova = new(2025, 2, 22);

    private static readonly Dictionary<string, string> Bancos = new()
    {
        ["001"] = "Banco do Brasil", ["033"] = "Santander", ["041"] = "Banrisul", ["070"] = "BRB", ["077"] = "Inter",
        ["104"] = "Caixa Econômica Federal", ["208"] = "BTG Pactual", ["212"] = "Banco Original", ["237"] = "Bradesco",
        ["260"] = "Nubank", ["290"] = "PagBank", ["323"] = "Mercado Pago", ["336"] = "C6 Bank", ["341"] = "Itaú Unibanco",
        ["380"] = "PicPay", ["422"] = "Safra", ["748"] = "Sicredi", ["756"] = "Sicoob",
    };

    private static readonly Dictionary<char, string> Segmentos = new()
    {
        ['1'] = "Prefeituras", ['2'] = "Saneamento", ['3'] = "Energia elétrica e gás", ['4'] = "Telecomunicações",
        ['5'] = "Órgãos governamentais", ['6'] = "Carnês e assemelhados", ['7'] = "Multas de trânsito", ['9'] = "Uso exclusivo do banco",
    };

    private static readonly CultureInfo Br = CultureInfo.GetCultureInfo("pt-BR");

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor) => Validar(valor, null);

    /// <param name="valor">Linha digitável ou código de barras.</param>
    /// <param name="hoje">Data de referência para interpretar o fator de vencimento (padrão: hoje).</param>
    public static Resultado Validar(string? valor, DateOnly? hoje)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe a linha digitável ou o código de barras.");
        var n = Digitos.Limpar(valor, char.IsAsciiDigit, ". -");
        if (n is null)
            return Resultado.Falha(Tipo, "A linha digitável só tem números (pontos e espaços são ignorados).");
        var referencia = hoje ?? DateOnly.FromDateTime(DateTime.Today);
        return n.Length switch
        {
            47 when n[0] != '8' => Bancario(n, referencia),
            48 when n[0] == '8' => Arrecadacao(n),
            44 when n[0] == '8' => ArrecadacaoPorCodigo(n),
            44 => BancarioPorCodigo(n, referencia),
            _ => Resultado.Falha(Tipo, $"Boleto bancário tem 47 dígitos, conta de consumo/tributo tem 48 e o código de barras tem 44; foram informados {n.Length}."),
        };
    }

    // ---------- Bancário ----------

    private static Resultado Bancario(string ld, DateOnly hoje)
    {
        (string Campo, int Inicio, int Dv)[] campos = [("1º", 0, 9), ("2º", 10, 20), ("3º", 21, 31)];
        foreach (var (nome, inicio, dv) in campos)
            if (Digitos.Modulo10(ld.AsSpan(inicio, dv - inicio)) != ld[dv] - '0')
                return Resultado.Falha(Tipo, $"O dígito do {nome} campo não confere. Confira a digitação.");

        var codigo = ld[..4] + ld[32] + ld[33..47] + ld[4..9] + ld[10..20] + ld[21..31];
        return BancarioPorCodigo(codigo, hoje, ld);
    }

    private static Resultado BancarioPorCodigo(string codigo, DateOnly hoje, string? linha = null)
    {
        if (codigo[3] != '9')
            return Resultado.Falha(Tipo, "Código de moeda inválido (boletos em real usam 9).");
        if (DvGeralBancario(codigo) != codigo[4] - '0')
            return Resultado.Falha(Tipo, "O dígito verificador geral não confere.");

        // Stryker disable once Assignment : equivalente; a linha recebida é a mesma que seria recalculada.
        linha ??= LinhaDigitavel(codigo);
        var banco = codigo[..3];
        var detalhes = new Dictionary<string, string>
        {
            ["Tipo"] = "Boleto bancário",
            ["Banco"] = Bancos.TryGetValue(banco, out var nome) ? $"{banco} - {nome}" : banco,
            ["Valor"] = ValorTexto(codigo[9..19]),
            // Stryker disable once String : equivalente; em pt-BR o formato padrão de data já é dd/MM/yyyy.
            ["Vencimento"] = Vencimento(int.Parse(codigo[5..9]), hoje)?.ToString("dd/MM/yyyy", Br) ?? "Sem vencimento (à vista)",
            ["Código de barras"] = codigo,
        };
        return Resultado.Ok(Tipo, linha, FormatarBancario(linha), detalhes);
    }

    /// <summary>DV geral: módulo 11 com pesos 2 a 9 da direita para a esquerda; 0, 10 e 11 viram 1.</summary>
    private static int DvGeralBancario(string codigo)
    {
        var dv = 11 - SomaPesos(codigo[..4] + codigo[5..]) % 11;
        return dv is 0 or 10 or 11 ? 1 : dv;
    }

    private static int SomaPesos(string numeros)
    {
        int soma = 0, peso = 2;
        for (var i = numeros.Length - 1; i >= 0; i--)
        {
            soma += (numeros[i] - '0') * peso;
            peso = peso == 9 ? 2 : peso + 1;
        }
        return soma;
    }

    private static string LinhaDigitavel(string codigo)
    {
        var livre = codigo[19..];
        var c1 = codigo[..4] + livre[..5];
        var c2 = livre[5..15];
        var c3 = livre[15..25];
        return $"{c1}{Digitos.Modulo10(c1)}{c2}{Digitos.Modulo10(c2)}{c3}{Digitos.Modulo10(c3)}{codigo[4]}{codigo[5..19]}";
    }

    private static string FormatarBancario(string ld) =>
        $"{ld[..5]}.{ld[5..10]} {ld[10..15]}.{ld[15..21]} {ld[21..26]}.{ld[26..32]} {ld[32]} {ld[33..]}";

    /// <summary>
    /// Data do fator de vencimento. Como o fator recomeçou em 2025, o mesmo número vale duas datas;
    /// fica a mais próxima da data de referência, como fazem os bancos.
    /// </summary>
    public static DateOnly? Vencimento(int fator, DateOnly hoje)
    {
        if (fator == 0)
            return null;
        var antiga = BaseAntiga.AddDays(fator);
        if (fator < 1000)
            return antiga;
        var nova = BaseNova.AddDays(fator - 1000);
        return Math.Abs(nova.DayNumber - hoje.DayNumber) < Math.Abs(antiga.DayNumber - hoje.DayNumber) ? nova : antiga;
    }

    /// <summary>Fator de vencimento de uma data (ciclo atual, a partir de 22/02/2025).</summary>
    public static int Fator(DateOnly vencimento) =>
        vencimento >= BaseNova ? 1000 + (vencimento.DayNumber - BaseNova.DayNumber) % 9000 : vencimento.DayNumber - BaseAntiga.DayNumber;

    // ---------- Arrecadação (contas de consumo e tributos) ----------

    private static Resultado Arrecadacao(string ld)
    {
        var modulo10 = ld[2] is '6' or '7';
        if (ld[2] is not ('6' or '7' or '8' or '9'))
            return Resultado.Falha(Tipo, "Identificador de valor inválido (3º dígito deve ser 6, 7, 8 ou 9).");
        for (var bloco = 0; bloco < 4; bloco++)
        {
            var numeros = ld.Substring(bloco * 12, 11);
            var dv = modulo10 ? Digitos.Modulo10(numeros) : Modulo11Arrecadacao(numeros);
            if (dv != ld[bloco * 12 + 11] - '0')
                return Resultado.Falha(Tipo, $"O dígito do {bloco + 1}º bloco não confere. Confira a digitação.");
        }
        var codigo = string.Concat(Enumerable.Range(0, 4).Select(b => ld.Substring(b * 12, 11)));
        return ArrecadacaoPorCodigo(codigo, ld);
    }

    private static Resultado ArrecadacaoPorCodigo(string codigo, string? linha = null)
    {
        if (codigo[2] is not ('6' or '7' or '8' or '9'))
            return Resultado.Falha(Tipo, "Identificador de valor inválido (3º dígito deve ser 6, 7, 8 ou 9).");
        var modulo10 = codigo[2] is '6' or '7';
        var semDv = codigo[..3] + codigo[4..];
        if ((modulo10 ? Digitos.Modulo10(semDv) : Modulo11Arrecadacao(semDv)) != codigo[3] - '0')
            return Resultado.Falha(Tipo, "O dígito verificador geral não confere.");

        // Stryker disable once Assignment : equivalente; a linha recebida é a mesma que seria recalculada.
        linha ??= string.Concat(Enumerable.Range(0, 4).Select(b =>
        {
            var bloco = codigo.Substring(b * 11, 11);
            return bloco + (modulo10 ? Digitos.Modulo10(bloco) : Modulo11Arrecadacao(bloco));
        }));
        var detalhes = new Dictionary<string, string>
        {
            ["Tipo"] = "Arrecadação (conta de consumo ou tributo)",
            ["Segmento"] = Segmentos.GetValueOrDefault(codigo[1], "Desconhecido"),
            ["Valor"] = codigo[2] is '6' or '8' ? ValorTexto(codigo[4..15]) : "Referência (não é o valor em reais)",
            ["Código de barras"] = codigo,
        };
        var formatado = string.Join(' ', Enumerable.Range(0, 4).Select(b => $"{linha.Substring(b * 12, 11)}-{linha[b * 12 + 11]}"));
        return Resultado.Ok(Tipo, linha, formatado, detalhes);
    }

    /// <summary>Módulo 11 da arrecadação: pesos 2 a 9 da direita; resto 0 ou 1 vira 0.</summary>
    private static int Modulo11Arrecadacao(string numeros)
    {
        var resto = SomaPesos(numeros) % 11;
        return resto <= 1 ? 0 : 11 - resto;
    }

    private static string ValorTexto(string centavos) => (decimal.Parse(centavos) / 100).ToString("C", Br);

    // ---------- Geração ----------

    public static string Gerar(Random? aleatorio = null) => GerarBancario(aleatorio);

    /// <summary>Linha digitável bancária fictícia, com todos os dígitos corretos.</summary>
    public static string GerarBancario(Random? aleatorio = null, decimal? valor = null, DateOnly? vencimento = null, string banco = "341")
    {
        var r = aleatorio ?? Random.Shared;
        var venc = vencimento ?? DateOnly.FromDateTime(DateTime.Today).AddDays(r.Next(5, 60));
        var centavos = (long)Math.Round((valor ?? r.Next(1000, 500000) / 100m) * 100);
        var semDv = $"{banco}9{Fator(venc):0000}{centavos:0000000000}{Digitos.Aleatorios(r, 25)}";
        var codigo = semDv[..4] + DvGeralBancario(semDv[..4] + "0" + semDv[4..]) + semDv[4..];
        return LinhaDigitavel(codigo);
    }

    /// <summary>Linha digitável de arrecadação fictícia (48 dígitos), com valor em reais e módulo 10.</summary>
    public static string GerarArrecadacao(Random? aleatorio = null, char segmento = '2')
    {
        var r = aleatorio ?? Random.Shared;
        var semDv = $"8{segmento}6{r.Next(1000, 90000):00000000000}{Digitos.Aleatorios(r, 29)}";
        var codigo = semDv[..3] + Digitos.Modulo10(semDv) + semDv[3..];
        return string.Concat(Enumerable.Range(0, 4).Select(b =>
        {
            var bloco = codigo.Substring(b * 11, 11);
            return bloco + Digitos.Modulo10(bloco);
        }));
    }
}

/// <summary>
/// Chave PIX: identifica o tipo (CPF, CNPJ, celular, e-mail ou aleatória) e valida conforme as regras
/// do Banco Central (celular no formato +55, e-mail até 77 caracteres, aleatória como UUID).
/// </summary>
public static partial class ChavePix
{
    public const string Tipo = "pix";

    [GeneratedRegex("^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$")]
    private static partial Regex Aleatoria();

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe a chave PIX.");
        var chave = valor.Trim();

        if (Aleatoria().IsMatch(chave))
            return Ok(chave.ToLowerInvariant(), chave.ToLowerInvariant(), "Aleatória (EVP)");

        if (chave.Contains('@'))
        {
            if (chave.Length > 77)
                return Resultado.Falha(Tipo, "Chave de e-mail tem no máximo 77 caracteres.");
            var email = Email.Validar(chave);
            return email.Valido ? Ok(email.Normalizado!, email.Formatado!, "E-mail") : Resultado.Falha(Tipo, email.Erro!);
        }

        if (chave.StartsWith('+'))
        {
            var telefone = Telefone.Validar(chave);
            if (!telefone.Valido)
                return Resultado.Falha(Tipo, telefone.Erro!);
            if (telefone.Normalizado!.Length != 11)
                return Resultado.Falha(Tipo, "Chave de telefone precisa ser de celular.");
            return Ok($"+55{telefone.Normalizado}", $"+55 {telefone.Formatado}", "Celular");
        }

        var documento = Digitos.Limpar(chave.ToUpperInvariant(), char.IsAsciiLetterOrDigit);
        if (documento?.Length == 11 && documento.All(char.IsAsciiDigit))
        {
            var cpf = Cpf.Validar(documento);
            return cpf.Valido ? Ok(cpf.Normalizado!, cpf.Formatado!, "CPF")
                : Resultado.Falha(Tipo, $"Parece um CPF, mas {Frase(cpf.Erro!)}. Se for celular, comece com +55.");
        }
        if (documento?.Length == 14)
        {
            var cnpj = Cnpj.Validar(documento);
            return cnpj.Valido ? Ok(cnpj.Normalizado!, cnpj.Formatado!, "CNPJ") : Resultado.Falha(Tipo, $"Parece um CNPJ, mas {Frase(cnpj.Erro!)}.");
        }
        return Resultado.Falha(Tipo, "Não é CPF, CNPJ, celular (+55...), e-mail nem chave aleatória.");
    }

    // "Dígitos verificadores não conferem." vira "os dígitos verificadores não conferem" para caber na frase.
    private static string Frase(string erro) => char.ToLowerInvariant(erro[0]) + erro[1..].TrimEnd('.');

    private static Resultado Ok(string normalizado, string formatado, string tipoChave) =>
        Resultado.Ok(Tipo, normalizado, formatado, new Dictionary<string, string> { ["Tipo de chave"] = tipoChave });

    public static string Gerar(Random? aleatorio = null)
    {
        var r = aleatorio ?? Random.Shared;
        var bytes = new byte[16];
        r.NextBytes(bytes);
        return new Guid(bytes).ToString();
    }
}
