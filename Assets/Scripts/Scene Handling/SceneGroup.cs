using System;
using System.Collections.Generic;
using System.Linq;
using Eflatun.SceneReference;

[Serializable]
public class SceneGroup
{
    public string groupName = "New Scene Group";
    public List<SceneData> scenes;

    public string FindSceneNameByType(SceneType sceneType)
    {
        return scenes.FirstOrDefault(scene => scene.sceneType == sceneType)?.reference.Name;
    }

    public bool HasSceneDataByType(SceneType sceneType)
    {
        return scenes.Any(scene => scene.sceneType == sceneType);
    }
    // Override ToString to print the SceneGroup details
    public override string ToString()
    {
        var sceneDescriptions = scenes.Select(scene => scene.ToString()).ToArray();
        string scenesInfo = string.Join("\n", sceneDescriptions);
        return $"SceneGroup: {groupName}\nScenes:\n{scenesInfo}";
    }
}

[Serializable]
public class SceneData
{
    public SceneReference reference;
    public string Name => reference.Name;
    public SceneType sceneType;
    // Override ToString to print SceneData details
    public override string ToString()
    {
        return $"SceneData - Name: {Name}, Type: {sceneType}";
    }
}

public enum SceneType { ActiveScene, MainMenu, UserInterface, HUD, Cinematic, Environment, Tooling }



