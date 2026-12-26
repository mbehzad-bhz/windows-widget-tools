using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using WorldClock;
using Xunit;

public class UpdaterTests
{
    private const string Folder = "https://github.com/mbehzad-bhz/windows-widget-tools/releases/download/";
    private static readonly byte[] Setup = Encoding.UTF8.GetBytes("installer");
    private static readonly string SetupHash = Convert.ToHexString(SHA256.HashData(Setup)).ToLowerInvariant();

    private sealed class FakeGitHub(string? release, byte[]? file = null) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
        {
            if (request.RequestUri!.Host != "api.github.com")
                return Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent(file ?? Setup) });
            if (release == "offline")
                throw new HttpRequestException("offline");
            return Task.FromResult(release is null
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage { Content = new StringContent(release) });
        }
    }

    private static string Json(string tag, string? url = null, string? digest = null, string name = "WorldClockSetup.exe") =>
        $$"""{"tag_name":"{{tag}}","assets":[{"name":"{{name}}","browser_download_url":"{{url ?? Folder + tag + "/WorldClockSetup.exe"}}","digest":"{{digest ?? "sha256:" + SetupHash}}"}]}""";

    private static Updater Create(string? release, byte[]? file = null) =>
        new(new HttpClient(new FakeGitHub(release, file)), new Version(1, 1, 0, 0));

    [Theory]
    [InlineData("v1.1.1", "1.1.1")]
    [InlineData("v1.10.0", "1.10.0")]
    [InlineData("2.0", "2.0.0")]
    [InlineData("v1.1.0", null)]
    [InlineData("v1.0.9", null)]
    [InlineData("nightly", null)]
    public async Task Only_a_newer_version_is_an_update(string tag, string? expected) =>
        Assert.Equal(expected, (await Create(Json(tag)).FindAsync())?.Version.ToString());

    [Fact]
    public async Task Releases_without_a_trustworthy_installer_are_ignored()
    {
        Assert.Null(await Create(null).FindAsync());
        Assert.Null(await Create("""{"tag_name":"v9.0.0","assets":[]}""").FindAsync());
        Assert.Null(await Create(Json("v9.0.0", name: "other.exe")).FindAsync());
        Assert.Null(await Create(Json("v9.0.0", url: "https://example.com/WorldClockSetup.exe")).FindAsync());
        Assert.Null(await Create(Json("v9.0.0", digest: "")).FindAsync());
    }

    [Fact]
    public async Task Installer_runs_only_when_its_checksum_matches()
    {
        var ran = new List<string>();
        Task Run(string path)
        {
            ran.Add(File.ReadAllText(path));
            Directory.Delete(Path.GetDirectoryName(path)!, true);
            return Task.CompletedTask;
        }

        var good = new UpdateStatus(Create(Json("v1.2.0")), Run);
        await good.CheckAsync();
        await good.InstallAsync();
        Assert.Equal(["installer"], ran);

        var tampered = new UpdateStatus(Create(Json("v1.2.0"), Encoding.UTF8.GetBytes("tampered")), Run);
        await tampered.CheckAsync();
        await tampered.InstallAsync();
        Assert.Single(ran);
        Assert.True(tampered.CanInstall);
    }

    [Fact]
    public async Task Update_is_announced_once_and_nothing_is_shown_when_offline_or_current()
    {
        var updates = new UpdateStatus(Create(Json("v1.2.0")));
        Assert.Equal(new UpdateCheck(new Version(1, 2, 0), IsNew: true), await updates.CheckAsync());
        Assert.Equal(new UpdateCheck(new Version(1, 2, 0), IsNew: false), await updates.CheckAsync());
        Assert.Equal("Version 1.2.0 is available", updates.Message);

        var offline = new UpdateStatus(Create("offline"));
        Assert.Null(await offline.CheckAsync());
        Assert.Null(offline.Message);

        var current = new UpdateStatus(Create(Json("v1.1.0")));
        Assert.Equal(new UpdateCheck(null, IsNew: false), await current.CheckAsync());
        Assert.Null(current.Message);
    }
}
