public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyDeterminismLint(System.Text.StringBuilder keys)
    {
        FirstMatchDeterminismLint.Run();
        keys.Append(" determinism_lint=1");
    }
}
