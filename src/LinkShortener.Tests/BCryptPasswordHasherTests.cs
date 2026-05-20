using LinkShortener.Infrastructure.Auth;
using Xunit;

namespace LinkShortener.Tests;

public class BCryptPasswordHasherTests
{
    private readonly BCryptPasswordHasher _hasher = new();

    [Fact]
    public void Hash_ReturnsNonEmptyStringDifferentFromInput()
    {
        var hash = _hasher.Hash("S3nh@F0rte!");
        Assert.NotEmpty(hash);
        Assert.NotEqual("S3nh@F0rte!", hash);
    }

    [Fact]
    public void Hash_SamePasswordTwice_ReturnsDifferentHashes()
    {
        var h1 = _hasher.Hash("samePassword");
        var h2 = _hasher.Hash("samePassword");
        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("correct");
        Assert.True(_hasher.Verify("correct", hash));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("correct");
        Assert.False(_hasher.Verify("wrong", hash));
    }
}
