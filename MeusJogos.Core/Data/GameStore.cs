using System.Text.Json;
using System.Text.Json.Serialization;
using MeusJogos.Models;

namespace MeusJogos.Data;

/// <summary>
/// Guarda tudo num arquivo JSON dentro da pasta privada do app.
/// Para uso de uma pessoa só é mais que suficiente (centenas de jogos = poucos KB).
/// Backup: exportar/importar pela tela de configurações.
/// </summary>
public class GameStore
{
    private readonly string _path;
    private readonly Lock _lock = new();
    private List<Game> _games;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public GameStore(string filePath)
    {
        _path = filePath;
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        _games = File.Exists(_path)
            ? JsonSerializer.Deserialize<List<Game>>(File.ReadAllText(_path), JsonOpts) ?? []
            : [];
    }

    public int Count { get { lock (_lock) return _games.Count; } }

    /// <summary>Devolve cópias, pra tela poder editar sem mexer no estado até salvar.</summary>
    public List<Game> GetAll()
    {
        lock (_lock) return _games.Select(Clone).ToList();
    }

    public Game? Get(Guid id)
    {
        lock (_lock)
        {
            var g = _games.FirstOrDefault(x => x.Id == id);
            return g is null ? null : Clone(g);
        }
    }

    public bool ExistsIgdb(int igdbId)
    {
        lock (_lock) return _games.Any(g => g.IgdbId == igdbId);
    }

    /// <param name="touch">Atualiza o UpdatedAt (ordem "Recentes"). Falso em atualizações automáticas.</param>
    public void Save(Game game, bool touch = true)
    {
        lock (_lock)
        {
            if (touch) game.UpdatedAt = DateTime.Now;
            var idx = _games.FindIndex(x => x.Id == game.Id);
            if (idx >= 0) _games[idx] = Clone(game);
            else _games.Add(Clone(game));
            Persist();
        }
    }

    public void Delete(Guid id)
    {
        lock (_lock)
        {
            _games.RemoveAll(x => x.Id == id);
            Persist();
        }
    }

    // ---------- Backup ----------

    public string ExportJson()
    {
        lock (_lock) return JsonSerializer.Serialize(_games, JsonOpts);
    }

    /// <summary>Lê um backup sem aplicar. Lança exceção com mensagem amigável se o arquivo não servir.</summary>
    public static List<Game> ParseBackup(string json)
    {
        List<Game>? games;
        try { games = JsonSerializer.Deserialize<List<Game>>(json, JsonOpts); }
        catch (JsonException) { throw new InvalidOperationException("Esse arquivo não é um backup válido do Meus Jogos."); }
        if (games is null || games.Any(g => g.Id == Guid.Empty || string.IsNullOrWhiteSpace(g.Title)))
            throw new InvalidOperationException("Esse arquivo não é um backup válido do Meus Jogos.");
        return games;
    }

    /// <summary>
    /// Substitui tudo pelo backup. Antes guarda o estado atual em "jogos.antes-da-importacao.json"
    /// na mesma pasta, por segurança.
    /// </summary>
    public void ReplaceAll(List<Game> games)
    {
        lock (_lock)
        {
            if (File.Exists(_path))
                File.Copy(_path, Path.Combine(Path.GetDirectoryName(_path)!, "jogos.antes-da-importacao.json"), overwrite: true);
            _games = games.Select(Clone).ToList();
            Persist();
        }
    }

    private void Persist()
    {
        // Escreve num temporário e troca, pra não corromper o arquivo se cair no meio.
        var tmp = _path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(_games, JsonOpts));
        File.Move(tmp, _path, overwrite: true);
    }

    private static Game Clone(Game g) =>
        JsonSerializer.Deserialize<Game>(JsonSerializer.Serialize(g, JsonOpts), JsonOpts)!;
}
