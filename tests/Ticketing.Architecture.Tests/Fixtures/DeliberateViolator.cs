namespace Ticketing.Architecture.Tests.Fixtures;

/// <summary>
/// Intentionally references System.Net.Http so the self-test can prove the rule engine detects dependencies.
/// Not production code; never copy this pattern.
/// </summary>
public static class DeliberateViolator
{
    public static Type Reference() => typeof(HttpClient);
}
