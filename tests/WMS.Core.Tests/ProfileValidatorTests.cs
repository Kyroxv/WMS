using WMS.Core.Entities;
using WMS.Core.Services;

namespace WMS.Core.Tests;

public sealed class ProfileValidatorTests
{
    private readonly ProfileValidator _validator = new();

    [Fact]
    public void Validate_ValidProfile_ReturnsSuccess()
    {
        var profile = new RdpProfile
        {
            Name = "Servidor Produção",
            Host = "192.168.10.25",
            Port = 3389,
            Username = "admin",
            Domain = "CORP"
        };

        var result = _validator.Validate(profile);

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
    }

    [Theory]
    [InlineData("", "192.168.1.1", 3389)]
    [InlineData("Servidor", "", 3389)]
    [InlineData("Servidor", "192.168.1.1", 0)]
    [InlineData("Servidor", "192.168.1.1", 70000)]
    [InlineData("Servidor", "host com espacos", 3389)]
    [InlineData("Servidor", "192.168.1.1\r\nredirectdrives:i:1", 3389)]
    public void Validate_InvalidProfile_ReturnsFailure(string name, string host, int port)
    {
        var profile = new RdpProfile
        {
            Name = name,
            Host = host,
            Port = port
        };

        var result = _validator.Validate(profile);

        Assert.False(result.IsValid);
        Assert.NotEmpty(result.Errors);
    }

    [Fact]
    public void Validate_WindowedWithInvalidResolution_ReturnsFailure()
    {
        var profile = new RdpProfile
        {
            Name = "Janela",
            Host = "pc-escritorio",
            UseFullScreen = false,
            DesktopWidth = 300,
            DesktopHeight = 200
        };

        var result = _validator.Validate(profile);

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
    }
}
