using System.Text.RegularExpressions;

namespace Confere;

/// <summary>CEP: 8 dígitos, dentro das faixas dos Correios; a faixa indica a UF.</summary>
public static class Cep
{
    public const string Tipo = "cep";

    // Faixas pelos 5 primeiros dígitos (Correios).
    private static readonly (int De, int Ate, string Uf)[] Faixas =
    [
        (01000, 19999, "SP"), (20000, 28999, "RJ"), (29000, 29999, "ES"), (30000, 39999, "MG"),
        (40000, 48999, "BA"), (49000, 49999, "SE"), (50000, 56999, "PE"), (57000, 57999, "AL"),
        (58000, 58999, "PB"), (59000, 59999, "RN"), (60000, 63999, "CE"), (64000, 64999, "PI"),
        (65000, 65999, "MA"), (66000, 68899, "PA"), (68900, 68999, "AP"), (69000, 69299, "AM"),
        (69300, 69399, "RR"), (69400, 69899, "AM"), (69900, 69999, "AC"), (70000, 72799, "DF"),
        (72800, 72999, "GO"), (73000, 73699, "DF"), (73700, 76799, "GO"), (76800, 76999, "RO"),
        (77000, 77999, "TO"), (78000, 78899, "MT"), (79000, 79999, "MS"), (80000, 87999, "PR"),
        (88000, 89999, "SC"), (90000, 99999, "RS"),
    ];

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe o CEP.");
        var cep = Digitos.Limpar(valor, char.IsAsciiDigit);
        if (cep is null)
            return Resultado.Falha(Tipo, "O CEP só pode ter números e hífen.");
        if (cep.Length != 8)
            return Resultado.Falha(Tipo, $"O CEP tem 8 dígitos; foram informados {cep.Length}.");
        if (Uf(cep) is not { } uf)
            return Resultado.Falha(Tipo, "CEP fora das faixas usadas pelos Correios.");
        return Resultado.Ok(Tipo, cep, Formatar(cep), new Dictionary<string, string>
        {
            ["UF"] = uf,
            ["Região postal"] = cep[0] switch
            {
                '0' or '1' => "Grande São Paulo e interior de SP",
                '2' => "RJ e ES",
                '3' => "MG",
                '4' => "BA e SE",
                '5' => "PE, AL, PB e RN",
                '6' => "Norte e parte do Nordeste",
                '7' => "Centro-Oeste, TO e RO",
                '8' => "PR e SC",
                _ => "RS",
            },
        });
    }

    /// <summary>UF do CEP pela faixa dos Correios, ou null se estiver fora das faixas.</summary>
    public static string? Uf(string? valor)
    {
        var cep = Digitos.Somente(valor);
        if (cep.Length != 8)
            return null;
        var prefixo = int.Parse(cep[..5]);
        foreach (var (de, ate, uf) in Faixas)
            if (prefixo >= de && prefixo <= ate)
                return uf;
        return null;
    }

    public static string Formatar(string? valor)
    {
        var cep = Digitos.Somente(valor);
        return cep.Length == 8 ? $"{cep[..5]}-{cep[5..]}" : valor ?? "";
    }

    public static string Gerar(Random? aleatorio = null)
    {
        var r = aleatorio ?? Random.Shared;
        var (de, ate, _) = Faixas[r.Next(Faixas.Length)];
        // Stryker disable once Arithmetic : equivalente; qualquer prefixo dentro da faixa é um CEP válido.
        return $"{r.Next(de, ate + 1):00000}{r.Next(1000):000}";
    }
}

/// <summary>
/// Telefone brasileiro: DDD válido + 8 dígitos (fixo, começa com 2 a 5) ou 9 dígitos (celular,
/// começa com 9). Aceita +55, 0 de longa distância e qualquer pontuação.
/// </summary>
public static class Telefone
{
    public const string Tipo = "telefone";

    private static readonly Dictionary<int, string> Ddds = new()
    {
        [11] = "SP", [12] = "SP", [13] = "SP", [14] = "SP", [15] = "SP", [16] = "SP", [17] = "SP", [18] = "SP", [19] = "SP",
        [21] = "RJ", [22] = "RJ", [24] = "RJ", [27] = "ES", [28] = "ES",
        [31] = "MG", [32] = "MG", [33] = "MG", [34] = "MG", [35] = "MG", [37] = "MG", [38] = "MG",
        [41] = "PR", [42] = "PR", [43] = "PR", [44] = "PR", [45] = "PR", [46] = "PR",
        [47] = "SC", [48] = "SC", [49] = "SC", [51] = "RS", [53] = "RS", [54] = "RS", [55] = "RS",
        [61] = "DF", [62] = "GO", [63] = "TO", [64] = "GO", [65] = "MT", [66] = "MT", [67] = "MS", [68] = "AC", [69] = "RO",
        [71] = "BA", [73] = "BA", [74] = "BA", [75] = "BA", [77] = "BA", [79] = "SE",
        [81] = "PE", [82] = "AL", [83] = "PB", [84] = "RN", [85] = "CE", [86] = "PI", [87] = "PE", [88] = "CE", [89] = "PI",
        [91] = "PA", [92] = "AM", [93] = "PA", [94] = "PA", [95] = "RR", [96] = "AP", [97] = "AM", [98] = "MA", [99] = "MA",
    };

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static bool EhCelular(string? valor) => Validar(valor) is { Valido: true } r && r.Normalizado!.Length == 11;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe o telefone.");
        var texto = valor.Trim();
        var internacional = texto.StartsWith('+');
        var numero = Digitos.Limpar(internacional ? texto[1..] : texto, char.IsAsciiDigit, ".-/ ()");
        if (numero is null)
            return Resultado.Falha(Tipo, "O telefone só pode ter números, espaços, parênteses, hífen e +.");

