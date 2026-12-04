using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Events;

namespace Apya.Platform.DbMigrator;

public class Program
{
    public static async Task<int> Main(string[] args)
    {
        // Plesk Zamanlanmış Görev çalışma dizinini ayarlamaz → exe kendi klasörünü cwd yapsın ki
        // appsettings(.secrets).json ve Logs/ exe'nin yanından okunsun/yazılsın (cwd-bağımsız çalışma).
        Directory.SetCurrentDirectory(AppContext.BaseDirectory);

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Volo.Abp", LogEventLevel.Warning)
#if DEBUG
            .MinimumLevel.Override("Apya.Platform", LogEventLevel.Debug)
#else
            .MinimumLevel.Override("Apya.Platform", LogEventLevel.Information)
#endif
            .Enrich.FromLogContext()
            .WriteTo.Async(c => c.File("Logs/logs.txt"))
            .WriteTo.Async(c => c.Console())
            .CreateLogger();

        try
        {
            Log.Information("Starting DbMigrator...");
            await CreateHostBuilder(args).RunConsoleAsync();
            return 0;
        }
        catch (Exception ex)
        {
            // Sıfır olmayan çıkış kodu ŞART: Docker/zamanlanmış görev migration'ın
            // patladığını yalnız buradan anlar; 0 dönünce uygulama yarım şemayla kalkıyordu.
            Log.Fatal(ex, "DbMigrator terminated unexpectedly!");
            return 1;
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }

    public static IHostBuilder CreateHostBuilder(string[] args) =>
        Host.CreateDefaultBuilder(args)
            .AddAppSettingsSecretsJson()
            .ConfigureLogging((context, logging) => logging.ClearProviders())
            .ConfigureServices((hostContext, services) =>
            {
                services.AddHostedService<DbMigratorHostedService>();
            });
}