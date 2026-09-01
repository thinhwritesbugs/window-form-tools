using System.Text;
using System.Text.RegularExpressions;
using TL;
using Tools.Models.FilesRenaming;

namespace Tools.Services.FilesRenaming;

internal class FilesRenamingService : IFilesRenamingService
{
    private static readonly Regex FolderPattern = new(@"^(?<name>[^_]+)_(?<description>.+)$");

    public async Task StartAsync(Request request, IProgress<string>? progress = null)
    {
        ValidateRequest(request);

        // Rename all the files in the source folder
        RenameFiles(request, progress);

        if (request
            .Options
            .ShouldIncludeNestedFilesWithNameAndDescriptionDefinedBTheirParentFolder)
        {
            // Rename all the files in the sub folders
            var subFolderPaths = Directory.EnumerateDirectories(
                request.InputFolderPath, "*", SearchOption.AllDirectories);

            foreach (var subFolderPath in subFolderPaths)
            {
                var subFolderName = new DirectoryInfo(subFolderPath).Name;
                var folderPatternMatch = FolderPattern.Match(subFolderName);

                // Output file name will be the sub folder name
                var subOutputFileName = subFolderName;
                var subOutputFileDescription = "";

                // If we found a match of <file name>_<file description>,
                // we will use the file name and description instead of the folder name
                if (folderPatternMatch.Success)
                {
                    subOutputFileName = folderPatternMatch.Groups["name"].Value;
                    subOutputFileDescription = folderPatternMatch.Groups["description"].Value;
                }

                var subRequest = new Request
                {
                    InputFolderPath = subFolderPath,
                    OutputFileName = subOutputFileName,
                    OutputFileDescription = subOutputFileDescription,
                    // Reuse the same options as the parent request
                    Options = request.Options
                };

                RenameFiles(subRequest, progress);
            }
        }

        progress?.Report($"All files have been renamed.{Environment.NewLine}");
    }

    private static void RenameFiles(Request request, IProgress<string>? progress)
    {
        FileInfo[] files = GetFiles(request.InputFolderPath, request.Options);

        for (int index = 0; index < files.Length; index++)
        {
            progress?.Report($"Renaming file {files[index].Name} to ");

            StringBuilder newFileName = new($"");

            // If the user wants to keep the source file name, that means all the file names are already unique
            if (request.Options.ShouldKeepOriginalFileNameAndOnlyAppendFileDescription)
            {
                string sourceFileName = Path.GetFileNameWithoutExtension(files[index].Name);
                newFileName.Append($"{sourceFileName}");
            }
            else
            {
                // Else, we must include the timestamp or index before adding the file description
                newFileName.Append($"{request.OutputFileName}");

                // Timestamp
                if (request.Options.ShouldIncludeTimeStampInTheFileName)
                {
                    newFileName.Append($"_{DateTime.Now.ToString(request.Options.TimeStampStringFormat)}");
                }

                // index
                if (request.Options.ShouldIncludeIndex)
                {
                    newFileName.Append($"_{(index + 1).ToString().PadLeft(request.Options.TotalIndexDigits, '0')}");
                }

            }

            // File description
            if (!string.IsNullOrWhiteSpace(request.OutputFileDescription))
            {
                newFileName.Append($"_{request.OutputFileDescription}");
            }

            // File extension
            newFileName.Append($"{files[index].Extension}");

            progress?.Report($"{newFileName} -> ");

            string newFilePath = Path.Combine(request.InputFolderPath, newFileName.ToString());

            // Rename the file
            File.Move(files[index].FullName, newFilePath);
            progress?.Report($"Done.{Environment.NewLine}");
        }
    }

    private static FileInfo[] GetFiles(string inputFolderPath, Options options)
    {
        var files = new DirectoryInfo(inputFolderPath).GetFiles();

        return options.ShouldOrderFilesByName
            ? [.. files
            .Select(file =>
            {
                // Get the filename without the extension.
                // Example: "file 10.txt" -> "file 10"
                var name = Path.GetFileNameWithoutExtension(file.Name);

                // Look for a number at the end of the filename.
                // Example:
                // "file 10" -> finds "10"
                // "file"    -> finds nothing
                var match = Regex.Match(name, @"(\d+)$");

                // If there is a number, use it.
                // Otherwise, treat the file as number 0.
                var number = match.Success
                    ? int.Parse(match.Value)
                    : 0;

                // Remove the trailing number to get the text portion.
                // Example:
                // "file 10" -> "file"
                // "file"    -> "file"
                var text = match.Success
                    ? name[..match.Index].Trim()
                    : name;

                return new
                {
                    File = file,
                    Text = text,
                    Number = number
                };
            })
            // First sort by the text portion.
            .OrderBy(x => x.Text)

            // Then sort numerically instead of alphabetically.
            .ThenBy(x => x.Number)

            // Return the original FileInfo objects.
            .Select(x => x.File)]
            : options.ShouldOrderFilesByLastModifiedDate
            ? [.. files.OrderBy(f => f.LastWriteTime)]
            : options.ShouldOrderFilesByCreationDate
            ? [.. files.OrderBy(f => f.CreationTime)]
            : files ?? [];
    }

    private static void ValidateRequest(Request request)
    {
        if (string.IsNullOrWhiteSpace(request.InputFolderPath) 
            || !Directory.Exists(request.InputFolderPath))
        {
            throw new DirectoryNotFoundException("Error! Invalid input folder path.");
        }

        if (string.IsNullOrWhiteSpace(request.OutputFileName)
            && (request.Options.ShouldKeepOriginalFileNameAndOnlyAppendFileDescription == false
            || request.Options.ShouldIncludeNestedFilesWithNameAndDescriptionDefinedBTheirParentFolder == false))
        {
            throw new FileNotFoundException("Error! File name can't be empty.");
        }

        if (request.Options.ShouldIncludeTimeStampInTheFileName
            && string.IsNullOrWhiteSpace(request.Options.TimeStampStringFormat))
        {
            throw new InvalidDataException("Error! Timestamp string format can't be empty");
        }
    }
}
