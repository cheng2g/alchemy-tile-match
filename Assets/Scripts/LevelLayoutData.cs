using System;

[Serializable]
public class LevelLayoutData
{
    public int levelId;
    public string levelName;
    public TileLayoutData[] tiles;
}

[Serializable]
public class TileLayoutData
{
    public int herb;
    public float x;
    public float y;
    public int layer;
}