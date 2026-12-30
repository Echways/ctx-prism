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
    [InlineData(CabinetAccess.Active, "Доступ активен", null)]
    [InlineData(CabinetAccess.Disabled, "Доступ отключён", 100)]
    [InlineData(CabinetAccess.Expired, "Срок доступа истёк", 100)]
    [InlineData(CabinetAccess.Exhausted, "Квота исчерпана", 5)]
    public async Task RendersOnlyClientFields(CabinetAccess access, string status, int? quota)
    {
        var builder = WebApplication.CreateBuilder();
        builder.Services.AddRazorComponents();
        await using var app = builder.Build();
        await using var scope = app.Services.CreateAsyncScope();
        var http = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        http.Request.Scheme = "https";
        http.Request.Host = new HostString("localhost");
        http.Request.PathBase = "/base";
        http.Response.Body = new MemoryStream();
        var profile = new CabinetProfile(Guid.NewGuid(), "<script>client</script>", access,
            null, 60, 2, quota, 3, false, 8, DateTimeOffset.UnixEpoch);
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
        Assert.Contains(status, WebUtility.HtmlDecode(body));
        Assert.Contains("01.01.1970 00:00 UTC", body);
    }
}
