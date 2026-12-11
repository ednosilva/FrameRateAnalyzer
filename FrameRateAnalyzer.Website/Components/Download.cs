using Microsoft.JSInterop;
using MudBlazor;

namespace FrameRateAnalyzer.Website.Components;

/// <summary>
/// Baixa texto como arquivo pelo navegador (função window.downloadFile, no index.html).
/// </summary>
public static class Download
{
    /// <summary>
    /// Baixa um CSV em UTF-8 com BOM, que faz o Excel reconhecer a codificação e mostrar os acentos certos.
    /// </summary>
    public static async Task SaveCsvAsync(IJSRuntime js, ISnackbar snackbar, string fileName, string csv)
    {
        try
        {
            await js.InvokeVoidAsync("downloadFile", fileName, "text/csv;charset=utf-8", "﻿" + csv);
        }
        catch (JSException ex)
        {
            snackbar.Add($"Não foi possível baixar o arquivo: {ex.Message}", Severity.Error);
        }
    }
}