        if (!internacional && numero.StartsWith('0'))
            numero = numero[1..]; // 0 de chamada de longa distância
        if (internacional || numero.Length is 12 or 13)
        {
            if (!numero.StartsWith("55"))
                return Resultado.Falha(Tipo, "Só telefones do Brasil (+55).");
            numero = numero[2..];
        }

        if (numero.Length is not (10 or 11))
            return Resultado.Falha(Tipo, "Informe DDD + número (10 ou 11 dígitos).");
        var ddd = int.Parse(numero[..2]);
        if (!Ddds.TryGetValue(ddd, out var uf))
            return Resultado.Falha(Tipo, $"DDD {ddd:00} não existe.");

        var assinante = numero[2..];
        if (assinante.Length == 9 && assinante[0] != '9')
            return Resultado.Falha(Tipo, "Celular com 9 dígitos começa com 9.");
        if (assinante.Length == 8 && assinante[0] is '6' or '7' or '8' or '9')
            return Resultado.Falha(Tipo, "Parece um celular sem o 9 na frente. Desde 2016 todo celular tem 9 dígitos.");
        if (assinante.Length == 8 && assinante[0] is '0' or '1')
            return Resultado.Falha(Tipo, "Telefone fixo começa com 2, 3, 4 ou 5.");

        var celular = assinante.Length == 9;
        return Resultado.Ok(Tipo, numero, Formatar(numero), new Dictionary<string, string>
        {
            ["Tipo"] = celular ? "Celular" : "Fixo",
            ["DDD"] = numero[..2],
            ["UF"] = uf,
            ["Internacional (E.164)"] = $"+55{numero}",
        });
    }

    /// <summary>"11987654321" vira "(11) 98765-4321"; "1134567890" vira "(11) 3456-7890".</summary>
    public static string Formatar(string? valor)
    {
        var n = Digitos.Somente(valor);
        return n.Length switch
        {
            11 => $"({n[..2]}) {n[2..7]}-{n[7..]}",
            10 => $"({n[..2]}) {n[2..6]}-{n[6..]}",
            _ => valor ?? "",
        };
    }

    public static string Gerar(Random? aleatorio = null) => Gerar(aleatorio, celular: true);

    public static string Gerar(Random? aleatorio, bool celular)
    {
        var r = aleatorio ?? Random.Shared;
        var ddd = Ddds.Keys.ElementAt(r.Next(Ddds.Count));
        return celular ? $"{ddd}9{Digitos.Aleatorios(r, 8)}" : $"{ddd}{r.Next(2, 6)}{Digitos.Aleatorios(r, 7)}";
    }
}

/// <summary>
/// E-mail com validação pragmática (a que os formulários precisam, não a RFC inteira) e sugestão
/// de correção para erros comuns de digitação em provedores conhecidos.
/// </summary>
public static partial class Email
{
    public const string Tipo = "email";

