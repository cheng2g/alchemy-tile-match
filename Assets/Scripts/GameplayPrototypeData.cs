using System;

[Serializable]
public sealed class GameplayPrototypeLevelData
{
    public int levelId;
    public string levelName;
    public GameplayPrototypeTileData[] tiles;
}

[Serializable]
public sealed class GameplayPrototypeTileData
{
    public string id;
    public string herb;
    public int layer;
    public float x;
    public float y;
}
