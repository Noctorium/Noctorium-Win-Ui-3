using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace Noctorium.WinUI.Tests;

public class EngineTests
{
    [Fact]
    public void TheReadyLineGivesTheAddressAndNothingElseIsTakenForOne()
    {
        Assert.Equal("http://127.0.0.1:7391/?key=abc", Engine.ReadyAddress("NOCTORIUM_READY http://127.0.0.1:7391/?key=abc\r"));
        Assert.Null(Engine.ReadyAddress("NOCTORIUM_READY http://192.168.1.4:7391/?key=abc"));
        Assert.Null(Engine.ReadyAddress("starting"));
        Assert.Null(Engine.ReadyAddress(null));
    }

    [Fact]
    public void TheEngineIsTheNamedOneThenThePackagedOneThenTheInstalledOne()
    {
        Assert.Equal(@"C:\x\noctorium.exe", Engine.Find(null, @"C:\x\noctorium.exe"));
        var folder = Path.Combine(Path.GetTempPath(), $"noctorium-winui-find-{Environment.ProcessId}");
        var launcher = Path.Combine(folder, "engine", "noctorium.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(launcher)!);
        File.WriteAllText(launcher, "");
        Assert.Equal(launcher, Engine.Find(folder, null));
        Directory.Delete(folder, true);
        Assert.Equal("noctorium.exe", Engine.Find(folder, null));
    }

    /// <summary>A stand-in engine: a script that prints the ready line and waits for its stdin to close.</summary>
    private static string Fake(string name, string body)
    {
        var folder = Path.Combine(Path.GetTempPath(), $"noctorium-winui-fake-{Environment.ProcessId}-{name}");
        Directory.CreateDirectory(folder);
        var launcher = Path.Combine(folder, "noctorium.cmd");
        File.WriteAllText(launcher, $"@echo off\r\n{body}\r\n");
        return launcher;
    }

    [Fact]
    public async Task TheEngineIsStartedItsAddressReadAndItStopsWhenTold()
    {
        var launcher = Fake("ready", "echo starting\r\necho NOCTORIUM_READY http://127.0.0.1:%4/?key=k\r\nmore > nul");
        var engine = await Engine.StartAsync(launcher, TimeSpan.FromSeconds(20));
        Assert.StartsWith("http://127.0.0.1:", engine.Address);
        Assert.EndsWith("/?key=k", engine.Address);
        engine.Stop(TimeSpan.FromSeconds(5));
        Assert.True(engine.HasStopped);
    }

    [Fact]
    public async Task AnEngineThatStopsBeforeItIsReadySaysSo()
    {
        var launcher = Fake("early", "echo no Java here\r\nexit /b 3");
        var error = await Assert.ThrowsAsync<EngineException>(() => Engine.StartAsync(launcher, TimeSpan.FromSeconds(20)));
        Assert.Contains("stopped before it was ready", error.Message);
        Assert.Contains("no Java here", error.Message);
    }

    /// <summary>Windows runs this at sign-in: the program quoted, for a path with spaces, and into the tray.</summary>
    [Fact]
    public void StartingWithWindowsGoesIntoTheTray()
    {
        Assert.Equal("\"C:\\Program Files\\Noctorium WinUI\\noctorium-winui.exe\" --tray",
            Startup.LoginCommand(@"C:\Program Files\Noctorium WinUI\noctorium-winui.exe"));
    }

    [Fact]
    public async Task AMissingEngineSaysHowToGetOne()
    {
        var error = await Assert.ThrowsAsync<EngineException>(
            () => Engine.StartAsync(Path.Combine(Path.GetTempPath(), "nowhere", "noctorium.exe"), TimeSpan.FromSeconds(5)));
        Assert.Contains("Install the Noctorium CLI", error.Message);
    }
}
