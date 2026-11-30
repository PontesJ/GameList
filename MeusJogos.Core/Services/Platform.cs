namespace MeusJogos.Services;

/// <summary>Chaves das APIs, digitadas na tela de configurações.</summary>
public record AppSettings(
    string IgdbClientId = "",
    string IgdbClientSecret = "",
    string SteamApiKey = "",
    string SteamId = "")
{
    public bool IgdbConfigured => !string.IsNullOrWhiteSpace(IgdbClientId) && !string.IsNullOrWhiteSpace(IgdbClientSecret);
    public bool SteamConfigured => !string.IsNullOrWhiteSpace(SteamApiKey) && !string.IsNullOrWhiteSpace(SteamId);
}

/// <summary>Onde as chaves ficam guardadas. No app: SecureStorage do Android.</summary>
public interface ISettingsStore
{
    Task<AppSettings> GetAsync();
    Task SaveAsync(AppSettings settings);
}

/// <summary>Troca de arquivos com o celular (compartilhar / escolher arquivo).</summary>
public interface IFileExchange
{
    /// <summary>Abre o "Compartilhar" do Android com o arquivo (Drive, WhatsApp, Arquivos...).</summary>
    Task ShareTextFileAsync(string fileName, string content);

    /// <summary>Abre o seletor de arquivos e devolve o conteúdo, ou null se cancelar.</summary>
    Task<string?> PickTextFileAsync();
}
