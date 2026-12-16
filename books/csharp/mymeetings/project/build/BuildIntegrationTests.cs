using System;
using System.Linq;
using Nuke.Common;
using Nuke.Common.IO;
using Nuke.Common.Tools.Docker;
using Nuke.Common.Tools.DotNet;
using Utils;
using static Nuke.Common.Tools.DotNet.DotNetTasks;

public partial class Build
{
    static AbsolutePath WorkingDirectory => RootDirectory / ".nuke-working-directory";

    static AbsolutePath OutputDirectory => WorkingDirectory / "output";

    static AbsolutePath OutputDbUbMigratorBuildDirectory => OutputDirectory / "dbUpMigrator";

    static AbsolutePath DatabaseDirectory =>
        RootDirectory / "src" / "Database" / "CompanyName.MyMeetings.Database" / "Scripts";

    const string PostgresImage = "postgres:18.7";
    static readonly string PostgresPassword = Guid.NewGuid().ToString("N");

    static readonly string PostgresPort =
        Environment.GetEnvironmentVariable("MYMEETINGS_TEST_PG_PORT") ?? "5439";

    bool _postgresStarted;

    readonly string _postgresContainer = $"mymeetings-integration-{Guid.NewGuid():N}";

    Target PreparePostgres => _ => _
        .DependsOn(Clean)
        .Executes(() =>
        {
            Environment.SetEnvironmentVariable("POSTGRES_PASSWORD", PostgresPassword);
            DockerTasks.DockerRun(s => s
                .EnableRm()
                .SetName(_postgresContainer)
                .SetImage(PostgresImage)
                .SetEnv("POSTGRES_PASSWORD", "POSTGRES_USER=mymeetings", "POSTGRES_DB=mymeetings")
                .SetPublish($"127.0.0.1:{PostgresPort}:5432")
                .EnableDetach());

            _postgresStarted = true;
            SqlReadinessChecker.WaitForPostgres(MyMeetingsDatabaseConnectionString);
        });

    protected override void OnBuildFinished()
    {
        if (_postgresStarted)
        {
            using var process = System.Diagnostics.Process.Start(
                new System.Diagnostics.ProcessStartInfo("docker", $"stop {_postgresContainer}")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                });
            process?.WaitForExit();
        }

