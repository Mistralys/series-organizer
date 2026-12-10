using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;

namespace SeriesOrganizer.App.Services;

/// <summary>
/// Keeps one running instance per user. The first instance holds an exclusive lock on a file in the configuration
/// directory (released by the OS when the process ends, even after a crash) and listens on a named pipe; a later
/// instance fails to get the lock, asks the first one to show its window through the pipe, and exits. Free of
/// Avalonia types; the activation callback is supplied by the caller.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private readonly string lockFile;
    private readonly string pipeName;
    private FileStream? lockStream;
    private CancellationTokenSource? listenerCancel;
    private Task? listener;

    /// <param name="lockFile">The file to lock; its directory is created on demand. The pipe name is derived from this path.</param>
    public SingleInstanceGuard(string lockFile)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(lockFile);
        this.lockFile = Path.GetFullPath(lockFile);
        pipeName = "SeriesOrganizer-" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(this.lockFile)))[..16];
    }

    /// <summary>
    /// Takes the instance lock. Returns false only when another instance holds it. When the lock file cannot be
    /// created at all (read-only profile, say) the guard fails open and returns true, so the app still starts.
    /// </summary>
    public bool TryAcquire()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(lockFile)!);
            lockStream = new FileStream(lockFile, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            return true;
        }
        catch (IOException) when (File.Exists(lockFile))
        {
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return true;
        }
    }

    /// <summary>Asks the running instance to come to the front. Returns false when it did not answer within the timeout.</summary>
    public bool NotifyExisting(TimeSpan timeout)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect((int)timeout.TotalMilliseconds);
            client.WriteByte(1);
            client.Flush();
            return true;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Starts listening for activation requests from later instances; <paramref name="onActivate"/> runs on a
    /// background thread once per request. The message content is ignored.
    /// </summary>
    public void StartListening(Action onActivate)
    {
        ArgumentNullException.ThrowIfNull(onActivate);
        if (listener is not null)
        {
            throw new InvalidOperationException("Already listening.");
        }

        listenerCancel = new CancellationTokenSource();
        var token = listenerCancel.Token;
        listener = Task.Run(async () =>
        {
            NamedPipeServerStream? next = null;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    // A listening instance must exist at every moment, or a client connecting between two
                    // requests is dropped. So the next instance is created before the current one is handled.
                    next ??= CreateServer();
                    var current = next;
                    await current.WaitForConnectionAsync(token).ConfigureAwait(false);
                    next = CreateServer();
                    await using (current.ConfigureAwait(false))
                    {
                        _ = await current.ReadAsync(new byte[1], token).ConfigureAwait(false);
                    }

                    onActivate();
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    // A broken client connection must not end the listener; wait briefly and listen again.
                    await Task.Delay(100, CancellationToken.None).ConfigureAwait(false);
                }
            }

            if (next is not null)
            {
                await next.DisposeAsync().ConfigureAwait(false);
            }
        });
    }

    private NamedPipeServerStream CreateServer() =>
        new(pipeName, PipeDirection.In, NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);

    public void Dispose()
    {
        listenerCancel?.Cancel();
        try
        {
            listener?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // The listener only ends by cancellation.
        }

        listenerCancel?.Dispose();
        lockStream?.Dispose();
        lockStream = null;
    }
}
