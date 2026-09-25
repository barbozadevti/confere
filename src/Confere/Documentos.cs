namespace Confere;

/// <summary>CPF: 11 dígitos, dois dígitos verificadores em módulo 11 (pesos 10..2 e 11..2).</summary>
public static class Cpf
{
    public const string Tipo = "cpf";

    // O 9º dígito indica a região fiscal onde o CPF foi emitido.
    private static readonly string[] Regioes =
    [
        "RS", "DF, GO, MS, MT e TO", "AC, AM, AP, PA, RO e RR", "CE, MA e PI", "AL, PB, PE e RN",
        "BA e SE", "MG", "ES e RJ", "SP", "PR e SC",
    ];

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe o CPF.");
        var cpf = Digitos.Limpar(valor, char.IsAsciiDigit);
        if (cpf is null)
            return Resultado.Falha(Tipo, "O CPF só pode ter números, pontos e hífen.");
        if (cpf.Length != 11)
            return Resultado.Falha(Tipo, $"O CPF tem 11 dígitos; foram informados {cpf.Length}.");
        if (Digitos.Repetidos(cpf))
            return Resultado.Falha(Tipo, "CPF com todos os dígitos iguais não existe.");
        if (cpf[9..] != Verificadores(cpf[..9]))
            return Resultado.Falha(Tipo, "Dígitos verificadores não conferem.");

        return Resultado.Ok(Tipo, cpf, Formatar(cpf), new Dictionary<string, string>
        {
            ["Região fiscal"] = Regioes[cpf[8] - '0'],
            ["Mascarado (LGPD)"] = Mascarar(cpf),
        });
    }

    /// <summary>Calcula os dois dígitos verificadores dos 9 primeiros dígitos.</summary>
    public static string Verificadores(string nove)
    {
        var numeros = Digitos.ParaNumeros(nove);
        var d1 = Digitos.Modulo11(numeros, [10, 9, 8, 7, 6, 5, 4, 3, 2]);
        var d2 = Digitos.Modulo11([.. numeros, d1], [11, 10, 9, 8, 7, 6, 5, 4, 3, 2]);
        return $"{d1}{d2}";
    }

    /// <summary>"12345678909" vira "123.456.789-09". Devolve a entrada se não tiver 11 dígitos.</summary>
    public static string Formatar(string? valor)
    {
        var cpf = Digitos.Somente(valor);
        return cpf.Length == 11 ? $"{cpf[..3]}.{cpf[3..6]}.{cpf[6..9]}-{cpf[9..]}" : valor ?? "";
    }

    /// <summary>Padrão dos órgãos públicos para publicar CPF (LGPD): "***.456.789-**".</summary>
    public static string Mascarar(string? valor)
    {
        var cpf = Digitos.Somente(valor);
        return cpf.Length == 11 ? $"***.{cpf[3..6]}.{cpf[6..9]}-**" : "";
    }

    public static string Gerar(Random? aleatorio = null)
    {
        var r = aleatorio ?? Random.Shared;
        string nove;
        do nove = Digitos.Aleatorios(r, 9); while (Digitos.Repetidos(nove));
        return nove + Verificadores(nove);
    }
}

/// <summary>
/// CNPJ numérico ou alfanumérico. Desde julho de 2026 a Receita Federal emite CNPJs com letras
/// nas 12 primeiras posições; cada caractere vale o código ASCII menos 48 ('0' = 0, 'A' = 17),
/// e os dois dígitos verificadores continuam numéricos, em módulo 11.
/// </summary>
public static class Cnpj
{
    public const string Tipo = "cnpj";
    private static readonly int[] Pesos1 = [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];
    private static readonly int[] Pesos2 = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe o CNPJ.");
        var cnpj = Digitos.Limpar(valor.ToUpperInvariant(), c => char.IsAsciiDigit(c) || char.IsAsciiLetterUpper(c));
        if (cnpj is null)
            return Resultado.Falha(Tipo, "O CNPJ só pode ter letras, números, pontos, barra e hífen.");
        if (cnpj.Length != 14)
            return Resultado.Falha(Tipo, $"O CNPJ tem 14 caracteres; foram informados {cnpj.Length}.");
        if (!char.IsAsciiDigit(cnpj[12]) || !char.IsAsciiDigit(cnpj[13]))
            return Resultado.Falha(Tipo, "Os dois últimos caracteres (dígitos verificadores) são sempre números.");
        if (Digitos.Repetidos(cnpj))
            return Resultado.Falha(Tipo, "CNPJ com todos os caracteres iguais não existe.");
        if (cnpj[12..] != Verificadores(cnpj[..12]))
            return Resultado.Falha(Tipo, "Dígitos verificadores não conferem.");

