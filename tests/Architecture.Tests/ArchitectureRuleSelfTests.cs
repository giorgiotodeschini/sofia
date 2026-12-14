using Architecture.Tests.Rules;
using Architecture.Tests.Support;
using Xunit;

namespace Architecture.Tests;

/// <summary>
/// Proves that the scanner and the rules detect violations, using synthetic sources. A rule that never fails
/// would otherwise pass silently.
/// </summary>
public sealed class ArchitectureRuleSelfTests
{
    private const string ShiftDomainPath = "src/Modules/ShiftManagement/Domain/Shifts/Shift.cs";
    private const string ShiftHandlerPath = "src/Modules/ShiftManagement/Features/PlanShift/PlanShiftHandler.cs";
    private const string ApplicationUserPath = "src/Modules/IdentityAndStaff/Domain/Accounts/ApplicationUser.cs";
    private const string EndpointPath = "src/Modules/IdentityAndStaff/Features/Sample/SampleEndpoint.cs";

    [Fact]
    public void ScannerIgnoresCommentsAndLiteralContents()
    {
        const string source = """
            // using Microsoft.EntityFrameworkCore;
            /* using Npgsql; */
            var text = "Mediator.Something";
            var verbatim = @"FluentValidation.Foo";
            """;

        var file = CSharpSourceFile.Parse(ShiftDomainPath, source);

        Assert.Empty(file.References);
    }

    [Fact]
    public void ScannerRecognizesGlobalUsingsAndAliases()
    {
        const string source = """
            global using Npgsql;
            using Alias = Microsoft.EntityFrameworkCore.DbContext;
            """;

        var file = CSharpSourceFile.Parse(ShiftDomainPath, source);

        Assert.Contains(file.References, reference => reference.Name == "Npgsql" && reference.Kind == ReferenceKind.GlobalUsing);
        Assert.Contains(file.References, reference => reference.Name == "Microsoft.EntityFrameworkCore.DbContext" && reference.Kind == ReferenceKind.Using);
    }

    [Theory]
    [InlineData(ShiftHandlerPath, "using IdentityAndStaff.Domain.Accounts;", true)]
    [InlineData(ShiftHandlerPath, "using IdentityAndStaff.Contracts;", false)]
    [InlineData("src/Sofia.Api/Program.cs", "using IdentityAndStaff;", false)]
    [InlineData("src/Sofia.Api/Program.cs", "using IdentityAndStaff.Features.RegisterOperator;", true)]
    public void ModuleBoundaryAllowsOnlyContractsAndTheHostRoot(string path, string line, bool expectViolation)
    {
        var violations = ModuleBoundaryRules.FindInternalModuleReferences([CSharpSourceFile.Parse(path, line)]);

        Assert.Equal(expectViolation, violations.Count > 0);
    }

    [Theory]
    [InlineData("using Microsoft.EntityFrameworkCore;", true)]
    [InlineData("using Mediator;", true)]
    [InlineData("using System.Text.Json;", true)]
    [InlineData("using System.Text.RegularExpressions;", false)]
    [InlineData("// Microsoft.EntityFrameworkCore is mentioned only in a comment", false)]
    public void DomainPurityFlagsFrameworkDependenciesOnly(string line, bool expectViolation)
    {
        var violations = DomainPurityRules.FindViolations([CSharpSourceFile.Parse(ShiftDomainPath, line)]);

        Assert.Equal(expectViolation, violations.Any(violation => violation.StartsWith(ShiftDomainPath, StringComparison.Ordinal)));
    }

    [Fact]
    public void DocumentedIdentityExceptionIsAcceptedOnlyForApplicationUser()
    {
        var accepted = DomainPurityRules.FindViolations(
            [CSharpSourceFile.Parse(ApplicationUserPath, "using Microsoft.AspNetCore.Identity;")]);
        var rejected = DomainPurityRules.FindViolations(
            [CSharpSourceFile.Parse(ShiftDomainPath, "using Microsoft.AspNetCore.Identity;")]);

        Assert.Empty(accepted);
        Assert.Contains(rejected, violation => violation.StartsWith(ShiftDomainPath, StringComparison.Ordinal));
    }

    [Fact]
    public void DocumentedExceptionIsReportedOnceTheDependencyIsGone()
    {
        // With no files at all, the Identity exception matches nothing and must be reported as stale.
        var violations = DomainPurityRules.FindViolations([]);

        Assert.Contains(violations, violation => violation.StartsWith("Documented exception is no longer needed", StringComparison.Ordinal));
    }

    [Fact]
    public void EndpointWithDbContextAndWithoutMediatorIsFlagged()
    {
        const string source = """
            using Microsoft.AspNetCore.Routing;
            namespace IdentityAndStaff.Features.Sample;

            internal sealed class SampleEndpoint(StaffDbContext db) : IEndpoint
            {
                public void MapEndpoint(IEndpointRouteBuilder endpoints) => db.Users.ToList();
            }
            """;
        var files = new[] { CSharpSourceFile.Parse(EndpointPath, source) };

        var bypass = SliceBypassRules.FindPersistenceAccess(files);
        var mediator = SliceBypassRules.FindEndpointsWithoutMediator(files);

        Assert.Contains(bypass, violation => violation.Contains("StaffDbContext", StringComparison.Ordinal));
        Assert.Single(mediator);
    }

    [Fact]
    public void EndpointThatDispatchesThroughMediatorIsAccepted()
    {
        const string source = """
            namespace IdentityAndStaff.Features.Sample;

            internal sealed class SampleEndpoint : IEndpoint
            {
                private static Task<IResult> RunAsync(IMediator mediator) => mediator.Send(new SampleCommand());
            }
            """;
        var files = new[] { CSharpSourceFile.Parse(EndpointPath, source) };

        Assert.Empty(SliceBypassRules.FindPersistenceAccess(files));
        Assert.Empty(SliceBypassRules.FindEndpointsWithoutMediator(files));
    }

    [Fact]
    public void ProductionScanCoversEveryModuleAndTheHost()
    {
        var paths = SourceRepository.AllSources.Select(file => file.RelativePath).ToList();

        Assert.Contains(paths, path => path.StartsWith("src/Modules/IdentityAndStaff/Domain/", StringComparison.Ordinal));
        Assert.Contains(paths, path => path.StartsWith("src/Sofia.Api/", StringComparison.Ordinal));
        Assert.Contains(paths, path => path.StartsWith("tests/Modules/IdentityAndStaff.Tests/", StringComparison.Ordinal));
        Assert.DoesNotContain(paths, path => SourceRepository.IsBuildOutput(path));
    }
}
