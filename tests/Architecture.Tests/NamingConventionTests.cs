using Architecture.Tests.Rules;
using Architecture.Tests.Support;
using Xunit;

namespace Architecture.Tests;

/// <summary>
/// Naming and structural conventions (AGENTS.md sections 2, 3, and 5) across vertical slices and DDD building blocks.
/// </summary>
public sealed class NamingConventionTests
{
    [Fact]
    public void NamespacesMirrorModuleFolders()
    {
        ArchitectureAssert.NoViolations(
            "Each module file's namespace must match its folder",
            NamingConventionRules.FindNamespaceFolderMismatches(SourceRepository.ProductionSources));
    }

    [Fact]
    public void FileNamesMatchTheirPrimaryType()
    {
        ArchitectureAssert.NoViolations(
            "Each module file must declare a type named after the file",
            NamingConventionRules.FindFileNameMismatches(SourceRepository.ProductionSources));
    }

    [Fact]
    public void SlicesDeclareCommandHandlerAndEndpoint()
    {
        ArchitectureAssert.NoViolations(
            "Each slice must declare <Slice>Command, <Slice>Handler, and <Slice>Endpoint",
            NamingConventionRules.FindMissingSliceMembers(SourceRepository.ProductionSources));
    }

    [Fact]
    public void SlicesDeclareAValidatorUnlessDocumented()
    {
        ArchitectureAssert.NoViolations(
            "Each slice must declare <Slice>Validator, or be listed as a documented exception",
            NamingConventionRules.FindSliceValidatorGaps(SourceRepository.ProductionSources));
    }

    [Fact]
    public void HandlersAreInternalSealedRequestHandlers()
    {
        ArchitectureAssert.NoViolations(
            "Handlers must be internal sealed classes implementing IRequestHandler",
            NamingConventionRules.FindHandlerViolations(SourceRepository.ProductionSources));
    }

    [Fact]
    public void EndpointsAreInternalSealedAndLiveInsideSlices()
    {
        ArchitectureAssert.NoViolations(
            "Endpoints must be internal sealed IEndpoint classes named '...Endpoint' inside a slice",
            NamingConventionRules.FindEndpointViolations(SourceRepository.ProductionSources));
    }

    [Fact]
    public void RequestsAreSealedRecordsReturningResponses()
    {
        ArchitectureAssert.NoViolations(
            "Requests must be sealed records named '...Command' or '...Query' that return a '...Response'",
            NamingConventionRules.FindRequestViolations(SourceRepository.ProductionSources));
    }

    [Fact]
    public void ValueObjectsAreRecords()
    {
        ArchitectureAssert.NoViolations(
            "Value objects must be records so they compare by value",
            NamingConventionRules.FindValueObjectViolations(SourceRepository.ProductionSources));
    }

    [Fact]
    public void DomainExceptionsDeriveFromExceptionTypes()
    {
        ArchitectureAssert.NoViolations(
            "Domain exceptions must be classes named '...Exception' deriving from an exception type",
            NamingConventionRules.FindDomainExceptionViolations(SourceRepository.ProductionSources));
    }

    [Fact]
    public void ContractsArePublicAndIdentifiersAreReadonlyRecordStructs()
    {
        ArchitectureAssert.NoViolations(
            "Contracts must be public, interfaces must start with 'I', and identifiers must be readonly record structs",
            NamingConventionRules.FindContractViolations(SourceRepository.ProductionSources));
    }

    [Fact]
    public void PersistenceConfigurationsImplementEntityTypeConfiguration()
    {
        ArchitectureAssert.NoViolations(
            "Persistence configurations must be named '...Configuration' and implement IEntityTypeConfiguration",
            NamingConventionRules.FindPersistenceConfigurationViolations(SourceRepository.ProductionSources));
    }
}
