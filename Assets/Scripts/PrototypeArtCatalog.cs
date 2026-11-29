using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Alchemy Tile Match/Prototype Art Catalog")]
public sealed class PrototypeArtCatalog : ScriptableObject
{
    [Serializable]
    public sealed class Entry
    {
        public string key;
        public Texture2D texture;
    }

    [SerializeField] private Entry[] entries;
    private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

    public Sprite Get(string key)
    {
        if (string.IsNullOrEmpty(key)) return null;
        if (sprites.TryGetValue(key, out Sprite cached)) return cached;
        if (entries == null) return null;

        foreach (Entry entry in entries)
        {
            if (entry == null || entry.key != key || entry.texture == null) continue;
            Texture2D texture = entry.texture;
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f);
            sprite.name = key;
            sprites.Add(key, sprite);
            return sprite;
        }
        return null;
    }

    private void OnDisable()
    {
        foreach (Sprite sprite in sprites.Values)
            if (sprite != null) Destroy(sprite);
        sprites.Clear();
    }
}
