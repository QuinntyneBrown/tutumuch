// Architecture Test
// Traces to: L2-084, L2-085, L2-086, L2-087, L2-095
// Description: The deploy workflow, compose stack and Caddyfile deploy pushes to main, migrate before
// the restart, keep secrets scoped, fit a small VM, never cache index.html and serve the
// full application on the uat host from the same image, and pass the launch phase (default 1) to api and worker.

using System.Text.RegularExpressions;

namespace TuTuMuch.Api.Tests;

public sealed partial class DeploymentPipelineTests
{
    private static readonly string Root = FindRepositoryRoot();
    private static readonly string Workflow = Read(".github/workflows/deploy.yml");
    private static readonly string Compose = Read("deploy/docker-compose.yml");
    private static readonly string Caddyfile = Read("deploy/web/Caddyfile");
    private static readonly string WebDockerfile = Read("deploy/web/Dockerfile");

    [Fact]
    public void Deploy_runs_directly_on_push_to_main()
    {
        Assert.Matches(@"\n  push:\s*\n\s+branches: \[main\]", Workflow);
        Assert.DoesNotContain("workflow_run", Workflow);
        Assert.DoesNotContain("pull_request", Workflow);
        Assert.False(File.Exists(Path.Combine(Root, ".github/workflows/ci.yml")));
    }

    [Fact]
    public void Deploy_can_be_run_by_hand_for_any_sha_as_a_rollback()
    {
        Assert.Contains("workflow_dispatch:", Workflow);
        Assert.Matches(@"inputs:\s*\n\s+ref:", Workflow);
        Assert.Contains("inputs.ref || github.sha", Workflow);
        Assert.Contains("ref: ${{ inputs.ref || github.sha }}", Workflow);
        Assert.Contains("IMAGE_TAG=${{ steps.source.outputs.commit }}", Workflow);
    }

    [Fact]
    public void Deploys_never_overlap()
    {
        Assert.Matches(@"concurrency:\s*\n\s+group: deploy-production\s*\n\s+cancel-in-progress: false", Workflow);
    }

    [Fact]
    public void Migrations_run_before_the_restart_and_a_failure_stops_it()
    {
        var script = Workflow[Workflow.IndexOf("bash -s <<'REMOTE'", StringComparison.Ordinal)..];
        var strict = script.IndexOf("set -euo pipefail", StringComparison.Ordinal);
        var migrate = script.IndexOf("docker compose run --rm -T migrator < /dev/null", StringComparison.Ordinal);
        var restart = script.IndexOf("docker compose up -d", StringComparison.Ordinal);

        Assert.True(strict >= 0 && migrate > strict && restart > migrate, "Expected set -euo pipefail, then the migrator, then up -d.");
    }

    [Fact]
    public void Deploy_skips_verification_and_smoke_tests()
    {
        Assert.DoesNotContain("npm run verify", Workflow);
        Assert.DoesNotContain("curl ", Workflow);
        Assert.DoesNotContain("Check deploy SHA", Workflow);
    }

    [Fact]
    public void Only_the_build_job_may_write_packages_and_deploy_uses_the_production_environment()
    {
        Assert.Single(PackagesWrite().Matches(Workflow));
        var build = Job("build");
        var deploy = Job("deploy");

        Assert.Contains("packages: write", build);
        Assert.Contains("environment: production", deploy);
        Assert.DoesNotContain("packages: write", deploy);
        Assert.Matches(@"^permissions: \{\}", Workflow.Split('\n').First(line => line.StartsWith("permissions:", StringComparison.Ordinal)));
    }

    [Fact]
    public void Secrets_are_never_echoed_and_the_key_is_private()
    {
        Assert.DoesNotMatch(@"echo[^\n]*secrets\.", Workflow);
        Assert.Contains("umask 077", Workflow);
        Assert.Contains("--password-stdin", Workflow);
    }

    [Theory]
    [InlineData("web", "128m")]
    [InlineData("api", "512m")]
    [InlineData("worker", "384m")]
    [InlineData("migrator", "384m")]
    public void Each_service_fits_a_small_vm_with_rotated_logs(string service, string memory)
    {
        var block = Service(service);

        Assert.Contains($"mem_limit: {memory}", block);
        Assert.Contains("logging: *logging", block);
        Assert.DoesNotContain("replicas", block);
    }

    [Fact]
    public void Logs_rotate_through_json_file()
    {
        Assert.Matches(@"x-logging: &logging\s*\n\s+driver: json-file\s*\n\s+options:\s*\n\s+max-size: ""10m""\s*\n\s+max-file: ""3""", Compose);
    }

    [Fact]
    public void Index_html_and_spa_routes_are_not_cached_but_hashed_assets_are()
    {
        Assert.Contains("@entry not path *.js *.css", Caddyfile);
        Assert.Contains("header @entry Cache-Control \"no-cache\"", Caddyfile);
    }

    [Fact]
    public void The_full_application_is_served_on_the_uat_host_from_the_same_image()
    {
        Assert.Contains("@uat host {$UAT_HOST:uat.tutumuch.kids}", Caddyfile);
        Assert.Matches(@"handle @uat \{\s*\n\s+import spa /srv/app", Caddyfile);
        Assert.Matches(@"handle \{\s*\n\s+import spa /srv/marketing", Caddyfile);
        Assert.Contains("COPY --from=build /src/dist/marketing/browser /srv/marketing", WebDockerfile);
        Assert.Contains("COPY --from=build /src/dist/app/browser /srv/app", WebDockerfile);
    }

    [Fact]
    public void The_deploy_sets_every_site_host()
    {
        Assert.Contains("printf 'SITE_ADDRESS=%s, www.%s, uat.%s\\n'", Workflow);
    }

    [Theory]
    [InlineData("api")]
    [InlineData("worker")]
    public void The_launch_phase_comes_from_the_environment_and_defaults_to_1(string service)
    {
        Assert.Contains("Launch__Phase: ${Launch__Phase:-1}", Service(service));
    }

    [Fact]
    public void The_operator_guide_says_how_to_change_the_launch_phase()
    {
        var guide = Read("docs/deployment.md");

        Assert.Contains("## Changing the launch phase", guide);
        Assert.Contains("Launch__Phase=", guide);
        Assert.Contains("docker compose up -d api worker", guide);
    }

    private static string Job(string name)
    {
        var start = Workflow.IndexOf($"\n  {name}:\n", StringComparison.Ordinal);
        Assert.True(start >= 0, $"Job {name} not found.");
        var next = TopLevelKey().Match(Workflow, start + 1);
        return Workflow[start..(next.Success ? next.Index : Workflow.Length)];
    }

    private static string Service(string name)
    {
        var start = Compose.IndexOf($"\n  {name}:\n", StringComparison.Ordinal);
        Assert.True(start >= 0, $"Service {name} not found.");
        var next = TopLevelKey().Match(Compose, start + 1);
        return Compose[start..(next.Success ? next.Index : Compose.Length)];
    }

    private static string Read(string path) => File.ReadAllText(Path.Combine(Root, path)).ReplaceLineEndings("\n");

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Repository root (AGENTS.md) not found.");
    }

    [GeneratedRegex(@"\n  [a-z-]+:\n|\n[a-z]")]
    private static partial Regex TopLevelKey();

    [GeneratedRegex("packages: write")]
    private static partial Regex PackagesWrite();
}
