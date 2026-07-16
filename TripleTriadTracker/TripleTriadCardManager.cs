using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace TripleTriadTracker;

public class CardData
{
    public uint Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsUnlockedInGame { get; set; }
    public uint IconId { get; set; }
    public string AcquisitionText { get; set; } = "Unknown";
}

public class TripleTriadCardManager
{
    private readonly IDataManager _dataManager;
    private readonly IUnlockState _unlockState;
    private readonly ISeStringEvaluator _seStringEvaluator;

    private List<CardData>? _cachedCards;

    public TripleTriadCardManager(IDataManager dataManager, IUnlockState unlockState, ISeStringEvaluator seStringEvaluator)
    {
        _dataManager = dataManager;
        _unlockState = unlockState;
        _seStringEvaluator = seStringEvaluator;

        var collector = TriadCardRewardCollector.Get(_seStringEvaluator); 
        collector.LoadFromGameData(dataManager);
    }

    public List<CardData> GetAllCards()
    {
        if (_cachedCards != null)
            return _cachedCards;

        _cachedCards = new List<CardData>();
        var collector = TriadCardRewardCollector.Get(_seStringEvaluator); 

        try
        {
            var cardSheet = _dataManager.GetExcelSheet<TripleTriadCard>();

            if (cardSheet != null)
            {
                foreach (var card in cardSheet)
                {
                    var cardName = card.Name.ToString();

                    if (card.RowId > 0 && !string.IsNullOrEmpty(cardName))
                    {
                        var isUnlocked = _unlockState.IsTripleTriadCardUnlocked(card);
                        var iconId = 87000 + card.RowId;
                        var acquisitionText = collector.GetAcquisitionText(card.RowId);

                        _cachedCards.Add(new CardData
                        {
                            Id = card.RowId,
                            Name = cardName,
                            IsUnlockedInGame = isUnlocked,
                            IconId = iconId,
                            AcquisitionText = acquisitionText
                        });
                    }
                }
            }

            Plugin.Log.Information($"Successfully loaded {_cachedCards.Count} cards from Lumina");
        }
        catch (Exception ex)
        {
            Plugin.Log.Error($"Failed to load Triple Triad cards: {ex.Message}");
            for (uint i = 1; i <= 144; i++)
            {
                _cachedCards.Add(new CardData
                {
                    Id = i,
                    Name = $"Card {i}",
                    IsUnlockedInGame = false,
                    IconId = 87000 + i
                });
            }
        }

        return _cachedCards;
    }

    public CardData? GetCard(uint cardId)
    {
        return GetAllCards().FirstOrDefault(c => c.Id == cardId);
    }

    public int GetTotalCardCount()
    {
        return GetAllCards().Count;
    }

    public void ClearCache()
    {
        _cachedCards = null;
    }
}
