using System.IO;
using System.Text.Json;

namespace ChudoObuvApp.Services
{
    public class ConnectionStringsSection
    {
        public string DefaultConnection { get; set; } = string.Empty;
    }

    public class AppSettingsRoot
    {
        public ConnectionStringsSection ConnectionStrings { get; set; } = new ConnectionStringsSection();
    }

    public class SettingsService
    {
        private const string FallbackConnectionString =
            "Server=(localdb)\\khromql;Database=ChudoObuvDb;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False;";

        public string GetConnectionString()
        {
            string settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(settingsPath))
            {
                return FallbackConnectionString;
            }

            try
            {
                string json = File.ReadAllText(settingsPath);
                JsonSerializerOptions options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };
                AppSettingsRoot? root = JsonSerializer.Deserialize<AppSettingsRoot>(json, options);
                string? connectionString = root?.ConnectionStrings?.DefaultConnection;
                if (!string.IsNullOrWhiteSpace(connectionString))
                {
                    return connectionString;
                }
            }
            catch
            {
                return FallbackConnectionString;
            }

            return FallbackConnectionString;
        }
    }
}
