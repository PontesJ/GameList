namespace MeusJogos.Models;

/// <summary>Status pessoal do jogo (o que EU fiz com ele).</summary>
public enum GameStatus
{
    QueroJogar,
    Jogando,
    Pausado,
    Zerado,
    Completo,   // 100% / platinado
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

    /// <summary>
    /// Horas exibidas na lista: as das jogatinas, se houver; senão, as da Steam.
    /// (Não soma as duas pra não contar em dobro quem anota a jogatina da Steam também.)
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public decimal DisplayHours => TotalHours > 0 ? TotalHours : (SteamPlaytimeMinutes ?? 0) / 60m;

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
    public static string Label(this GameStatus s) => s switch
    {
        GameStatus.QueroJogar => "Quero jogar",
        GameStatus.Jogando => "Jogando",
        GameStatus.Pausado => "Pausado",
        GameStatus.Zerado => "Zerado",
        GameStatus.Completo => "100%",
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

    public static string CssClass(this GameStatus s) => "st-" + s.ToString().ToLowerInvariant();
}
