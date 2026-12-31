using Xunit;

namespace CtxPrism.Tests;

public sealed class ProfilesPageTests
{
    [Theory]
    [InlineData("issuer")]
    [InlineData("SUBJECT")]
    [InlineData("nick")]
    [InlineData("client")]
    [InlineData("1234")]
    public void Matches_partial_case_insensitive_fields(string query)
    {
        var binding = new ClientProfile("ExampleIssuer", "ExampleSubject", Guid.Parse("12345678-1234-1234-1234-123456789abc"))
        {
            Nickname = "ExampleNickname"
        };

        Assert.True(ProfilesPage.Matches(binding, "ExampleClient", query));
    }

    [Fact]
    public void Matches_blank_query()
    {
        Assert.True(ProfilesPage.Matches(new ClientProfile("issuer", "subject", Guid.Empty), null, ""));
    }

    [Fact]
    public void Matches_with_null_client_and_nickname()
    {
        Assert.True(ProfilesPage.Matches(new ClientProfile("issuer", "subject", Guid.Empty), null, "subject"));
    }

    [Fact]
    public void Does_not_match_unrelated_query()
    {
        Assert.False(ProfilesPage.Matches(new ClientProfile("issuer", "subject", Guid.Empty), null, "missing"));
    }
}
