namespace MeusJogos.Components.Ui;

/// <param name="Value">Valor guardado.</param>
/// <param name="Label">Texto na lista.</param>
/// <param name="ShortLabel">Texto no botão (opcional, quando o Label é comprido).</param>
/// <param name="Hint">Texto pequeno à direita na lista (opcional).</param>
public record PickerOption(string Value, string Label, string? ShortLabel = null, string? Hint = null);
