using Xunit;

namespace SnipKeep.Tests
{
    public class PinTests
    {
        [Fact]
        public void VerifiesTheRightPinOnly()
        {
            var stored = Pin.Hash("4821");
            Assert.True(Pin.Verify("4821", stored));
            Assert.False(Pin.Verify("4822", stored));
            Assert.False(Pin.Verify("", stored));
            Assert.False(Pin.Verify("4821", "junk"));
        }

        [Fact]
        public void SamePinGivesDifferentHashes()
        {
            Assert.NotEqual(Pin.Hash("1234"), Pin.Hash("1234"));
        }

        [Theory]
        [InlineData("1234", true)]
        [InlineData("123", false)]
        [InlineData("12ab", false)]
        [InlineData("1234567890123", false)]
        public void ChecksPinFormat(string pin, bool valid)
        {
            Assert.Equal(valid, Pin.IsValidFormat(pin));
        }
    }
}
