using System.Net;
using CtxUi.Extensions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CtxPrism.Tests;

public sealed class CabinetPageTests
{
    [Theory]
    [InlineData(CabinetAccess.Active, "Доступ активен", null, 3, null)]
    [InlineData(CabinetAccess.Active, "Доступ активен", 5, 3, 2)]
    [InlineData(CabinetAccess.Disabled, "Доступ отключён", 100, 8, 92)]
    [InlineData(CabinetAccess.Expired, "Срок доступа истёк", 100, 8, 92)]
    [InlineData(CabinetAccess.Exhausted, "Квота исчерпана", 5, 7, 0)]
    public async Task RendersOnlyClientFields(CabinetAccess access, string status, int? quota, long used, int? remaining)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddRazorComponents();
        builder.Services.AddSingleton(new CabinetLinks("https://example.org/setup", "javascript:alert(1)", null));
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        http.Request.Scheme = "https";
        http.Request.Host = new HostString("localhost");
        http.Request.PathBase = "/base";
        http.Response.Body = new MemoryStream();
        var profile = new CabinetProfile(Guid.NewGuid(), "<script>client</script>", access,
            null, null, 2, quota, 3, false, used, DateTimeOffset.UnixEpoch);
        var cabinet = new CabinetContext(new("private-issuer", "private-subject"), profile);
        await new RazorComponentResult<CabinetPage>(new { Cabinet = cabinet }).ExecuteAsync(http);

        http.Response.Body.Position = 0;
        var body = await new StreamReader(http.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("<script>", body);
        Assert.DoesNotContain("private-", body);
        Assert.DoesNotContain(profile.Id.ToString(), body);
        Assert.Contains("/base/cabinet/logout?confirm=true", body);
        Assert.Contains("__RequestVerificationToken", body);
        Assert.Equal(quota.HasValue, body.Contains("<progress"));
        var rendered = WebUtility.HtmlDecode(body);
        Assert.Contains($"v{PrismUpdates.CurrentVersion}", rendered);
        Assert.Contains(status, rendered);
        if (remaining.HasValue)
            Assert.Contains($"Осталось запросов — <output>{remaining}</output>", rendered);
        else
            Assert.DoesNotContain("Осталось запросов", rendered);
        Assert.Contains("Без лимита", rendered);
        Assert.Contains("/base/cabinet/extensions/ctx-prism/", body);
        Assert.Contains("/base/cabinet/activity", body);
        Assert.Contains("/base/cabinet/extensions/ctx-prism/activity.js", body);
        Assert.Contains("https://example.org/setup", body);
        Assert.DoesNotContain("javascript:", body);
        Assert.DoesNotContain("Продлить доступ</a>", rendered);
        if (access == CabinetAccess.Exhausted)
            Assert.Contains("изменить лимит", rendered);
        Assert.Contains("01.01.1970 00:00 UTC", body);
    }
}
