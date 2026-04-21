using System.ComponentModel.DataAnnotations;

namespace DocumentProcessor.Api.Contracts;

/// <summary>Body of POST /process/start.</summary>
public sealed class StartProcessRequest
{
    /// <summary>Absolute or relative path to the folder containing .txt files to analyze.</summary>
    [Required(AllowEmptyStrings = false, ErrorMessage = "folderPath is required.")]
    public string FolderPath { get; set; } = string.Empty;

    /// <summary>How many files to load and analyze per batch. Defaults to 5.</summary>
    [Range(1, 1000, ErrorMessage = "batchSize must be between 1 and 1000.")]
    public int BatchSize { get; set; } = 5;
}