        base.OnBuildFinished();
    }

    Target CompileDbUpMigratorForIntegrationTests => _ => _
        .DependsOn(PreparePostgres)
        .Executes(() =>
        {
            var dbUpMigratorProject = Solution.GetAllProjects("DatabaseMigrator").First();
            DotNetBuild(s => s
                .SetProjectFile(dbUpMigratorProject)
                .SetConfiguration(Configuration)
                .SetOutputDirectory(OutputDbUbMigratorBuildDirectory)
            );
        });

    AbsolutePath DbUpMigratorPath => OutputDbUbMigratorBuildDirectory / "DatabaseMigrator.dll";

    static string MyMeetingsDatabaseConnectionString =>
        $"Host=127.0.0.1;Port={PostgresPort};Database=mymeetings;Username=mymeetings;Password={PostgresPassword};Timezone=UTC";

    Target RunDatabaseMigrations => _ => _
        .DependsOn(CompileDbUpMigratorForIntegrationTests)
        .Executes(() =>
        {
            var migrationsPath = DatabaseDirectory / "Migrations" / "PostgreSQL";
            Environment.SetEnvironmentVariable("MYMEETINGS_MIGRATIONS_CONNECTION", MyMeetingsDatabaseConnectionString);
            DotNet($"\"{DbUpMigratorPath}\" \"{migrationsPath}\"");

        });

    const string MeetingsModuleIntegrationTestsAssemblyName = "CompanyName.MyMeetings.Modules.Meetings.IntegrationTests";

    Target BuildMeetingsModuleIntegrationTests => _ => _
        .DependsOn(RunDatabaseMigrations)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(MeetingsModuleIntegrationTestsAssemblyName).First();

            DotNetBuild(s => s
                .SetProjectFile(integrationTest)
                .SetConfiguration(Configuration)
                .DisableNoRestore());
        });

    const string MyMeetingsDatabaseEnvName = "ASPNETCORE_MyMeetings_IntegrationTests_ConnectionString";

    Target RunMeetingsModuleIntegrationTests => _ => _
        .DependsOn(BuildMeetingsModuleIntegrationTests)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(MeetingsModuleIntegrationTestsAssemblyName).First();
            Environment.SetEnvironmentVariable(
                MyMeetingsDatabaseEnvName,
                MyMeetingsDatabaseConnectionString);

            DotNetTest(s => s
                .EnableNoBuild()
                .SetConfiguration(Configuration)
                .SetProjectFile(integrationTest));
        });

    const string AdministrationModuleIntegrationTestsAssemblyName = "CompanyName.MyMeetings.Modules.Administration.IntegrationTests";

    Target BuildAdministrationModuleIntegrationTests => _ => _
        .DependsOn(RunDatabaseMigrations)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(AdministrationModuleIntegrationTestsAssemblyName).First();

            DotNetBuild(s => s
                .SetProjectFile(integrationTest)
                .SetConfiguration(Configuration)
                .DisableNoRestore());
        });

    Target RunAdministrationModuleIntegrationTests => _ => _
        .DependsOn(BuildAdministrationModuleIntegrationTests)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(AdministrationModuleIntegrationTestsAssemblyName).First();
            Environment.SetEnvironmentVariable(
                MyMeetingsDatabaseEnvName,
                MyMeetingsDatabaseConnectionString);

            DotNetTest(s => s
                .EnableNoBuild()
                .SetConfiguration(Configuration)
                .SetProjectFile(integrationTest));
        });

    const string UserAccessModuleIntegrationTestsAssemblyName = "CompanyNames.MyMeetings.Modules.UserAccess.IntegrationTests";

    Target BuildUserAccessModuleIntegrationTests => _ => _
        .DependsOn(RunDatabaseMigrations)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(UserAccessModuleIntegrationTestsAssemblyName).First();

            DotNetBuild(s => s
                .SetProjectFile(integrationTest)
                .SetConfiguration(Configuration)
                .DisableNoRestore());
        });

    Target RunUserAccessModuleIntegrationTests => _ => _
        .DependsOn(BuildUserAccessModuleIntegrationTests)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(UserAccessModuleIntegrationTestsAssemblyName).First();
            Environment.SetEnvironmentVariable(
                MyMeetingsDatabaseEnvName,
                MyMeetingsDatabaseConnectionString);

            DotNetTest(s => s
                .EnableNoBuild()
                .SetConfiguration(Configuration)
                .SetProjectFile(integrationTest));
        });

    const string PaymentsModuleIntegrationTestsAssemblyName = "CompanyName.MyMeetings.Modules.Payments.IntegrationTests";

    Target BuildPaymentsModuleIntegrationTests => _ => _
        .DependsOn(RunDatabaseMigrations)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(PaymentsModuleIntegrationTestsAssemblyName).First();

            DotNetBuild(s => s
                .SetProjectFile(integrationTest)
                .SetConfiguration(Configuration)
                .DisableNoRestore());
        });

    Target RunPaymentsModuleIntegrationTests => _ => _
        .DependsOn(BuildPaymentsModuleIntegrationTests)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(PaymentsModuleIntegrationTestsAssemblyName).First();
            Environment.SetEnvironmentVariable(
                MyMeetingsDatabaseEnvName,
                MyMeetingsDatabaseConnectionString);

            DotNetTest(s => s
                .EnableNoBuild()
                .SetConfiguration(Configuration)
                .SetProjectFile(integrationTest));
        });

    const string SystemIntegrationTestsAssemblyName = "CompanyName.MyMeetings.IntegrationTests";

    Target BuildSystemIntegrationTests => _ => _
        .DependsOn(RunDatabaseMigrations)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(SystemIntegrationTestsAssemblyName).First();

            DotNetBuild(s => s
                .SetProjectFile(integrationTest)
                .SetConfiguration(Configuration)
                .DisableNoRestore());
        });

    Target RunSystemIntegrationTests => _ => _
        .DependsOn(BuildSystemIntegrationTests)
        .Executes(() =>
        {
            var integrationTest = Solution.GetAllProjects(SystemIntegrationTestsAssemblyName).First();
            Environment.SetEnvironmentVariable(
                MyMeetingsDatabaseEnvName,
                MyMeetingsDatabaseConnectionString);

            DotNetTest(s => s
                .EnableNoBuild()
                .SetConfiguration(Configuration)
                .SetProjectFile(integrationTest));
        });

    Target RunRegistrationsModuleIntegrationTests => _ => _
        .DependsOn(RunDatabaseMigrations)
        .Executes(() =>
        {
            var project = Solution.GetAllProjects("CompanyNames.MyMeetings.Modules.Registrations.IntegrationTests").First();
            Environment.SetEnvironmentVariable(MyMeetingsDatabaseEnvName, MyMeetingsDatabaseConnectionString);
            DotNetTest(s => s.SetConfiguration(Configuration).SetProjectFile(project));
        });

    Target RunAllIntegrationTests => _ => _
        .DependsOn(
            RunAdministrationModuleIntegrationTests,
            RunMeetingsModuleIntegrationTests,
            RunPaymentsModuleIntegrationTests,
            RunUserAccessModuleIntegrationTests,
            RunSystemIntegrationTests,
            RunRegistrationsModuleIntegrationTests)
        .Executes(() =>
        {

        });
}