using Xunit;

namespace CtxPrism.Tests;

public sealed class ClientPickerTests
{
    [Theory]
    [InlineData("Northwind", "wind")]
    [InlineData("Москва", "КВА")]
    public void Matches_partial_name(string name, string query)
    {
        Assert.True(ClientPicker.Matches(name, Guid.NewGuid(), query));
    }

    [Fact]
    public void Matches_trims_query()
    {
        Assert.True(ClientPicker.Matches("Northwind", Guid.NewGuid(), "  wind  "));
    }

    [Fact]
    public void Matches_empty_query()
    {
        Assert.True(ClientPicker.Matches("Northwind", Guid.NewGuid(), ""));
    }

    [Fact]
    public void Matches_uuid_substring_case_insensitively()
    {
        var id = Guid.Parse("abcdef01-2345-6789-abcd-ef0123456789");

        Assert.True(ClientPicker.Matches("Northwind", id, "ABCDEF01"));
    }

    [Fact]
    public void Does_not_match()
    {
        Assert.False(ClientPicker.Matches("Northwind", Guid.NewGuid(), "missing"));
    }
}
