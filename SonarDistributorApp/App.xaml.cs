using System;
using System.Configuration;
using System.Data;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Extensions.Configuration;
using SonarDistributorApp.Models;

namespace SonarDistributorApp
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool AllocConsole();

        public static IConfiguration Configuration { get; private set; } = null!;
        public static Config AppConfig { get; private set; } = null!;
        public static Services.BlobService? BlobServiceInstance { get; set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Allocate console window
            AllocConsole();
            Console.Title = "Sonar Distributor App - API Logs";

            // Build configuration
            var builder = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .AddEnvironmentVariables();

            Configuration = builder.Build();
            AppConfig = new Config(Configuration);
        }
    }

}
