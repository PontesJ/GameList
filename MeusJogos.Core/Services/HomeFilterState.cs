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
}
