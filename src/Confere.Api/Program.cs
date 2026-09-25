using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Threading.RateLimiting;
using Confere;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(o => o.SwaggerDoc("v1", new OpenApiInfo
{
    Title = "Confere API",
    Version = "v1",
    Description = "Validações brasileiras: CPF, CNPJ (inclusive alfanumérico), CEP, telefone, e-mail, chave PIX, boleto, cartão, placa, RENAVAM e PIS.",
}));
builder.Services.AddHealthChecks();

// API pública: 120 chamadas por minuto por IP, para ninguém usar como serviço de força bruta.
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("api", c => RateLimitPartition.GetFixedWindowLimiter(
        c.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = builder.Configuration.GetValue("LimitePorMinuto", 120), Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

app.UseExceptionHandler();
app.Use(async (contexto, proximo) =>
{
    var h = contexto.Response.Headers;
    h.XContentTypeOptions = "nosniff";
    h.XFrameOptions = "DENY";
    h["Referrer-Policy"] = "no-referrer";
    if (!contexto.Request.Path.StartsWithSegments("/swagger"))
        h.ContentSecurityPolicy = "default-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'none'";
    await proximo();
});
app.UseSwagger();
app.UseSwaggerUI(o => o.DocumentTitle = "Confere API");
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.MapHealthChecks("/health");

var api = app.MapGroup("/api").RequireRateLimiting("api");

api.MapGet("/validadores", () => Validadores.Todos.Select(v =>
        new Tipo(v.Tipo, v.Nome, v.Descricao, v.Validar(v.Gerar(new Random(2026))).Formatado!)))
    .WithSummary("Tipos disponíveis, com um exemplo fictício de cada");

api.MapGet("/validar/{tipo}", Results<Ok<Resultado>, NotFound<ProblemDetails>> (string tipo, string? valor) =>
        Validadores.Por(tipo) is { } v ? TypedResults.Ok(v.Validar(valor)) : TipoDesconhecido(tipo))
    .WithSummary("Valida um valor: diz se é válido, a forma formatada, detalhes e o motivo do erro");

api.MapPost("/validar/{tipo}/lote", Results<Ok<Lote>, NotFound<ProblemDetails>, ValidationProblem> (string tipo, EntradaLote entrada) =>
    {
        if (Validadores.Por(tipo) is not { } v)
            return TipoDesconhecido(tipo);
        if (entrada.Valores is not { Count: > 0 and <= 1000 })
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["valores"] = ["Envie de 1 a 1.000 valores."] });

        var vistos = new HashSet<string>();
        var itens = entrada.Valores.Select((valor, linha) =>
        {
            var r = v.Validar(valor);
            var duplicado = r.Valido && !vistos.Add(r.Normalizado!);
            return new ItemLote(linha + 1, valor, r, duplicado);
        }).ToList();
        return TypedResults.Ok(new Lote(itens.Count, itens.Count(i => i.Resultado.Valido && !i.Duplicado),
            itens.Count(i => !i.Resultado.Valido), itens.Count(i => i.Duplicado), itens));
    })
    .WithSummary("Confere uma lista inteira (ex.: coluna de planilha): válidos, inválidos e duplicados");

api.MapGet("/identificar", (string? valor) => Validadores.Identificar(valor))
    .WithSummary("Descobre o que um valor é (CPF? CNPJ? boleto?...)");

api.MapGet("/gerar/{tipo}", Results<Ok<Gerados>, NotFound<ProblemDetails>> (string tipo, int? quantidade) =>
    {
        if (Validadores.Por(tipo) is not { } v)
            return TipoDesconhecido(tipo);
        var valores = Enumerable.Range(0, Math.Clamp(quantidade ?? 1, 1, 50))
            .Select(_ => v.Validar(v.Gerar())).Select(r => new Gerado(r.Normalizado!, r.Formatado!)).ToList();
        return TypedResults.Ok(new Gerados("Dados fictícios, válidos só no cálculo. Use apenas em testes.", valores));
    })
    .WithSummary("Gera valores fictícios e válidos para testes (até 50)");

api.MapPost("/exemplo/cliente", Results<Ok<Cliente>, ValidationProblem> (Cliente cliente) =>
    {
        var erros = new List<ValidationResult>();
        if (Validator.TryValidateObject(cliente, new ValidationContext(cliente), erros, validateAllProperties: true))
            return TypedResults.Ok(cliente);
        return TypedResults.ValidationProblem(erros
            .GroupBy(e => e.MemberNames.FirstOrDefault() ?? "")
            .ToDictionary(g => char.ToLowerInvariant(g.Key[0]) + g.Key[1..], g => g.Select(e => e.ErrorMessage!).ToArray()));
    })
    .WithSummary("Exemplo de cadastro validado pelos atributos [Cpf], [Cep], [Telefone], [EmailBr] e [ChavePix]");

// Usado pelo atalho da Área de Trabalho: abre o navegador quando o servidor fica pronto.
if (app.Configuration.GetValue<bool>("AbrirNavegador"))
    app.Lifetime.ApplicationStarted.Register(() =>
        Process.Start(new ProcessStartInfo(app.Urls.FirstOrDefault() ?? "http://localhost:5220") { UseShellExecute = true }));

app.Run();

static NotFound<ProblemDetails> TipoDesconhecido(string tipo) => TypedResults.NotFound(new ProblemDetails
{
    Status = 404,
    Title = $"Tipo \"{tipo}\" desconhecido.",
    Detail = $"Use: {string.Join(", ", Validadores.Todos.Select(v => v.Tipo))}.",
});

public sealed record Tipo(string Id, string Nome, string Descricao, string Exemplo);

public sealed record EntradaLote(List<string?>? Valores);

public sealed record ItemLote(int Linha, string? Entrada, Resultado Resultado, bool Duplicado);

public sealed record Lote(int Total, int Validos, int Invalidos, int Duplicados, IReadOnlyList<ItemLote> Itens);

public sealed record Gerado(string Valor, string Formatado);

public sealed record Gerados(string Aviso, IReadOnlyList<Gerado> Valores);

/// <summary>Cadastro de exemplo: os atributos do Confere fazem a validação.</summary>
public sealed class Cliente
{
    [Required(ErrorMessage = "Informe o nome.")]
    public string? Nome { get; set; }

    [Required(ErrorMessage = "Informe o CPF."), Cpf, Display(Name = "CPF")]
    public string? Cpf { get; set; }

    [Cep, Display(Name = "CEP")]
    public string? Cep { get; set; }

    [Telefone]
    public string? Celular { get; set; }

    [EmailBr, Display(Name = "E-mail")]
    public string? Email { get; set; }

    [ChavePix, Display(Name = "Chave PIX")]
    public string? Pix { get; set; }
}

public partial class Program;
