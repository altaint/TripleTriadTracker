using System;
using System.Collections.Generic;
using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace TripleTriadTracker;

public class CardAcquisitionInfo
{
    public uint CardId { get; set; }
    public string AcquisitionText { get; set; } = string.Empty;
}

public class TriadCardRewardCollector
{
    private static TriadCardRewardCollector? instance;
    private readonly ISeStringEvaluator _seStringEvaluator;
    public Dictionary<uint, CardAcquisitionInfo> CardAcquisitions { get; } = new Dictionary<uint, CardAcquisitionInfo>();

    public TriadCardRewardCollector(ISeStringEvaluator seStringEvaluator)
    {
        _seStringEvaluator = seStringEvaluator;
    }

    public static TriadCardRewardCollector Get(ISeStringEvaluator evaluator) =>
        instance ??= new(evaluator);
    
    public bool LoadFromGameData(IDataManager dataManager)
    {
        try
        {
            var cardResidents = dataManager.GetExcelSheet<TripleTriadCardResident>();
            var cardObtains = dataManager.GetExcelSheet<TripleTriadCardObtain>();

            if (cardResidents == null || cardObtains == null)
                return false;

            foreach (var resident in cardResidents)
            {
                if (resident.RowId == 0)
                    continue;

                try
                {
                    var cardId = resident.RowId;
                    var acquisitionTypeId = resident.AcquisitionType.RowId;

                    if (acquisitionTypeId == 0)
                        continue;

                    if (!cardObtains.TryGetRow(acquisitionTypeId, out var obtainRow))
                        continue;

                    if (obtainRow.Text.RowId == 0)
                        continue;

                    try
                    {
                        var addonRow = obtainRow.Text.Value;
                        if (addonRow.RowId == 0)
                            continue;

                        string acquisitionText = _seStringEvaluator.EvaluateFromAddon(obtainRow.Text.RowId, [
                            resident.Acquisition.RowId, resident.Location.RowId
                        ]).ToString();
                        if (string.IsNullOrEmpty(acquisitionText))
                            continue;

                        CardAcquisitions[cardId] = new CardAcquisitionInfo
                        {
                            CardId = cardId,
                            AcquisitionText = acquisitionText
                        };
                    }
                    catch (Exception addonEx)
                    {
                        Plugin.Log.Debug($"Error accessing addon row for card {resident.RowId}: {addonEx.Message}");
                        continue;
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Log.Debug($"Error loading acquisition for card {resident.RowId}: {ex.Message}");
                }
            }

            Plugin.Log.Information($"Loaded {CardAcquisitions.Count} card acquisition sources");
        }
        catch (Exception ex)
        {
            Plugin.Log.Error($"Error loading card acquisitions: {ex.Message}");
            return false;
        }

        return true;
    }

    public string GetAcquisitionText(uint cardId)
    {
        return CardAcquisitions.TryGetValue(cardId, out var info) ? info.AcquisitionText : "Unknown";
    }
}
