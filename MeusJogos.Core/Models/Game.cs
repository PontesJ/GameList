namespace MeusJogos.Models;

/// <summary>Status pessoal do jogo (o que EU fiz com ele).</summary>
public enum GameStatus
{
    QueroJogar,
    Jogando,
    Online,     // jogo online/contínuo, sem "zerar"
    Pausado,
    Zerado,
    Completo,   // 100% / platinado — é um "Zerado" com 100% (filho de Zerado)
    Jogado,     // já joguei, mas o jogo não tem fim (ex.: Subway Surfers)
    Dropado
}

/// <summary>"Status 2": como eu conheço o jogo.</summary>
public enum Experience
{
    Nenhuma,    // ainda não joguei nem vi
    Joguei,
    Assisti,
    Ambos
}

public class Game
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "";

    // Dados vindos do IGDB
    public int? IgdbId { get; set; }
    public string? CoverImageId { get; set; }
    public int? ReleaseYear { get; set; }
    public string? Summary { get; set; }
    public List<string> Genres { get; set; } = [];
    public List<string> IgdbPlatforms { get; set; } = [];

    // Status
    public GameStatus? Status { get; set; }
    public Experience Experience { get; set; } = Experience.Nenhuma;
    public string? WatchedFrom { get; set; }   // quem jogou / onde assisti
    public bool WatchedToEnd { get; set; }

    /// <summary>Nota de 0 a 10 (null = sem nota).</summary>
    public int? Rating { get; set; }

    // Jogatinas (plataforma, horas, datas)
    public List<Playthrough> Playthroughs { get; set; } = [];

    // Conquistas
    public int? SteamAppId { get; set; }
    public int? SteamPlaytimeMinutes { get; set; }
    public List<Achievement> Achievements { get; set; } = [];
    public DateTime? AchievementsSyncedAt { get; set; }
    public int? ManualAchievementsUnlocked { get; set; }
    public int? ManualAchievementsTotal { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    // ---- Calculados (não vão pro JSON) ----
    [System.Text.Json.Serialization.JsonIgnore]
    public decimal TotalHours => Playthroughs.Sum(p => p.Hours ?? 0);

    [System.Text.Json.Serialization.JsonIgnore]
    public decimal SteamHours => (SteamPlaytimeMinutes ?? 0) / 60m;

    /// <summary>Horas das jogatinas que não são da Steam (as da Steam já vêm no tempo da própria Steam).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public decimal NonSteamPlaythroughHours =>
        Playthroughs.Where(p => !IsSteamPlatform(p.Platform)).Sum(p => p.Hours ?? 0);

    /// <summary>
    /// Total de horas: com Steam vinculada, soma as horas da Steam com as jogatinas de outras
    /// plataformas (jogatinas "Steam"/"Steam Deck" ficam de fora pra não contar em dobro).
    /// Sem Steam, é a soma das jogatinas.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public decimal DisplayHours => SteamPlaytimeMinutes is > 0 ? NonSteamPlaythroughHours + SteamHours : TotalHours;

    private static bool IsSteamPlatform(string? platform) =>
        platform is not null && platform.Contains("steam", StringComparison.OrdinalIgnoreCase);

    [System.Text.Json.Serialization.JsonIgnore]
    public IEnumerable<string> PlayedPlatforms =>
        Playthroughs.Select(p => p.Platform).Where(p => !string.IsNullOrWhiteSpace(p)).Distinct()!;

    [System.Text.Json.Serialization.JsonIgnore]
    public (int Unlocked, int Total)? AchievementProgress =>
        Achievements.Count > 0
            ? (Achievements.Count(a => a.Unlocked), Achievements.Count)
            : ManualAchievementsTotal is > 0
                ? (ManualAchievementsUnlocked ?? 0, ManualAchievementsTotal.Value)
                : null;

    public string? CoverUrl(string size = "cover_big") =>
        CoverImageId is null ? null : $"https://images.igdb.com/igdb/image/upload/t_{size}/{CoverImageId}.jpg";
}

public class Playthrough
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Platform { get; set; } = "";
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public decimal? Hours { get; set; }
    public bool Finished { get; set; }
}

public class Achievement
{
    public string ApiName { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string? IconUrl { get; set; }
    public string? IconGrayUrl { get; set; }
    public bool Hidden { get; set; }
    public bool Unlocked { get; set; }
    public DateTime? UnlockedAt { get; set; }
}

public static class Labels
{
    // Ponto no milhar e vírgula no decimal (4.245h, 335,3h), sem depender do idioma do celular.
    private static readonly System.Globalization.NumberFormatInfo HoursFormat = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ","
    };

    public static string Hours(decimal hours) => hours.ToString("#,0.#", HoursFormat) + "h";
    public static string Hours(double hours) => Hours((decimal)hours);

    public static string Label(this GameStatus s) => s switch
    {
        GameStatus.QueroJogar => "Quero jogar",
        GameStatus.Jogando => "Jogando",
        GameStatus.Online => "Online",
        GameStatus.Pausado => "Pausado",
        GameStatus.Zerado => "Zerado",
        GameStatus.Completo => "Zerado 100%",
        GameStatus.Jogado => "Jogado",
        GameStatus.Dropado => "Dropado",
        _ => s.ToString()
    };

    public static string Label(this Experience e) => e switch
    {
        Experience.Nenhuma => "Ainda não",
        Experience.Joguei => "Joguei",
        Experience.Assisti => "Assisti",
        Experience.Ambos => "Joguei e assisti",
        _ => e.ToString()
    };

    /// <summary>Zerado inclui os 100% (Completo).</summary>
    public static bool IsZerado(this GameStatus? s) => s is GameStatus.Zerado or GameStatus.Completo;

    public static string CssClass(this GameStatus s) => "st-" + s.ToString().ToLowerInvariant();
}
