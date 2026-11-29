// Noctorium's Kotlin engine -- the Noctorium CLI's `noctorium web --shell` -- found, started and stopped.
//
// The engine is the whole player: every service, sign-in, the queue, downloads, Connect, the equaliser, the account.
// It serves the full player's page on this computer only, behind a key, and the window shows that page.

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace Noctorium.WinUI;

public sealed class Engine
{
    private readonly Process process;

    /// <summary>The player's address, with its key.</summary>
    public string Address { get; }

    /// <summary>Raised once if the engine stops by itself.</summary>
    public event Action? Stopped;

    private Engine(Process process, string address)
    {
        this.process = process;
        Address = address;
        process.Exited += (_, _) => Stopped?.Invoke();
    }

    /// <summary>The address, with its key, from the engine's ready line; null for any other line.</summary>
    public static string? ReadyAddress(string? line)
    {
        const string prefix = "NOCTORIUM_READY ";
        var trimmed = line?.Trim();
        if (trimmed is null || !trimmed.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var address = trimmed[prefix.Length..];
        return address.StartsWith("http://127.0.0.1:", StringComparison.Ordinal) ? address : null;
    }

    /// <summary>
    /// The engine's launcher, first found wins: NOCTORIUM_CLI, named outright; the engine packaged beside this app,
    /// in engine\; a Noctorium CLI installed on this computer, as noctorium.exe on the PATH.
    /// </summary>
    public static string Find(string? beside, string? named)
    {
        if (!string.IsNullOrWhiteSpace(named)) return named;
        if (beside is not null)
        {
            var packaged = Path.Combine(beside, "engine", "noctorium.exe");
            if (File.Exists(packaged)) return packaged;
        }
        return "noctorium.exe";
    }

    /// <summary>A port nothing is listening on, from the system.</summary>
    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    /// <summary>Starts the engine at <paramref name="launcher"/> and waits, up to <paramref name="timeout"/>, for it to say where it is.</summary>
    public static async Task<Engine> StartAsync(string launcher, TimeSpan timeout)
    {
        var port = FreePort().ToString();
        var batch = launcher.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase) || launcher.EndsWith(".bat", StringComparison.OrdinalIgnoreCase);
        var start = new ProcessStartInfo(batch ? "cmd.exe" : launcher)
        {
            UseShellExecute = false,
            CreateNoWindow = true, // no console behind the window
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        if (batch) { start.ArgumentList.Add("/c"); start.ArgumentList.Add(launcher); }
        foreach (var argument in new[] { "web", "--shell", "--port", port }) start.ArgumentList.Add(argument);

        var process = new Process { StartInfo = start, EnableRaisingEvents = true };
        var ready = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var said = new Queue<string>();
        // Both streams are read to the end, so the engine never blocks on a full pipe; the ready line is passed on.
        void Heard(object _, DataReceivedEventArgs e)
        {
            if (e.Data is null) return;
            if (ReadyAddress(e.Data) is { } address) { ready.TrySetResult(address); return; }
            lock (said)
            {
                said.Enqueue(e.Data);
                if (said.Count > 20) said.Dequeue();
            }
        }
        process.OutputDataReceived += Heard;
        process.ErrorDataReceived += Heard;
        process.Exited += (_, _) => Task.Run(() =>
        {
            // The no-argument wait also waits for the last of its output, which says why.
            process.WaitForExit();
            ready.TrySetException(new EngineException(
                $"Noctorium's engine stopped before it was ready (exit {ExitCode(process)}).\n{string.Join("\n", Snapshot(said))}"));
        });

        try
        {
            process.Start();
        }
        catch (Win32Exception e) when (e.NativeErrorCode == 2)
        {
            throw new EngineException("Noctorium's engine was not found. Install the Noctorium CLI, or set NOCTORIUM_CLI to its launcher.");
        }
        catch (Win32Exception e)
        {
            throw new EngineException($"Noctorium's engine could not start: {e.Message}");
        }
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        var finished = await Task.WhenAny(ready.Task, Task.Delay(timeout));
        if (finished != ready.Task)
        {
            Kill(process);
            throw new EngineException($"Noctorium's engine said nothing for {(int)timeout.TotalSeconds} seconds.");
        }
        // Exited can be raised for a launcher that has just started (cmd.exe reporting late); the address wins.
        return new Engine(process, await ready.Task);
    }

    private static string ExitCode(Process process)
    {
        try { return process.ExitCode.ToString(); } catch (InvalidOperationException) { return "?"; }
    }

    private static List<string> Snapshot(Queue<string> said)
    {
        lock (said) return new List<string>(said);
    }

    private static void Kill(Process process)
    {
        try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { } catch (Win32Exception) { }
    }

    /// <summary>Stops the engine: its stdin closing is its signal, and it is killed if it has not gone in <paramref name="grace"/>.</summary>
    public void Stop(TimeSpan grace)
    {
        try { process.StandardInput.Close(); } catch (InvalidOperationException) { } catch (IOException) { }
        if (!process.WaitForExit(grace)) Kill(process);
    }

    /// <summary>Whether the engine has stopped.</summary>
    public bool HasStopped => process.HasExited;
}

/// <summary>Why the engine is not there, in words for the loading page.</summary>
public sealed class EngineException(string message) : Exception(message);
