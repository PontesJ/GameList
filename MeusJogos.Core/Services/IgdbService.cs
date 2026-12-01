using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;

namespace MeusJogos.Services;

public record IgdbGame(int Id, string Name, string? CoverImageId, int? ReleaseYear,
    string? Summary, List<string> Genres, List<string> Platforms, int? GameType = null)
{
    /// <summary>Rótulo do tipo quando não é jogo principal (ex.: "DLC"), senão null.</summary>
    public string? TypeLabel => GameType switch
    {
        null or 0 => null,
        1 => "DLC",
        2 => "Expansão",
        3 => "Pacote",
        4 => "Expansão standalone",
        5 => "Mod",
        6 => "Episódio",
        7 => "Temporada",
        8 => "Remake",
        9 => "Remaster",
        10 => "Versão expandida",
        11 => "Port",
        12 => "Fork",
        13 => "Pack",
        14 => "Atualização",
        _ => "Outro"
    };

    public string? CoverUrl(string size = "cover_small") =>
        CoverImageId is null ? null : $"https://images.igdb.com/igdb/image/upload/t_{size}/{CoverImageId}.jpg";
}

/// <summary>
/// Busca no IGDB. Precisa de Client ID/Secret de um app na Twitch (dev.twitch.tv).
/// O token (client_credentials) fica em memória e é renovado quando expira.
/// Singleton.
/// </summary>
public class IgdbService(HttpClient http, ISettingsStore settings)
{
    private HttpClient Http => http;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);
    private string? _token;
    private string? _tokenClientId;
    private DateTime _tokenExpires;

    public async Task<bool> IsConfiguredAsync() => (await settings.GetAsync()).IgdbConfigured;

    // game_type do IGDB: 0 jogo principal, 4 expansão standalone, 8 remake, 9 remaster, 10 versão expandida, 11 port.
    // Os outros (DLC, expansão, pacote, episódio, temporada...) só aparecem com includeDlc.
    private const string MainGameTypes = "(0,4,8,9,10,11)";

    private const string Fields = "fields name, slug, cover.image_id, first_release_date, summary, genres.name, platforms.name, game_type;";

    /// <summary>
    /// Busca em duas consultas: a busca normal do IGDB e uma pelo nome exato (ou slug, que ignora
    /// acento e maiúscula). Os de nome exato vêm primeiro — a busca normal às vezes deixa o jogo
    /// principal de fora quando há muitas temporadas/DLCs com o mesmo nome (ex.: Pokémon GO).
    /// </summary>
    public async Task<List<IgdbGame>> SearchAsync(string term, bool includeDlc = false, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(term)) return [];
        var safe = term.Trim().Replace("\\", "").Replace("\"", "");
        var typeFilter = includeDlc ? "" : $" & game_type = {MainGameTypes}";

        var searchBody = $"search \"{safe}\"; {Fields}{(includeDlc ? "" : $" where game_type = {MainGameTypes};")} limit 30;";
        var exactBody = $"{Fields} where (slug = \"{Slugify(safe)}\" | name ~ \"{safe}\"){typeFilter}; limit 10;";

        var cfg = await settings.GetAsync();
        var token = await GetTokenAsync(cfg, ct);

        var exactTask = QueryAsync(exactBody, cfg, token, ct);
        var searchTask = QueryAsync(searchBody, cfg, token, ct);
        await Task.WhenAll(exactTask, searchTask);

        // Nome exato primeiro, sem repetir.
        var seen = new HashSet<int>();
        return exactTask.Result.Concat(searchTask.Result).Where(g => seen.Add(g.Id)).ToList();
    }

    private async Task<List<IgdbGame>> QueryAsync(string body, AppSettings cfg, string token, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.igdb.com/v4/games")
        {
            Content = new StringContent(body, Encoding.UTF8, "text/plain")
        };
        req.Headers.Add("Client-ID", cfg.IgdbClientId);
        req.Headers.Authorization = new("Bearer", token);

        using var resp = await Http.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException($"IGDB respondeu {(int)resp.StatusCode}: {await resp.Content.ReadAsStringAsync(ct)}");

        var raw = await resp.Content.ReadFromJsonAsync<List<RawGame>>(ct) ?? [];
        return raw.Select(r => new IgdbGame(
            r.Id,
            r.Name ?? "(sem nome)",
            r.Cover?.ImageId,
            r.FirstReleaseDate is long ts ? DateTimeOffset.FromUnixTimeSeconds(ts).Year : null,
            r.Summary,
            r.Genres?.Select(g => g.Name).OfType<string>().ToList() ?? [],
            r.Platforms?.Select(p => p.Name).OfType<string>().ToList() ?? [],
            r.GameType
        )).ToList();
    }

    /// <summary>"Pokémon Go" → "pokemon-go" (mesmo formato do slug do IGDB).</summary>
    internal static string Slugify(string text)
    {
        var sb = new StringBuilder();
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-');
        }
        return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), "-+", "-").Trim('-');
    }

    private async Task<string> GetTokenAsync(AppSettings cfg, CancellationToken ct)
    {
        if (!cfg.IgdbConfigured)
            throw new InvalidOperationException("Preencha o Client ID e o Client Secret do IGDB nas configurações (⚙).");

        await _tokenLock.WaitAsync(ct);
        try
        {
            // Se trocou o Client ID nas configurações, pede token novo.
            if (_token is not null && _tokenClientId == cfg.IgdbClientId && DateTime.UtcNow < _tokenExpires) return _token;

            var url = "https://id.twitch.tv/oauth2/token" +
                      $"?client_id={Uri.EscapeDataString(cfg.IgdbClientId)}" +
                      $"&client_secret={Uri.EscapeDataString(cfg.IgdbClientSecret)}" +
                      "&grant_type=client_credentials";
            using var resp = await Http.PostAsync(url, null, ct);
            if (!resp.IsSuccessStatusCode)
                throw new InvalidOperationException($"Falha ao obter token da Twitch ({(int)resp.StatusCode}). Confira o Client ID/Secret.");

            var tok = await resp.Content.ReadFromJsonAsync<TokenResponse>(ct)
                      ?? throw new InvalidOperationException("Resposta de token vazia.");
            _token = tok.AccessToken;
            _tokenClientId = cfg.IgdbClientId;
            _tokenExpires = DateTime.UtcNow.AddSeconds(tok.ExpiresIn - 300);
            return _token;
        }
        finally { _tokenLock.Release(); }
    }

    private record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] long ExpiresIn);

    private record Named([property: JsonPropertyName("name")] string? Name);
    private record Cover([property: JsonPropertyName("image_id")] string? ImageId);
    private record RawGame(
        [property: JsonPropertyName("id")] int Id,
        [property: JsonPropertyName("name")] string? Name,
        [property: JsonPropertyName("cover")] Cover? Cover,
        [property: JsonPropertyName("first_release_date")] long? FirstReleaseDate,
        [property: JsonPropertyName("summary")] string? Summary,
        [property: JsonPropertyName("genres")] List<Named>? Genres,
        [property: JsonPropertyName("platforms")] List<Named>? Platforms,
        [property: JsonPropertyName("game_type")] int? GameType);
}
