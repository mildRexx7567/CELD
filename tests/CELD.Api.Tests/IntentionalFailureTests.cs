namespace CELD.Api.Tests;

public sealed class IntentionalFailureTests
{
    [Fact]
    public void CI_MustDetectFailingTests()
    {
        Assert.True(false,
            "Intentional failure for CI demonstration.");
    }
}
