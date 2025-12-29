using Microsoft.VisualBasic.FileIO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace PhotoCardImporter.Services;

public sealed class DeleteService
{
    private readonly ILogger _logger;

    public DeleteService(ILogger logger)
    {
        _logger = logger;
    }

    public Task<(int Deleted, List<string> Errors)> DeleteFilesAsync(IReadOnlyList<string> paths, bool recycleBinPreferred, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            var deleted = 0;
            var errors = new List<string>();

            foreach (var path in paths)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    if (!File.Exists(path))
                        continue;

                    if (recycleBinPreferred)
                    {
                        try
                        {
                            FileSystem.DeleteFile(path, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
                        }
                        catch
                        {
                            // Fallback to permanent delete if recycle bin is unavailable (e.g., some removable devices).
                            File.Delete(path);
                        }
                    }
                    else
                    {
                        File.Delete(path);
                    }

                    deleted++;
                }
                catch (Exception ex)
                {
                    _logger.Error($"Failed to delete '{path}'.", ex);
                    errors.Add($"{path}: {ex.Message}");
                }
            }

            return (deleted, errors);
        }, cancellationToken);
    }
}