    private static readonly Dictionary<string, string> Correcoes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["gmial.com"] = "gmail.com", ["gmal.com"] = "gmail.com", ["gmai.com"] = "gmail.com", ["gnail.com"] = "gmail.com",
        ["gmail.con"] = "gmail.com", ["gmail.co"] = "gmail.com", ["gmail.com.br"] = "gmail.com", ["gamil.com"] = "gmail.com",
        ["hotmial.com"] = "hotmail.com", ["hotmal.com"] = "hotmail.com", ["hotmail.con"] = "hotmail.com", ["hotmai.com"] = "hotmail.com",
        ["outlok.com"] = "outlook.com", ["outlook.con"] = "outlook.com", ["yahoo.con"] = "yahoo.com", ["yaho.com.br"] = "yahoo.com.br",
        ["uol.con.br"] = "uol.com.br", ["bol.con.br"] = "bol.com.br", ["icloud.con"] = "icloud.com",
    };

    [GeneratedRegex(@"^[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+(\.[A-Za-z0-9!#$%&'*+/=?^_`{|}~-]+)*$")]
    private static partial Regex ParteLocal();

    [GeneratedRegex(@"^(?!-)[A-Za-z0-9-]{1,63}(?<!-)$")]
    private static partial Regex Rotulo();

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe o e-mail.");
        var email = valor.Trim();
        if (email.Length > 254)
            return Resultado.Falha(Tipo, "E-mail longo demais (máximo de 254 caracteres).");
        var arroba = email.LastIndexOf('@');
        if (arroba <= 0 || arroba == email.Length - 1 || email.IndexOf('@') != arroba)
            return Resultado.Falha(Tipo, "O e-mail precisa de um único @ entre o nome e o domínio.");

        var local = email[..arroba];
        var dominio = email[(arroba + 1)..].ToLowerInvariant();
        if (local.Length > 64)
            return Resultado.Falha(Tipo, "A parte antes do @ tem no máximo 64 caracteres.");
        if (!ParteLocal().IsMatch(local))
            return Resultado.Falha(Tipo, "Caracteres inválidos antes do @ (ou ponto no começo, no fim ou repetido).");

        var rotulos = dominio.Split('.');
        if (rotulos.Length < 2 || rotulos.Any(r => !Rotulo().IsMatch(r)))
            return Resultado.Falha(Tipo, "Domínio inválido (ex.: empresa.com.br).");
        if (rotulos[^1].Length < 2 || !rotulos[^1].All(char.IsAsciiLetter))
            return Resultado.Falha(Tipo, "A terminação do domínio precisa ter só letras (ex.: .com, .br).");

        var normalizado = $"{local}@{dominio}";
        var detalhes = new Dictionary<string, string> { ["Domínio"] = dominio };
        if (Correcoes.TryGetValue(dominio, out var certo))
            detalhes["Você quis dizer"] = $"{local}@{certo}";
        return Resultado.Ok(Tipo, normalizado, normalizado, detalhes);
    }

    /// <summary>Sugestão para domínios digitados errado ("gmial.com"), ou null.</summary>
    public static string? Sugestao(string? valor) =>
        Validar(valor).Detalhes.TryGetValue("Você quis dizer", out var s) ? s : null;

    public static string Gerar(Random? aleatorio = null)
    {
        var r = aleatorio ?? Random.Shared;
        // Stryker disable once String : dados fictícios de demonstração.
        string[] nomes = ["ana", "bruno", "carla", "diego", "elisa", "fabio"], dominios = ["exemplo.com.br", "teste.com", "empresa.dev"];
        return $"{nomes[r.Next(nomes.Length)]}.{r.Next(100, 1000)}@{dominios[r.Next(dominios.Length)]}";
    }
}

/// <summary>Placa de veículo: padrão antigo (ABC-1234) ou Mercosul (ABC1D23), com conversão entre eles.</summary>
public static partial class Placa
{
    public const string Tipo = "placa";

    [GeneratedRegex("^[A-Z]{3}[0-9]{4}$")]
    private static partial Regex Antiga();

    [GeneratedRegex("^[A-Z]{3}[0-9][A-Z][0-9]{2}$")]
    private static partial Regex Mercosul();

    public static bool EhValido(string? valor) => Validar(valor).Valido;

    public static Resultado Validar(string? valor)
    {
        if (string.IsNullOrWhiteSpace(valor))
            return Resultado.Falha(Tipo, "Informe a placa.");
        var placa = Digitos.Limpar(valor.ToUpperInvariant(), char.IsAsciiLetterOrDigit, "- ");
        if (placa is null || placa.Length != 7)
            return Resultado.Falha(Tipo, "A placa tem 7 caracteres: 3 letras e 4 números (ABC-1234) ou ABC1D23 (Mercosul).");
        if (Antiga().IsMatch(placa))
            return Resultado.Ok(Tipo, placa, $"{placa[..3]}-{placa[3..]}", new Dictionary<string, string>
            {
                ["Padrão"] = "Antigo (cinza)",
                ["Equivalente Mercosul"] = ParaMercosul(placa)!,
            });
        if (Mercosul().IsMatch(placa))
            return Resultado.Ok(Tipo, placa, placa, new Dictionary<string, string>
            {
                ["Padrão"] = "Mercosul",
                ["Equivalente antigo"] = $"{placa[..3]}-{placa[3]}{placa[4] - 'A'}{placa[5..]}",
            });
        return Resultado.Falha(Tipo, "Formato inválido: use ABC-1234 ou ABC1D23.");
    }

    /// <summary>Converte a placa antiga para Mercosul: o 2º número vira letra (0 = A ... 9 = J).</summary>
    public static string? ParaMercosul(string? valor)
    {
        var placa = Digitos.Limpar(valor?.ToUpperInvariant(), char.IsAsciiLetterOrDigit, "- ");
        if (placa is null || !Antiga().IsMatch(placa))
            return null;
        return $"{placa[..4]}{(char)('A' + (placa[4] - '0'))}{placa[5..]}";
    }

    public static string Gerar(Random? aleatorio = null)
    {
        var r = aleatorio ?? Random.Shared;
        char Letra() => (char)('A' + r.Next(26));
        return $"{Letra()}{Letra()}{Letra()}{r.Next(10)}{Letra()}{r.Next(10)}{r.Next(10)}";
    }
}
