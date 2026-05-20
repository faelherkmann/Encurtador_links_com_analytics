using LinkShortener.Application.Common;
using Xunit;

namespace LinkShortener.Tests;

public class Base62EncoderTests
{
    [Fact]
    public void Generate_DefaultLength_Returns6Chars()
    {
        var code = Base62Encoder.Generate();
        Assert.Equal(6, code.Length);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(20)]
    public void Generate_CustomLength_HonorsLength(int length)
    {
        var code = Base62Encoder.Generate(length);
        Assert.Equal(length, code.Length);
    }

    [Fact]
    public void Generate_OnlyContainsBase62Chars()
    {
        for (var i = 0; i < 50; i++)
        {
            var code = Base62Encoder.Generate(12);
            Assert.Matches("^[0-9A-Za-z]+$", code);
        }
    }

    [Fact]
    public void Generate_InvalidLength_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Base62Encoder.Generate(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => Base62Encoder.Generate(-1));
    }
}
