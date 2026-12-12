using FluentAssertions;
using MesApi.Services;

namespace MesApi.UnitTests;

public class PasswordHasherTests
{
    private readonly PasswordHasherService _hasher = new();

    [Fact]
    public void Hash_UsesIdentityV3Format()
    {
        var hash = _hasher.Hash("Admin@12345");
        hash[..6].Should().Be("AQAAAA");
    }

    [Fact]
    public void Hash_IsSalted_SoSameInputGivesDifferentOutput()
    {
        var a = _hasher.Hash("same-password");
        var b = _hasher.Hash("same-password");
        a.Should().NotBe(b);
    }

    [Fact]
    public void Verify_ReturnsFalseForWrongPassword()
    {
        var hash = _hasher.Hash("Admin@12345");
        _hasher.Verify(hash, "wrong").Should().BeFalse();
    }
}