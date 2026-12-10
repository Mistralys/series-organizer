using SeriesOrganizer.Core;

namespace SeriesOrganizer.Tests;

public class SkeletonTests
{
    [Fact]
    public void Core_assembly_is_reachable()
    {
        Assert.Equal("SeriesOrganizer.Core", CoreAssembly.Assembly.GetName().Name);
    }
}
