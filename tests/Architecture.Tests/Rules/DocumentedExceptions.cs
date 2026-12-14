namespace Architecture.Tests.Rules;

// Every documented exception carries a reason and must keep matching real code. A rule reports an entry as
// stale once the code it excuses is gone, so exceptions cannot silently outlive their justification.

/// <summary>A namespace that one file may depend on, despite a purity rule.</summary>
internal sealed record DocumentedException(string File, string Namespace, string Reason);

/// <summary>A token that endpoint or host code may use directly, bypassing the handler pipeline.</summary>
internal sealed record BypassException(string File, string Token, string Reason);

/// <summary>A slice exempt from one structural requirement.</summary>
internal sealed record SliceException(string Module, string Slice, string Reason);
