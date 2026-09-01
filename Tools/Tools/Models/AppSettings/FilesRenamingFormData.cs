namespace Tools.Models.AppSettings;

internal class FilesRenamingFormData
{
    public string InputFolderPath { get; set; } = string.Empty;
    public string OutputFileName { get; set; } = string.Empty;
    public string OutputFileDescription { get; set; } = string.Empty;

    // Options
    public bool ShouldKeepOriginalFileNameAndOnlyAppendFileDescription { get; set; } = false;
    public bool ShouldIncludeTimeStampInTheFileName { get; set; } = true;
    public string TimeStampStringFormat { get; set; } = string.Empty;
    public bool ShouldIncludeIndex { get; set; } = true;
    public int TotalIndexDigits { get; set; } = 3;
    public bool ShouldIncludeNestedFilesWithNameAndDescriptionDefinedBTheirParentFolder { get; set; } = false;

    public bool ShouldOrderFilesByName { get; set; } = false;
    public bool ShouldOrderFilesByLastModifiedDate { get; set; } = false;
    public bool ShouldOrderFilesByCreationDate { get; set; } = false;
    public bool ShouldNotOrderFiles { get; set; } = true;
}
