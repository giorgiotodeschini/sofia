using Architecture.Tests.Rules;
using Architecture.Tests.Support;
using Xunit;

namespace Architecture.Tests;

/// <summary>
/// No application or slice bypass (AGENTS.md sections 2 and 3). Endpoints and the host reach data only through
/// Mediator, so every request runs the validation, authorization, and domain-invariant pipeline. Slices stay independent.
/// </summary>
public sealed class SliceBypassTests
{
    [Fact]
    public void EndpointsAndHostDoNotAccessPersistenceDirectly()
    {
        var violations = SliceBypassRules.FindPersistenceAccess(SourceRepository.ProductionSources);

        ArchitectureAssert.NoViolations("Endpoints and the host must not inject or query DbContext or Identity managers", violations);
    }

    [Fact]
    public void EndpointsDispatchEveryRequestThroughMediator()
    {
        var violations = SliceBypassRules.FindEndpointsWithoutMediator(SourceRepository.ProductionSources);

        ArchitectureAssert.NoViolations("Every endpoint must dispatch through IMediator or ISender", violations);
    }

    [Fact]
    public void SlicesDoNotReferenceEachOther()
    {
        var violations = SliceBypassRules.FindCrossSliceReferences(SourceRepository.ProductionSources);

        ArchitectureAssert.NoViolations("A feature slice must not reference another slice", violations);
    }

    [Fact]
    public void ScanFindsTheEndpointsItChecks()
    {
        // Guards against a vacuous pass: if endpoint discovery breaks, the rules above check nothing.
        var endpoints = SliceBypassRules.EndpointFiles(SourceRepository.ProductionSources);

        Assert.NotEmpty(endpoints);
    }
}
