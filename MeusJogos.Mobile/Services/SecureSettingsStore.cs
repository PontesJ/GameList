using MeusJogos.Services;

namespace MeusJogos.Mobile.Services;

/// <summary>Guarda as chaves das APIs no SecureStorage do Android (criptografado).</summary>
public class SecureSettingsStore : ISettingsStore
{
    private const string KIgdbId = "igdb_client_id";
    private const string KIgdbSecret = "igdb_client_secret";
    private const string KSteamKey = "steam_api_key";
    private const string KSteamId = "steam_id";

    private AppSettings? _cache;

    public async Task<AppSettings> GetAsync()
    {
        if (_cache is not null) return _cache;
        _cache = new AppSettings(
            await Read(KIgdbId), await Read(KIgdbSecret),
            await Read(KSteamKey), await Read(KSteamId));
        return _cache;
    }

    public async Task SaveAsync(AppSettings s)
    {
        await Write(KIgdbId, s.IgdbClientId);
        await Write(KIgdbSecret, s.IgdbClientSecret);
        await Write(KSteamKey, s.SteamApiKey);
        await Write(KSteamId, s.SteamId);
        _cache = s;
    }

    private static async Task<string> Read(string key)
    {
        try { return await SecureStorage.Default.GetAsync(key) ?? ""; }
        catch { return ""; }   // chave corrompida (ex.: app reinstalado): trata como vazia
    }

    private static async Task Write(string key, string value)
    {
        if (string.IsNullOrEmpty(value)) SecureStorage.Default.Remove(key);
        else await SecureStorage.Default.SetAsync(key, value);
    }
}
