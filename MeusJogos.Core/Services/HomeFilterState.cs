using MeusJogos.Models;

namespace MeusJogos.Services;

/// <summary>
/// Filtros da tela inicial. Singleton: sobrevive à navegação (abrir um jogo e voltar),
/// mas volta ao padrão quando o app é fechado.
/// </summary>
public class HomeFilterState
{
    public string Search { get; set; } = "";
    public GameStatus? Status { get; set; }
    public string Experience { get; set; } = "";
    public string Platform { get; set; } = "";
    public string Sort { get; set; } = "recentes";

    /// <summary>A tela inicial deve voltar pro topo em vez de restaurar a rolagem.</summary>
    public bool ScrollToTop { get; set; }

    /// <summary>Avisa a tela inicial (se estiver aberta) que os filtros foram limpos.</summary>
    public event Action? Cleared;

    /// <summary>Limpa busca e filtros (a ordenação escolhida continua).</summary>
    public void Clear()
    {
        Search = "";
        Status = null;
        Experience = "";
        Platform = "";
        ScrollToTop = true;
        Cleared?.Invoke();
    }
}
