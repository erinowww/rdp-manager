using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace RdpManager.Tests;

// The release workflow refuses to publish when these disagree; the tests catch it before a tag is made.
public class VersionConsistencyTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "RdpManager.sln"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string ProjectVersion()
    {
        var csproj = XDocument.Load(Path.Combine(RepoRoot(), "src", "RdpManager", "RdpManager.csproj"));
        var version = csproj.Descendants("Version").Select(e => e.Value.Trim()).FirstOrDefault(v => v.Length > 0);
        Assert.False(string.IsNullOrEmpty(version));
        return version!;
    }

    [Fact]
    public void Project_version_is_three_part_semver()
    {
        Assert.Matches(@"^\d+\.\d+\.\d+$", ProjectVersion());
    }

    [Fact]
    public void Manifest_version_matches_project_version()
    {
        var manifest = XDocument.Load(Path.Combine(RepoRoot(), "src", "RdpManager", "app.manifest"));
        var identity = manifest.Descendants().First(e => e.Name.LocalName == "assemblyIdentity");
        Assert.Equal(ProjectVersion() + ".0", identity.Attribute("version")?.Value);
    }

    [Fact]
    public void Built_assembly_carries_the_project_version()
    {
        var assembly = typeof(RdpManager.Services.Loc).Assembly;
        var expected = Version.Parse(ProjectVersion() + ".0");
        Assert.Equal(expected, assembly.GetName().Version);
        Assert.Equal(ProjectVersion() + ".0", assembly.GetCustomAttribute<AssemblyFileVersionAttribute>()?.Version);
        var informational = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        Assert.StartsWith(ProjectVersion(), informational); // may carry a +commit suffix
    }

    [Fact]
    public void Changelog_has_a_section_for_the_project_version()
    {
        var changelog = File.ReadAllText(Path.Combine(RepoRoot(), "CHANGELOG.md"));
        Assert.Matches(new Regex($@"^## \[{Regex.Escape(ProjectVersion())}\]", RegexOptions.Multiline), changelog);
    }

    [Fact]
    public void Release_workflow_names_the_exe_after_the_version()
    {
        var workflow = File.ReadAllText(Path.Combine(RepoRoot(), ".github", "workflows", "release.yml"));
        Assert.Contains("RDPManager-$v-win-x64.exe", workflow);
        Assert.Contains("SHA256SUMS.txt", workflow);
    }
}
