namespace FrameRateAnalyzer.Infrastructure
{
    /// <summary>
    /// Modelo do JSON do CapFrameX. Qualquer campo pode faltar no arquivo, por isso tudo é anulável; quem lê
    /// (<see cref="FrameRateCaptureReader.ReadFile"/>) garante que <see cref="Info"/> e alguma run válida existem.
    /// </summary>
    public class CapFrameXData
    {
        public string? Hash { get; set; }

        public CaptureInfo? Info { get; set; }

        public List<CaptureRun?>? Runs { get; set; }

        /// <summary>
        /// Nome do arquivo de onde os dados vieram. Não vem do JSON; é preenchido na leitura.
        /// </summary>
        public string FileName { get; set; } = string.Empty;
    }

    public class CaptureInfo
    {
        public string? AppVersion { get; set; }

        public string? Id { get; set; }

        public string? Processor { get; set; }

        public string? GameName { get; set; }

        public string? ProcessName { get; set; }

        public DateTime CreationDate { get; set; }

        public string? Motherboard { get; set; }

        public string? OS { get; set; }

        public string? SystemRam { get; set; }

        public string? BaseDriverVersion { get; set; }

        public string? GPUDriverVersion { get; set; }

        public string? DriverPackage { get; set; }

        public string? GPU { get; set; }

        public int? GPUCount { get; set; }

        public double? GpuCoreClock { get; set; }

        public double? GpuMemoryClock { get; set; }

        public string? Comment { get; set; }

        public string? ApiInfo { get; set; }

        public string? ResizableBar { get; set; }

        public string? WinGameMode { get; set; }

        public string? HAGS { get; set; }

        public string? PresentationMode { get; set; }

        public string? ResolutionInfo { get; set; }
    }

    public class CaptureRun
    {
        public string? Hash { get; set; }

        public string? PresentMonRuntime { get; set; }

        public CaptureData? CaptureData { get; set; }
    }

    public class CaptureData
    {
        public List<double>? MsBetweenPresents { get; set; }
    }
}
