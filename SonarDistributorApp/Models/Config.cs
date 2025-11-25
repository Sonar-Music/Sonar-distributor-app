using Microsoft.Extensions.Configuration;

namespace SonarDistributorApp.Models;

public class Config
{
    public string BaseUrl { get; set; } = string.Empty;
    public string DeviceName { get; set; } = Environment.MachineName;

    public Config()
    {
    }

    public Config(IConfiguration configuration)
    {
        var apiSettings = configuration.GetSection("ApiSettings");
        BaseUrl = apiSettings["BaseUrl"] ?? "https://localhost:7124";
        DeviceName = apiSettings["DeviceName"];
        
        if (string.IsNullOrWhiteSpace(DeviceName))
        {
            DeviceName = Environment.MachineName;
        }
    }
}
