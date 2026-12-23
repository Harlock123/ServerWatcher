using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using ServerWatcher.Models;

namespace ServerWatcher.Services;

public class ConfigurationService
{
    private const string ConfigFileName = "serverconfig.json";
    private readonly PasswordEncryptionService _encryptionService;

    /// <summary>serverconfig.json beside the program (see <see cref="ConfigFolder"/>).</summary>
    public static string ConfigPath =>
        Path.Combine(ConfigFolder(Environment.ProcessPath, AppContext.BaseDirectory), ConfigFileName);

    /// <summary>
    /// The folder serverconfig.json lives in: the program's own folder. Not AppContext.BaseDirectory, which in the
    /// single-file download is the temporary folder the program unpacks itself to. In a macOS app bundle
    /// (X/ServerWatcher.app/Contents/MacOS/ServerWatcher) it is the folder the bundle is in, X, so editing the
    /// config doesn't break the bundle's signature. Started as "dotnet ServerWatcher.dll", the process is dotnet
    /// itself, so then it is <paramref name="baseDirectory"/>, the .dll's folder.
    /// </summary>
    public static string ConfigFolder(string? processPath, string baseDirectory)
    {
        if (processPath is null
            || Path.GetFileNameWithoutExtension(processPath).Equals("dotnet", StringComparison.OrdinalIgnoreCase)
            || Path.GetDirectoryName(processPath) is not { Length: > 0 } dir)
            return baseDirectory;

        var contents = Path.GetDirectoryName(dir);
        var bundle = contents is null ? null : Path.GetDirectoryName(contents);
        if (Path.GetFileName(dir) == "MacOS" && Path.GetFileName(contents) == "Contents"
            && bundle is not null && bundle.EndsWith(".app", StringComparison.OrdinalIgnoreCase)
            && Path.GetDirectoryName(bundle) is { Length: > 0 } beside)
            return beside;

        return dir;
    }

    public ConfigurationService()
    {
        _encryptionService = new PasswordEncryptionService();
    }

    public async Task<AppConfiguration> LoadConfigurationAsync()
    {
        try
        {
            var configPath = ConfigPath;

            if (!File.Exists(configPath))
            {
                throw new FileNotFoundException($"Configuration file not found: {configPath}");
            }

            var json = await File.ReadAllTextAsync(configPath);
            var config = JsonSerializer.Deserialize<AppConfiguration>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (config == null)
                return new AppConfiguration();

            // Decrypt passwords in credential groups
            foreach (var credentialGroup in config.CredentialGroups)
            {
                if (!string.IsNullOrEmpty(credentialGroup.Password))
                {
                    try
                    {
                        credentialGroup.Password = _encryptionService.Decrypt(credentialGroup.Password);
                    }
                    catch
                    {
                        // If decryption fails, assume it's already in plain text
                        // This allows backward compatibility with existing configs
                    }
                }
            }

            return config;
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to load configuration: {ex.Message}", ex);
        }
    }

    public async Task SaveConfigurationAsync(AppConfiguration config)
    {
        try
        {
            var configPath = ConfigPath;
            var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            await File.WriteAllTextAsync(configPath, json);
        }
        catch (Exception ex)
        {
            throw new Exception($"Failed to save configuration: {ex.Message}", ex);
        }
    }
}
