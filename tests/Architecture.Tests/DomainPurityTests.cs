using Architecture.Tests.Rules;
using Architecture.Tests.Support;
using Xunit;

namespace Architecture.Tests;

/// <summary>
/// Domain purity (AGENTS.md section 2). Domain types model the business and carry no persistence, web, mediation,
/// transport, or serialization concerns.
/// </summary>
public sealed class DomainPurityTests
{
    [Fact]
    public void DomainTypesDoNotDependOnFrameworkOrTransportConcerns()
    {
        var violations = DomainPurityRules.FindViolations(SourceRepository.ProductionSources);

        ArchitectureAssert.NoViolations("Domain code must stay free of infrastructure, web, mediation, and transport dependencies", violations);
    }
}
