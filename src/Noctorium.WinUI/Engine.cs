// Noctorium WinUI 3 is a front-end. Noctorium -- the desktop app, which is the engine: every service, sign-in, the
// queue, the player -- opens it from Settings › Front end and hands it the address of the player's page it serves on
// this computer, with its key, in NOCTORIUM_ADDRESS.

using System;

namespace Noctorium.WinUI;

public static class Engine
{
    /// <summary>What the window says when it was not opened by Noctorium.</summary>
    public const string NotFromNoctorium = "Open this front end from Noctorium: Settings › Front end.";

    /// <summary>
    /// Where Noctorium's page is: <paramref name="given"/> (NOCTORIUM_ADDRESS), and only one on this computer, the only
    /// kind it hands out.
    /// </summary>
    public static string Address(string? given)
    {
        var address = given?.Trim() ?? "";
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) || uri.Scheme != "http" || !uri.IsLoopback || uri.UserInfo.Length > 0)
            throw new EngineException(NotFromNoctorium);
        return address;
    }
}

public sealed class EngineException(string message) : Exception(message);