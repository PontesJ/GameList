using MeusJogos.Services;

namespace MeusJogos.Mobile.Services;

public class MauiFileExchange : IFileExchange
{
    public async Task ShareTextFileAsync(string fileName, string content)
    {
        // O arquivo precisa estar no cache do app pra ser compartilhado.
        var path = Path.Combine(FileSystem.CacheDirectory, fileName);
        await File.WriteAllTextAsync(path, content);

        await MainThread.InvokeOnMainThreadAsync(() =>
            Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Exportar backup do Meus Jogos",
                File = new ShareFile(path, "application/json")
            }));
    }

    public async Task<string?> PickTextFileAsync()
    {
        // Sem filtro de tipo: alguns gerenciadores de arquivo não reconhecem .json.
        // O conteúdo é validado depois.
        var file = await MainThread.InvokeOnMainThreadAsync(() =>
            FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Escolha o backup (.json)" }));
        if (file is null) return null;

        await using var stream = await file.OpenReadAsync();
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }
}
