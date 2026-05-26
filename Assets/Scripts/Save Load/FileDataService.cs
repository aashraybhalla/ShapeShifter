using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class FileDataService : IDataService
{
    ISerializer serializer;
    string dataPath;
    string fileExtension;
    private CustomLogger logger;

    public FileDataService(ISerializer serializer, CustomLogger logger)
    {
        this.logger = logger;
        this.dataPath = Application.persistentDataPath;
        logger.Verbose(LogCategories.SaveSystem, "Data Path: " + dataPath);
        this.fileExtension = "json";
        this.serializer = serializer;
    }

    string GetPathToFile(string fileName)
    {
        return Path.Combine(dataPath, string.Concat(fileName, ".", fileExtension));
    }

    public void Save(GameData data, bool overwrite = true)
    {
        string fileLocation = GetPathToFile(data.name);

        if (!overwrite && File.Exists(fileLocation))
        {
            logger.Error(LogCategories.SaveSystem, $"The file '{data.name}.{fileExtension}' already exists and cannot be overwritten.");
            throw new IOException($"The file '{data.name}.{fileExtension}' already exists and cannot be overwritten.");
        }

        File.WriteAllText(fileLocation, serializer.Serialize(data));
    }

    public GameData Load(string name, out bool fileExists)
    {
        string fileLocation = GetPathToFile(name);

        fileExists = File.Exists(fileLocation);

        if (!fileExists)
        {
            return null;
        }

        return serializer.Deserialize<GameData>(File.ReadAllText(fileLocation));
    }

    public void Delete(string name)
    {
        string fileLocation = GetPathToFile(name);

        if (File.Exists(fileLocation))
        {
            logger.Info(LogCategories.SaveSystem, $"Deleting file: {fileLocation}");
            File.Delete(fileLocation);
        }
        else
        {
            logger.Warning(LogCategories.SaveSystem, $"File '{name}.{fileExtension}' does not exist.");
        }
    }

    public void DeleteAll()
    {
        foreach (string filePath in Directory.GetFiles(dataPath))
        {
            logger.Info(LogCategories.SaveSystem, $"Deleting file: {filePath}");
            File.Delete(filePath);
        }
    }

    public IEnumerable<string> ListSaves()
    {
        foreach (string path in Directory.EnumerateFiles(dataPath))
        {
            if (Path.GetExtension(path) == fileExtension)
            {
                yield return Path.GetFileNameWithoutExtension(path);
            }
        }
    }
}