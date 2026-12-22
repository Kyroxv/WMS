using WMS.Core.Entities;
using WMS.Core.Enums;
using WMS.Core.Services;

namespace WMS.Core.Tests;

public sealed class RdpFileBuilderTests
{
    private readonly RdpFileBuilder _builder = new();

    [Fact]
    public void Build_StandardProfile_ProducesExpectedRdpContentWithoutPassword()
    {
        var profile = new RdpProfile
        {
            Name = "Escritório",
            Host = "10.0.0.15",
            Port = 3390,
            Username = "joao",
            Domain = "EMPRESA",
            UseFullScreen = false,
            DesktopWidth = 1920,
            DesktopHeight = 1080,
            UseAllMonitors = false,
            ColorDepth = RdpColorDepth.HighestQuality32,
            RedirectClipboard = true,
            RedirectDrives = true,
            RedirectPrinters = false,
            AudioMode = RdpAudioRedirectionMode.PlayOnLocalComputer,
            EnableCredSsp = true,
            AuthenticationLevel = RdpAuthenticationLevel.WarnMe
        };

        var content = _builder.Build(profile);

        Assert.Contains("full address:s:10.0.0.15:3390\r\n", content);
        Assert.Contains("server port:i:3390\r\n", content);
        Assert.Contains("username:s:EMPRESA\\joao\r\n", content);
        Assert.Contains("screen mode id:i:1\r\n", content);
        Assert.Contains("desktopwidth:i:1920\r\n", content);
        Assert.Contains("desktopheight:i:1080\r\n", content);
        Assert.Contains("drivestoredirect:s:*\r\n", content);
        Assert.Contains("enablecredsspsupport:i:1\r\n", content);
        Assert.Contains("prompt for credentials:i:1\r\n", content);
        Assert.DoesNotContain("password 51", content, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_RoundTripFromBuild_PreservesProfileSettings()
    {
        var original = new RdpProfile
        {
            Name = "Servidor Lab",
            Host = "lab.local",
            Port = 3389,
            Username = "operador",
            UseFullScreen = true,
            UseAllMonitors = true,
            ColorDepth = RdpColorDepth.TrueColor24,
            RedirectClipboard = false,
            RedirectDrives = false,
            RedirectPrinters = true,
            AudioMode = RdpAudioRedirectionMode.DoNotPlay,
            EnableCredSsp = true,
            AuthenticationLevel = RdpAuthenticationLevel.DoNotConnect
        };

        var rdpText = _builder.Build(original);
        var parsed = _builder.Parse(rdpText, "Servidor Lab");

        Assert.Equal("lab.local", parsed.Host);
        Assert.Equal(3389, parsed.Port);
        Assert.Equal("operador", parsed.Username);
        Assert.True(parsed.UseFullScreen);
        Assert.True(parsed.UseAllMonitors);
        Assert.Equal(RdpColorDepth.TrueColor24, parsed.ColorDepth);
        Assert.False(parsed.RedirectClipboard);
        Assert.False(parsed.RedirectDrives);
        Assert.True(parsed.RedirectPrinters);
        Assert.Equal(RdpAudioRedirectionMode.DoNotPlay, parsed.AudioMode);
        Assert.True(parsed.EnableCredSsp);
        Assert.Equal(RdpAuthenticationLevel.DoNotConnect, parsed.AuthenticationLevel);
    }

    [Fact]
    public void Build_InvalidProfile_ThrowsInvalidOperationException()
    {
        var invalid = new RdpProfile { Name = "", Host = "" };

        Assert.Throws<InvalidOperationException>(() => _builder.Build(invalid));
    }
}
