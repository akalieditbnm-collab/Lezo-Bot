using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using LezoHub.Models;

namespace LezoHub.Services;

internal sealed class AccountStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string FilePath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LezoHub",
        "accounts.json");

    public List<HubAccount> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new List<HubAccount>();
            return JsonSerializer.Deserialize<List<HubAccount>>(File.ReadAllText(FilePath), JsonOptions)
                ?? new List<HubAccount>();
        }
        catch (Exception ex)
        {
            throw new InvalidDataException("Could not read the saved Hub accounts.", ex);
        }
    }

    public void Save(IReadOnlyCollection<HubAccount> accounts)
    {
        string directory = Path.GetDirectoryName(FilePath)!;
        Directory.CreateDirectory(directory);
        string temporaryPath = FilePath + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(accounts, JsonOptions));
        File.Move(temporaryPath, FilePath, overwrite: true);
    }
}
