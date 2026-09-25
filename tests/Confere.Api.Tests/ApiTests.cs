using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Confere.Api.Tests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
        builder.UseSetting("LimitePorMinuto", "10000");
}

public class ApiTests(ApiFactory fabrica) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _http = fabrica.CreateClient();

    private async Task<JsonElement> Json(string caminho) => await (await _http.GetAsync(caminho)).Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Lista_os_onze_tipos_com_exemplo_valido()
    {
        var tipos = await Json("/api/validadores");
        Assert.Equal(11, tipos.GetArrayLength());
        foreach (var t in tipos.EnumerateArray())
        {
            var r = await Json($"/api/validar/{t.GetProperty("id").GetString()}?valor={Uri.EscapeDataString(t.GetProperty("exemplo").GetString()!)}");
            Assert.True(r.GetProperty("valido").GetBoolean(), t.GetProperty("id").GetString());
        }
    }

    [Fact]
    public async Task Valida_e_devolve_detalhes()
    {
        var r = await Json("/api/validar/cnpj?valor=12ABC34501DE35");
        Assert.True(r.GetProperty("valido").GetBoolean());
        Assert.Equal("12.ABC.345/01DE-35", r.GetProperty("formatado").GetString());
        Assert.Equal("Alfanumérico (a partir de 2026)", r.GetProperty("detalhes").GetProperty("Formato").GetString());
    }

    [Fact]
    public async Task Invalido_traz_o_motivo()
    {
        var r = await Json("/api/validar/cpf?valor=111.111.111-11");
        Assert.False(r.GetProperty("valido").GetBoolean());
        Assert.Equal("CPF com todos os dígitos iguais não existe.", r.GetProperty("erro").GetString());
    }

    [Fact]
    public async Task Tipo_desconhecido_da_404_com_a_lista_de_tipos()
    {
        var resposta = await _http.GetAsync("/api/validar/rg?valor=1");
        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Contains("cpf, cnpj", (await resposta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/gerar/rg")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.PostAsJsonAsync("/api/validar/rg/lote", new { valores = new[] { "1" } })).StatusCode);
    }

    [Fact]
    public async Task Lote_conta_validos_invalidos_e_repetidos()
    {
        var resposta = await _http.PostAsJsonAsync("/api/validar/cpf/lote",
            new { valores = new[] { "529.982.247-25", "52998224725", "529.982.247-24", "111.111.111-11", "26714751362" } });
        var lote = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(5, lote.GetProperty("total").GetInt32());
        Assert.Equal(2, lote.GetProperty("validos").GetInt32());
        Assert.Equal(2, lote.GetProperty("invalidos").GetInt32());
        Assert.Equal(1, lote.GetProperty("duplicados").GetInt32());
        Assert.True(lote.GetProperty("itens")[1].GetProperty("duplicado").GetBoolean()); // mesmo CPF sem pontuação
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1001)]
    public async Task Lote_vazio_ou_grande_demais_da_400(int quantidade)
    {
        var resposta = await _http.PostAsJsonAsync("/api/validar/cpf/lote", new { valores = Enumerable.Repeat("1", quantidade) });
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Identifica_o_que_e()
    {
        var lista = await Json($"/api/identificar?valor={Uri.EscapeDataString("529.982.247-25")}");
        Assert.Equal(["cpf", "pix"], lista.EnumerateArray().Select(r => r.GetProperty("tipo").GetString()));
    }

    [Fact]
    public async Task Gera_de_1_a_50_valores_validos()
    {
        var g = await Json("/api/gerar/boleto?quantidade=500");
        Assert.Equal(50, g.GetProperty("valores").GetArrayLength());
        Assert.Contains("fictícios", g.GetProperty("aviso").GetString());
        Assert.Equal(1, (await Json("/api/gerar/cpf?quantidade=0")).GetProperty("valores").GetArrayLength());
    }

    [Fact]
    public async Task Cadastro_de_exemplo_usa_os_atributos()
    {
        var valido = await _http.PostAsJsonAsync("/api/exemplo/cliente",
            new { nome = "Ana", cpf = "529.982.247-25", cep = "01310-100", celular = "(11) 98765-4321", email = "ana@exemplo.com", pix = "+5511987654321" });
        Assert.Equal(HttpStatusCode.OK, valido.StatusCode);

        var invalido = await _http.PostAsJsonAsync("/api/exemplo/cliente", new { cpf = "123", cep = "00000-000", email = "ana@" });
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
        var erros = (await invalido.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal("Informe o nome.", erros.GetProperty("nome")[0].GetString());
        Assert.Equal("CPF: O CPF tem 11 dígitos; foram informados 3.", erros.GetProperty("cpf")[0].GetString());
        Assert.Equal("CEP: CEP fora das faixas usadas pelos Correios.", erros.GetProperty("cep")[0].GetString());
        Assert.StartsWith("E-mail:", erros.GetProperty("email")[0].GetString());
    }

    [Fact]
    public async Task Pagina_health_e_cabecalhos_de_seguranca()
    {
        var pagina = await _http.GetAsync("/");
        Assert.Equal(HttpStatusCode.OK, pagina.StatusCode);
        Assert.Equal("DENY", pagina.Headers.GetValues("X-Frame-Options").Single());
        Assert.Contains("default-src 'self'", pagina.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync("/health")).StatusCode);
    }
}

public sealed class ApiComLimiteFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder) =>
        builder.UseSetting("LimitePorMinuto", "3");
}

public class LimiteTests(ApiComLimiteFactory fabrica) : IClassFixture<ApiComLimiteFactory>
{
    [Fact]
    public async Task Excesso_de_chamadas_recebe_429()
    {
        var http = fabrica.CreateClient();
        var codigos = new List<HttpStatusCode>();
        for (var i = 0; i < 5; i++)
            codigos.Add((await http.GetAsync("/api/validar/cpf?valor=1")).StatusCode);
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.OK, HttpStatusCode.TooManyRequests, HttpStatusCode.TooManyRequests], codigos);
    }
}
