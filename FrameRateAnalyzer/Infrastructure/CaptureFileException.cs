namespace FrameRateAnalyzer.Infrastructure;

/// <summary>
/// Por que um arquivo não pôde ser carregado.
/// </summary>
public enum CaptureFileError
{
    /// <summary>
    /// O arquivo não pôde ser lido (por exemplo, maior que o limite do site).
    /// </summary>
    ReadFailed,

    /// <summary>
    /// O conteúdo não é um JSON válido.
    /// </summary>
    InvalidJson,

    /// <summary>
    /// É um JSON, mas sem os dados do sistema (<see cref="CapFrameXData.Info"/>) que o CapFrameX grava.
    /// </summary>
    NotCapFrameX,

    /// <summary>
    /// Nenhuma run tem hash e frametimes.
    /// </summary>
    NoValidRuns
}

/// <summary>
/// Erro ao ler um arquivo do CapFrameX. A mensagem é para quem depura; a interface monta o próprio texto a partir de
/// <see cref="FileName"/> e <see cref="Error"/>.
/// </summary>
public sealed class CaptureFileException(string fileName, CaptureFileError error, string message, Exception? innerException = null)
    : InvalidOperationException(message, innerException)
{
    public string FileName { get; } = fileName;

    public CaptureFileError Error { get; } = error;
}
