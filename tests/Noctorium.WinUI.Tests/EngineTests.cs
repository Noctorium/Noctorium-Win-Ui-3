using Noctorium.WinUI;
using Xunit;

public class EngineTests
{
    [Fact]
    public void ThePageIsTheOneNoctoriumHandsOver() =>
        Assert.Equal("http://127.0.0.1:7320/?key=abc", Engine.Address("http://127.0.0.1:7320/?key=abc"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nonsense")]
    [InlineData("http://192.168.1.4:7320/?key=abc")]
    [InlineData("https://example.com/")]
    [InlineData("http://user@127.0.0.1:7320/")]
    public void OpenedAnyOtherWayItSaysWhereToOpenItFrom(string? given) =>
        Assert.Equal(Engine.NotFromNoctorium, Assert.Throws<EngineException>(() => Engine.Address(given)).Message);
}