using SeriesOrganizer.App.Services;
using SeriesOrganizer.Tests.TestSupport;

namespace SeriesOrganizer.Tests.Services;

public class SingleInstanceGuardTests
{
    [Fact]
    public void Second_guard_on_the_same_file_is_refused_until_the_first_is_disposed()
    {
        using var temp = new TempDirectory();
        var file = Path.Combine(temp.Path, "cfg", "instance.lock");

        using var first = new SingleInstanceGuard(file);
        Assert.True(first.TryAcquire());

        using (var second = new SingleInstanceGuard(file))
        {
            Assert.False(second.TryAcquire());
        }

        first.Dispose();
        using var third = new SingleInstanceGuard(file);
        Assert.True(third.TryAcquire());
    }

    [Fact]
    public void Different_lock_files_do_not_conflict()
    {
        using var temp = new TempDirectory();
        using var a = new SingleInstanceGuard(Path.Combine(temp.Path, "a.lock"));
        using var b = new SingleInstanceGuard(Path.Combine(temp.Path, "b.lock"));

        Assert.True(a.TryAcquire());
        Assert.True(b.TryAcquire());
    }

    [Fact]
    public void Notify_reaches_the_listening_instance()
    {
        using var temp = new TempDirectory();
        var file = Path.Combine(temp.Path, "instance.lock");
        using var first = new SingleInstanceGuard(file);
        Assert.True(first.TryAcquire());
        using var activated = new ManualResetEventSlim();
        first.StartListening(activated.Set);

        using var second = new SingleInstanceGuard(file);
        Assert.False(second.TryAcquire());
        Assert.True(second.NotifyExisting(TimeSpan.FromSeconds(5)));

        Assert.True(activated.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Several_notifications_each_activate_once()
    {
        using var temp = new TempDirectory();
        var file = Path.Combine(temp.Path, "instance.lock");
        using var first = new SingleInstanceGuard(file);
        first.TryAcquire();
        var count = 0;
        using var twice = new CountdownEvent(2);
        first.StartListening(() =>
        {
            Interlocked.Increment(ref count);
            twice.Signal();
        });

        using var other = new SingleInstanceGuard(file);
        Assert.True(other.NotifyExisting(TimeSpan.FromSeconds(5)));
        Assert.True(other.NotifyExisting(TimeSpan.FromSeconds(5)));

        Assert.True(twice.Wait(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken));
        Assert.Equal(2, count);
    }

    [Fact]
    public void Notify_without_a_running_instance_fails_quickly()
    {
        using var temp = new TempDirectory();
        using var guard = new SingleInstanceGuard(Path.Combine(temp.Path, "instance.lock"));

        Assert.False(guard.NotifyExisting(TimeSpan.FromMilliseconds(200)));
    }

    [Fact]
    public void An_uncreatable_lock_location_fails_open()
    {
        using var temp = new TempDirectory();
        var blocker = Path.Combine(temp.Path, "blocker");
        File.WriteAllText(blocker, "x");
        using var guard = new SingleInstanceGuard(Path.Combine(blocker, "instance.lock"));

        Assert.True(guard.TryAcquire());
    }
}
