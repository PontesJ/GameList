using System.Net.Http.Json;
using System.Text.Json.Serialization;
using MeusJogos.Models;

namespace MeusJogos.Services;

public record SteamOwnedGame(int AppId, string Name, int PlaytimeMinutes);
public record SteamStoreResult(int AppId, string Name, string? ImageUrl);

/// <summary>
/// Steam Web API. Pré-requisitos: API key (steamcommunity.com/dev/apikey) e o
/// perfil com "Detalhes do jogo" público, senão a Steam não devolve jogos/conquistas.
/// </summary>
// Singleton: guarda a lista de jogos da biblioteca em cache por alguns minutos.
public class SteamService(HttpClient http, ISettingsStore settings)
{
    private const string Base = "https://api.steampowered.com";
    private HttpClient Http => http;
    private List<SteamOwnedGame>? _ownedCache;
    private string? _ownedCacheSteamId;
    private DateTime _ownedCacheAt;

    public async Task<bool> IsConfiguredAsync() => (await settings.GetAsync()).SteamConfigured;

    public async Task<List<SteamOwnedGame>> GetOwnedGamesAsync(bool refresh = false, CancellationToken ct = default)
    {
        var cfg = await GetConfigAsync();
        if (!refresh && _ownedCache is not null && _ownedCacheSteamId == cfg.SteamId
            && DateTime.UtcNow - _ownedCacheAt < TimeSpan.FromMinutes(10))
            return _ownedCache;

        var url = $"{Base}/IPlayerService/GetOwnedGames/v1/?key={cfg.SteamApiKey}&steamid={cfg.SteamId}" +
                  "&include_appinfo=true&include_played_free_games=true&format=json";
        var data = await GetJsonAsync<OwnedGamesEnvelope>(url, ct);

        if (data?.Response?.Games is null)
            throw new InvalidOperationException(
                "A Steam não devolveu a lista de jogos. Confira o SteamID e se os detalhes de jogo do perfil estão públicos.");

        _ownedCache = data.Response.Games
            .Select(g => new SteamOwnedGame(g.AppId, g.Name ?? $"App {g.AppId}", g.PlaytimeForever))
            .OrderBy(g => g.Name)
            .ToList();
        _ownedCacheSteamId = cfg.SteamId;
        _ownedCacheAt = DateTime.UtcNow;
        return _ownedCache;
    }

    /// <summary>
    /// Atualiza conquistas e horas de um jogo já vinculado. <paramref name="playtimes"/>: AppID → minutos,
    /// da biblioteca (jogos da Família Steam não estão nela, então ficam sem horas).
    /// </summary>
    public async Task RefreshGameAsync(Game game, IReadOnlyDictionary<int, int>? playtimes, CancellationToken ct = default)
    {
        if (game.SteamAppId is not int appId) return;
        game.Achievements = await GetAchievementsAsync(appId, ct);
        game.AchievementsSyncedAt = DateTime.Now;
        if (playtimes is not null && playtimes.TryGetValue(appId, out var minutes))
            game.SteamPlaytimeMinutes = minutes;
    }

