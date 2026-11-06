using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FarmeORT.BusinessLogic;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;
using FarmeORT.SkillImporters.Abstractions;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class SkillImporterIntegrationTests
{
    private const string Route = "/api/v1/skill-importers";
    private const string Description = "Posar con calma absoluta mientras todo explota";

    [TestMethod]
    [DataRow("GET", "", false)]
    [DataRow("POST", "/Fake/imports", false)]
    [DataRow("GET", "", true)]
    [DataRow("POST", "/Fake/imports", true)]
    public async Task SkillImporterEndpointsRequireAdministrator(string method, string path, bool asPlayer)
    {
        using var factory = new InMemoryApiFactory();
        using var client = CreateClient(factory);
        using var request = new HttpRequestMessage(new HttpMethod(method), Route + path);
        if (method == "POST")
        {
            request.Content = JsonContent.Create(new { arguments = new { path = "skills.json" } });
        }

        if (asPlayer)
        {
            request.Headers.TryAddWithoutValidation("Authorization", await LoginAsNewPlayer(client));
        }

        using var response = await client.SendAsync(request);

        Assert.AreEqual(asPlayer ? HttpStatusCode.Forbidden : HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task<string> LoginAsNewPlayer(HttpClient client)
    {
        using var registered = await client.PostAsJsonAsync("/api/v1/players", new
        {
            name = "Juan",
            lastName = "Perez",
            email = "juan@farmeort.com",
            nickname = "Juan123",
            password = TestCredentials.Password,
            birthDate = "2000-01-01",
        });

        return await Login(client, "juan@farmeort.com", TestCredentials.Password);
    }

    private static async Task<string> Login(HttpClient client, string email, string password)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/sessions", new { email, password });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();

        return body.GetProperty("token").GetString()!;
    }

    [TestMethod]
    public async Task AdministratorImportsPartiallyAndEachCreatedSkillIsActiveAndAudited()
    {
        using var factory = FactoryWithImporter(new FakeImporter(
            new ImportedSkill("AURA01", "Aura farming", Description, "Gestual", "3"),
            new ImportedSkill("BAD", "Aura farming", Description, "Gestual", "3"),
            new ImportedSkill("aura01", "Aura farming", Description, "Gestual", "3"),
            new ImportedSkill("AURA02", "Mewing", Description, "Meme", "9"),
            new ImportedSkill("AURA03", "Mewing", Description, "meme", "5")));
        using var client = await CreateAdministratorClient(factory);

        using var response = await client.PostAsJsonAsync($"{Route}/Fake/imports", new { arguments = new { path = "skills.json" } });

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(2, body.GetProperty("imported").GetInt32());
        var rejected = body.GetProperty("rejected").EnumerateArray().ToList();
        CollectionAssert.AreEqual(new[] { 2, 3, 4 }, rejected.Select(r => r.GetProperty("position").GetInt32()).ToList());
        Assert.AreEqual("BAD", rejected[0].GetProperty("code").GetString());
        StringAssert.Contains(rejected[0].GetProperty("reason").GetString(), "código");
        StringAssert.Contains(rejected[1].GetProperty("reason").GetString(), "Ya existe");
        StringAssert.Contains(rejected[2].GetProperty("reason").GetString(), "dificultad");

        using var skills = await client.GetAsync("/api/v1/skills?active=true");
        var codes = (await skills.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().Select(s => s.GetProperty("code").GetString()).ToList();
        CollectionAssert.AreEquivalent(new[] { "AURA01", "AURA03" }, codes);

        using var scope = factory.Services.CreateScope();
        var logs = scope.ServiceProvider.GetRequiredService<IAuditLogRepository>();
        Assert.AreEqual("Se importó la skill 'AURA01' con el importador 'Fake'.", logs.GetById(1)!.Description);
        Assert.AreEqual("Se importó la skill 'AURA03' con el importador 'Fake'.", logs.GetById(2)!.Description);
        Assert.IsNull(logs.GetById(3));
    }

    [TestMethod]
    public async Task GetListsTheImportersWithTheirParameterTypesAsText()
    {
        using var factory = FactoryWithImporter(new FakeImporter());
        using var client = await CreateAdministratorClient(factory);

        using var response = await client.GetAsync(Route);

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        var importer = (await response.Content.ReadFromJsonAsync<JsonElement>()).EnumerateArray().Single();
        Assert.AreEqual("Fake", importer.GetProperty("name").GetString());
        var parameter = importer.GetProperty("parameters").EnumerateArray().Single();
        Assert.AreEqual("path", parameter.GetProperty("name").GetString());
        Assert.AreEqual("Ruta del archivo", parameter.GetProperty("label").GetString());
        Assert.AreEqual("Text", parameter.GetProperty("type").GetString());
        Assert.IsTrue(parameter.GetProperty("required").GetBoolean());
    }

    [TestMethod]
    [DataRow("/Yaml/imports", "{\"arguments\":{\"path\":\"skills.yaml\"}}", HttpStatusCode.NotFound, "SkillImporterNotFound")]
    [DataRow("/Fake/imports", "{}", HttpStatusCode.BadRequest, "Validation")]
    [DataRow("/Fake/imports", "{\"arguments\":{\"path\":null}}", HttpStatusCode.BadRequest, "Validation")]
    [DataRow("/Fake/imports", "{\"arguments\":{\"path\":\"  \"}}", HttpStatusCode.BadRequest, "Validation")]
    [DataRow("/Fake/imports", "{\"arguments\":{\"path\":1}}", HttpStatusCode.BadRequest, "Validation")]
    [DataRow("/Fake/imports", "{\"arguments\":{\"path\":\"ilegible\"}}", HttpStatusCode.BadRequest, "SkillImportSourceUnreadable")]
    public async Task ImportRejectionsUseTheirStatusAndCode(string path, string body, HttpStatusCode status, string code)
    {
        using var factory = FactoryWithImporter(new FakeImporter());
        using var client = await CreateAdministratorClient(factory);

        using var response = await client.PostAsync(Route + path, new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.AreEqual(status, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.AreEqual(code, error.GetProperty("error").GetString());
    }

    private static WebApplicationFactory<Program> FactoryWithImporter(ISkillImporter importer) =>
        new InMemoryApiFactory().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<ISkillImporterProvider>();
            services.AddSingleton<ISkillImporterProvider>(new FakeProvider(importer));
        }));

    private static async Task<HttpClient> CreateAdministratorClient(WebApplicationFactory<Program> factory)
    {
        var client = CreateClient(factory);
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization",
            await Login(client, "admin@farmeort.local", "AdminPassword#123"));

        return client;
    }

    private sealed class FakeProvider(ISkillImporter importer) : ISkillImporterProvider
    {
        public IReadOnlyList<ISkillImporter> GetImporters() => [importer];
    }

    private sealed class FakeImporter(params ImportedSkill[] items) : ISkillImporter
    {
        public string Name => "Fake";

        public IReadOnlyList<ImporterParameter> Parameters { get; } =
            [new ImporterParameter("path", "Ruta del archivo", ImporterParameterType.Text, Required: true)];

        public IReadOnlyList<ImportedSkill> Import(IReadOnlyDictionary<string, string> arguments) =>
            arguments["path"] == "ilegible" ? throw new SkillImportSourceException("El archivo no existe.") : items;
    }
}
