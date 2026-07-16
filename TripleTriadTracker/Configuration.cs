using Dalamud.Configuration;
using System;
using System.Collections.Generic;

namespace TripleTriadTracker;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 0;

    public bool IsConfigWindowMovable { get; set; } = true;    
    public Dictionary<uint, bool> CollectedCards { get; set; } = new();
    public FilterMode CurrentFilter { get; set; } = FilterMode.All;

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
    
    public bool IsCardCollected(uint cardId) => CollectedCards.TryGetValue(cardId, out var collected) && collected;
    
    public void SetCardCollected(uint cardId, bool collected)
    {
        CollectedCards[cardId] = collected;
        Save();
    }
}

[Serializable]
public enum FilterMode
{
    All,
    Collected,
    Uncollected
}