    /// <summary>
    /// Busca na loja da Steam pelo nome. Serve pra vincular jogos que não estão na biblioteca
    /// (ex.: jogados pela Família Steam). Não precisa de API key.
    /// </summary>
    public async Task<List<SteamStoreResult>> SearchStoreAsync(string term, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(term)) return [];
        var url = $"https://store.steampowered.com/api/storesearch/?term={Uri.EscapeDataString(term.Trim())}&l=brazilian&cc=BR";
        var data = await GetJsonAsync<StoreSearchEnvelope>(url, ct);
        return (data?.Items ?? [])
            .Where(i => i.Type is null or "app")
            .Select(i => new SteamStoreResult(i.Id, i.Name ?? $"App {i.Id}", i.TinyImage))
            .ToList();
    }

    /// <summary>Junta o schema (nome, descrição, ícone) com o progresso do jogador.</summary>
    public async Task<List<Achievement>> GetAchievementsAsync(int appId, CancellationToken ct = default)
    {
        var cfg = await GetConfigAsync();

        var schemaUrl = $"{Base}/ISteamUserStats/GetSchemaForGame/v2/?key={cfg.SteamApiKey}&appid={appId}&l=brazilian";
        var schema = await GetJsonAsync<SchemaEnvelope>(schemaUrl, ct);
        var defs = schema?.Game?.AvailableGameStats?.Achievements ?? [];
        if (defs.Count == 0) return [];   // jogo sem conquistas

        var playerUrl = $"{Base}/ISteamUserStats/GetPlayerAchievements/v1/?key={cfg.SteamApiKey}&steamid={cfg.SteamId}&appid={appId}";
        var player = await GetJsonAsync<PlayerStatsEnvelope>(playerUrl, ct, allowErrorBody: true);
        if (player?.PlayerStats is { Success: false } ps)
            throw new InvalidOperationException($"Steam: {ps.Error ?? "não foi possível ler as conquistas"}.");

        var progress = (player?.PlayerStats?.Achievements ?? [])
            .ToDictionary(a => a.ApiName, a => a);

        return defs.Select(d =>
        {
            progress.TryGetValue(d.Name, out var p);
            return new Achievement
            {
                ApiName = d.Name,
                Name = d.DisplayName ?? d.Name,
                Description = d.Description,
                IconUrl = d.Icon,
                IconGrayUrl = d.IconGray,
                Hidden = d.Hidden == 1,
                Unlocked = p?.Achieved == 1,
                UnlockedAt = p is { Achieved: 1, UnlockTime: > 0 }
                    ? DateTimeOffset.FromUnixTimeSeconds(p.UnlockTime).LocalDateTime
                    : null
            };
        }).ToList();
    }

    private async Task<AppSettings> GetConfigAsync()
    {
        var cfg = await settings.GetAsync();
        if (!cfg.SteamConfigured)
            throw new InvalidOperationException("Preencha a API key e o SteamID nas configurações (⚙).");
        return cfg;
    }

    private async Task<T?> GetJsonAsync<T>(string url, CancellationToken ct, bool allowErrorBody = false)
    {
        using var resp = await Http.GetAsync(url, ct);
        if (!resp.IsSuccessStatusCode && !allowErrorBody)
            throw new InvalidOperationException($"Steam respondeu {(int)resp.StatusCode}.");
        try { return await resp.Content.ReadFromJsonAsync<T>(ct); }
        catch (System.Text.Json.JsonException) when (!resp.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Steam respondeu {(int)resp.StatusCode}.");
        }
    }

    // ---- Formato das respostas ----
    private record OwnedGamesEnvelope([property: JsonPropertyName("response")] OwnedGamesResponse? Response);
    private record OwnedGamesResponse([property: JsonPropertyName("games")] List<OwnedGameRaw>? Games);
    private record OwnedGameRaw(
        [property: JsonPropertyName("appid")] int AppId,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("playtime_forever")] int PlaytimeForever);

    private record StoreSearchEnvelope([property: JsonPropertyName("items")] List<StoreSearchItem>? Items);
    private record StoreSearchItem(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("type")] string? Type,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("tiny_image")] string? TinyImage);

    private record SchemaEnvelope([property: JsonPropertyName("game")] SchemaGame? Game);
    private record SchemaGame([property: JsonPropertyName("availableGameStats")] SchemaStats? AvailableGameStats);
    private record SchemaStats([property: JsonPropertyName("achievements")] List<SchemaAchievement>? Achievements);
    private record SchemaAchievement(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("displayName")] string? DisplayName,
        [property: JsonPropertyName("description")] string? Description,
        [property: JsonPropertyName("hidden")] int Hidden,
        [property: JsonPropertyName("icon")] string? Icon,
        [property: JsonPropertyName("icongray")] string? IconGray);

    private record PlayerStatsEnvelope([property: JsonPropertyName("playerstats")] PlayerStats? PlayerStats);
    private record PlayerStats(
        [property: JsonPropertyName("success")] bool Success,
        [property: JsonPropertyName("error")] string? Error,
        [property: JsonPropertyName("achievements")] List<PlayerAchievement>? Achievements);
    private record PlayerAchievement(
        [property: JsonPropertyName("apiname")] string ApiName,
        [property: JsonPropertyName("achieved")] int Achieved,
        [property: JsonPropertyName("unlocktime")] long UnlockTime);
}
