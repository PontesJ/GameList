using MeusJogos.Data;
using MeusJogos.Mobile.Services;
using MeusJogos.Services;

namespace MeusJogos.Mobile;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddMauiBlazorWebView();
#if DEBUG
        builder.Services.AddBlazorWebViewDeveloperTools();
#endif

        // Dados: arquivo JSON na pasta privada do app
        builder.Services.AddSingleton(_ => new GameStore(Path.Combine(FileSystem.AppDataDirectory, "jogos.json")));

        // Chaves (SecureStorage) e troca de arquivos (compartilhar / escolher)
        builder.Services.AddSingleton<ISettingsStore, SecureSettingsStore>();
        builder.Services.AddSingleton<IFileExchange, MauiFileExchange>();

        // Filtros da tela inicial (mantidos ao navegar)
        builder.Services.AddSingleton<HomeFilterState>();

        // APIs
        builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(30) });
        builder.Services.AddSingleton<IgdbService>();
        builder.Services.AddSingleton<SteamService>();

        return builder.Build();
    }
}
