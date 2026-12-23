using ServerWatcher.Services;

namespace ServerWatcher.Tests;

public sealed class ConfigFolderTests
{
    [Fact]
    public void Config_is_beside_the_program_not_where_it_unpacks_to() =>
        Assert.Equal("/opt/sw", ConfigurationService.ConfigFolder("/opt/sw/ServerWatcher", "/tmp/.net/ServerWatcher/abc/"));

    [Fact]
    public void In_a_mac_app_bundle_config_is_beside_the_bundle() =>
        Assert.Equal("/Users/u/Apps",
            ConfigurationService.ConfigFolder("/Users/u/Apps/ServerWatcher.app/Contents/MacOS/ServerWatcher", "/tmp/x/"));

    [Fact]
    public void Run_through_dotnet_it_is_the_dll_folder()
    {
        Assert.Equal("/src/bin/", ConfigurationService.ConfigFolder("/usr/share/dotnet/dotnet", "/src/bin/"));
        Assert.Equal("/src/bin/", ConfigurationService.ConfigFolder(null, "/src/bin/"));
    }
}