        var ordem = cnpj[8..12];
        return Resultado.Ok(Tipo, cnpj, Formatar(cnpj), new Dictionary<string, string>
        {
            ["Formato"] = cnpj[..12].All(char.IsAsciiDigit) ? "Numérico" : "Alfanumérico (a partir de 2026)",
            ["Raiz (empresa)"] = cnpj[..8],
            ["Estabelecimento"] = ordem == "0001" ? "Matriz" : $"Filial {ordem}",
        });
    }

    /// <summary>Calcula os dois dígitos verificadores dos 12 primeiros caracteres.</summary>
    public static string Verificadores(string doze)
    {
        var valores = doze.Select(c => c - '0').ToArray();
        var d1 = Digitos.Modulo11(valores, Pesos1);
        var d2 = Digitos.Modulo11([.. valores, d1], Pesos2);
        return $"{d1}{d2}";
    }

    /// <summary>"12ABC34501DE35" vira "12.ABC.345/01DE-35".</summary>
    public static string Formatar(string? valor)
    {
        var cnpj = Digitos.Limpar(valor?.ToUpperInvariant(), char.IsAsciiLetterOrDigit);
        return cnpj?.Length == 14 ? $"{cnpj[..2]}.{cnpj[2..5]}.{cnpj[5..8]}/{cnpj[8..12]}-{cnpj[12..]}" : valor ?? "";
    }

    /// <summary>Gera um CNPJ de matriz; com <paramref name="alfanumerico"/>, no formato novo com letras.</summary>
    public static string Gerar(Random? aleatorio = null, bool alfanumerico = false)
    {
        var r = aleatorio ?? Random.Shared;
        const string Alfabeto = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        string raiz;
        // Stryker disable once Logical : equivalente na prática; 8 caracteres sorteados iguais quase nunca acontecem.
        do raiz = alfanumerico
            ? string.Concat(Enumerable.Range(0, 8).Select(_ => Alfabeto[r.Next(Alfabeto.Length)]))
            : Digitos.Aleatorios(r, 8);
        while (Digitos.Repetidos(raiz) || (alfanumerico && raiz.All(char.IsAsciiDigit)));
        var doze = raiz + "0001";
        return doze + Verificadores(doze);
    }
}

/// <summary>PIS/PASEP/NIS/NIT: 11 dígitos, verificador em módulo 11 com pesos 3,2,9..2.</summary>
public static class Pis
{
    public const string Tipo = "pis";
    private static readonly int[] Pesos = [3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe o PIS/NIS.");
        var pis = Digitos.Limpar(valor, char.IsAsciiDigit);
        if (pis is null)
            return Resultado.Falha(Tipo, "O PIS só pode ter números, pontos e hífen.");
        if (pis.Length != 11)
            return Resultado.Falha(Tipo, $"O PIS tem 11 dígitos; foram informados {pis.Length}.");
        if (Digitos.Repetidos(pis))
            return Resultado.Falha(Tipo, "PIS com todos os dígitos iguais não existe.");
        if (pis[10] - '0' != Verificador(pis[..10]))
            return Resultado.Falha(Tipo, "Dígito verificador não confere.");
        return Resultado.Ok(Tipo, pis, Formatar(pis));
    }

    /// <summary>11 menos o resto; resultados 10 e 11 viram 0.</summary>
    public static int Verificador(string dez)
    {
        var soma = 0;
        for (var i = 0; i < 10; i++)
            soma += (dez[i] - '0') * Pesos[i];
        var dv = 11 - soma % 11;
        return dv >= 10 ? 0 : dv;
    }

    /// <summary>"12345678919" vira "123.45678.91-9".</summary>
    public static string Formatar(string? valor)
    {
        var pis = Digitos.Somente(valor);
        return pis.Length == 11 ? $"{pis[..3]}.{pis[3..8]}.{pis[8..10]}-{pis[10]}" : valor ?? "";
    }

    public static string Gerar(Random? aleatorio = null)
    {
        var r = aleatorio ?? Random.Shared;
        string dez;
        do dez = Digitos.Aleatorios(r, 10); while (Digitos.Repetidos(dez));
        return dez + Verificador(dez);
    }
}

/// <summary>RENAVAM: 11 dígitos; verificador = (soma dos 10 primeiros × pesos 3,2,9..2) × 10 mod 11, com 10 virando 0.</summary>
public static class Renavam
{
    public const string Tipo = "renavam";
    private static readonly int[] Pesos = [3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe o RENAVAM.");
        var renavam = Digitos.Limpar(valor, char.IsAsciiDigit);
        if (renavam is null)
            return Resultado.Falha(Tipo, "O RENAVAM só tem números.");
        // RENAVAMs antigos têm 9 dígitos; completam-se com zeros à esquerda.
        if (renavam.Length == 9)
            renavam = "00" + renavam;
        if (renavam.Length != 11)
            return Resultado.Falha(Tipo, $"O RENAVAM tem 11 dígitos; foram informados {renavam.Length}.");
        if (Digitos.Repetidos(renavam))
            return Resultado.Falha(Tipo, "RENAVAM com todos os dígitos iguais não existe.");
        if (renavam[10] - '0' != Verificador(renavam[..10]))
            return Resultado.Falha(Tipo, "Dígito verificador não confere.");
        return Resultado.Ok(Tipo, renavam, renavam);
    }

    public static int Verificador(string dez)
    {
        var soma = 0;
        for (var i = 0; i < 10; i++)
            soma += (dez[i] - '0') * Pesos[i];
        var dv = soma * 10 % 11;
        return dv == 10 ? 0 : dv;
    }

    public static string Gerar(Random? aleatorio = null)
    {
        var r = aleatorio ?? Random.Shared;
        string dez;
        do dez = Digitos.Aleatorios(r, 10); while (Digitos.Repetidos(dez));
        return dez + Verificador(dez);
    }
}
