using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CtxPrism.Tests;

public sealed class AccessPageTests
{
    [Theory]
    [InlineData(false, false, false, "email")]
    [InlineData(false, false, true, "code")]
    [InlineData(true, false, false, "nickname")]
    [InlineData(true, true, false, "factor")]
    public async Task Shows_only_fields_for_the_current_step(bool verified, bool registered, bool waiting, string field)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddRazorComponents();
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        http.Request.PathBase = "/base";
        http.Request.Scheme = "https";
        http.Request.Host = new HostString("localhost");
        http.Response.Body = new MemoryStream();
        await new RazorComponentResult<AccessPage>(new
        {
            Providers = new Dictionary<string, string> { ["github"] = "GitHub" },
            EmailEnabled = true, Open = true, Waiting = waiting, Verified = verified,
            Registered = registered, HasFactor = registered
        }).ExecuteAsync(http);

        http.Response.Body.Position = 0;
        var body = await new StreamReader(http.Response.Body).ReadToEndAsync();
        Assert.Contains("action=\"/base/cabinet/access\"", body);
        Assert.Contains("__RequestVerificationToken", body);
        Assert.Equal(!verified && !waiting, body.Contains("/base/cabinet/access/provider/github"));
        foreach (var name in new[] { "email", "nickname", "code", "factor" })
            Assert.Equal(field == name, body.Contains($"name=\"{name}\""));
    }
}
