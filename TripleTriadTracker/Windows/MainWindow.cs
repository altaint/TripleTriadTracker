using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Interface.Windowing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace TripleTriadTracker.Windows;

public class MainWindow : Window, IDisposable
{
    private readonly Plugin _plugin;
    private readonly TripleTriadCardManager _cardManager;
    private int _currentPage;
    private FilterMode _currentFilter = FilterMode.All;
    private const float CardWidth = 140f;
    private const float CardHeight = 180f;
    private const float CardSpacing = 8f;

    public MainWindow(Plugin plugin) : base("Triple Triad Collection Tracker##TripleTriad")
    {
        _plugin = plugin;
        _cardManager = new TripleTriadCardManager(Plugin.DataManager, Plugin.UnlockState, Plugin.SeStringEvaluator);

        Flags |= ImGuiWindowFlags.NoScrollbar;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(400, 400),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue)
        };
    }

    public void Dispose() { }

    public override void Draw()
    {
        using (var tabBar = ImRaii.TabBar("##TripleTriadTabs"))
        {
            if (tabBar.Success)
            {
                DrawCollectionTab();
            }
        }
    }

    private void DrawCollectionTab()
    {
        using (var tabItem = ImRaii.TabItem("Collection"))
        {
            if (!tabItem.Success) return;

            ImGui.Text("Filter:");
            ImGui.SameLine();

            if (ImGui.RadioButton("All##filter", _currentFilter == FilterMode.All))
            {
                _currentFilter = FilterMode.All;
                _currentPage = 0;
            }

            ImGui.SameLine();
            if (ImGui.RadioButton("Collected##filter", _currentFilter == FilterMode.Collected))
            {
                _currentFilter = FilterMode.Collected;
                _currentPage = 0;
            }

            ImGui.SameLine();
            if (ImGui.RadioButton("Uncollected##filter", _currentFilter == FilterMode.Uncollected))
            {
                _currentFilter = FilterMode.Uncollected;
                _currentPage = 0;
            }

            ImGui.Separator();

            var allCards = _cardManager.GetAllCards();
            var filteredCards = FilterCards(allCards);
            
            var collectedCount = allCards.Count(c => c.IsUnlockedInGame);
            ImGui.Text($"Collection Progress: {collectedCount} / {allCards.Count}");

            ImGui.Separator();

            DrawCardGrid(filteredCards);
        }
    }

    private List<CardData> FilterCards(List<CardData> cards)
    {
        return _currentFilter switch
        {
            FilterMode.Collected => cards.Where(c => c.IsUnlockedInGame).ToList(),
            FilterMode.Uncollected => cards.Where(c => !c.IsUnlockedInGame).ToList(),
            _ => cards
        };
    }

    private void DrawCardGrid(List<CardData> filteredCards)
    {
        if (filteredCards.Count == 0)
        {
            ImGui.TextWrapped("No cards to display for this filter.");
            return;
        }

        var availableWidth = ImGui.GetContentRegionAvail().X;
        var availableHeight = ImGui.GetContentRegionAvail().Y - 50;

        var cardsPerRow = Math.Max(1, (int)((availableWidth + CardSpacing) / (CardWidth + CardSpacing)));
        var rowsPerPage = Math.Max(1, (int)((availableHeight + CardSpacing) / (CardHeight + CardSpacing)));
        var cardsPerPage = cardsPerRow * rowsPerPage;

        var startIdx = _currentPage * cardsPerPage;
        var pageCards = filteredCards.Skip(startIdx).Take(cardsPerPage).ToList();

        using (var child = ImRaii.Child("CardGridChild", new Vector2(0, availableHeight), false))
        {
            if (child.Success)
            {
                var startCursorX = ImGui.GetCursorScreenPos().X;
                var currentRowStartY = ImGui.GetCursorScreenPos().Y;

                for (int i = 0; i < pageCards.Count; i++)
                {
                    var card = pageCards[i];
                    var isCollected = card.IsUnlockedInGame;

                    DrawCard(card, isCollected);

                    if ((i + 1) % cardsPerRow == 0 && i < pageCards.Count - 1)
                    {
                        currentRowStartY += CardHeight + CardSpacing;
                        ImGui.SetCursorScreenPos(new Vector2(startCursorX, currentRowStartY));
                    }
                    else if (i < pageCards.Count - 1)
                    {
                        var nextX = ImGui.GetCursorScreenPos().X + CardSpacing;
                        var currentY = ImGui.GetCursorScreenPos().Y;
                        ImGui.SetCursorScreenPos(new Vector2(nextX, currentY));
                    }
                }
            }
        }

        DrawPagination(filteredCards, cardsPerPage);
    }

    private void DrawCard(CardData card, bool isCollected)
    {
        var cursorPos = ImGui.GetCursorScreenPos();
        var drawList = ImGui.GetWindowDrawList();

        var bgColor = isCollected 
            ? ImGui.GetColorU32(new Vector4(0.15f, 0.15f, 0.15f, 0.95f))
            : ImGui.GetColorU32(new Vector4(0.05f, 0.05f, 0.05f, 0.95f));

        drawList.AddRectFilled(cursorPos, cursorPos + new Vector2(CardWidth, CardHeight), bgColor, 8);
        drawList.AddRect(cursorPos, cursorPos + new Vector2(CardWidth, CardHeight), ImGui.GetColorU32(new Vector4(0.3f, 0.3f, 0.3f, 1)), 8, 0, 1.5f);

        var headerHeight = 50f;
        var headerBgColor = ImGui.GetColorU32(new Vector4(0, 0, 0, 0.6f));
        drawList.AddRectFilled(cursorPos, cursorPos + new Vector2(CardWidth, headerHeight), headerBgColor);

        var idText = $"#{card.Id}";
        var idSize = ImGui.CalcTextSize(idText);
        var idPosX = cursorPos.X + (CardWidth - idSize.X) / 2;
        drawList.AddText(new Vector2(idPosX, cursorPos.Y + 3), ImGui.GetColorU32(ImGuiCol.Text), idText);

        var wrappedName = WrapText(card.Name, CardWidth - 10);
        var maxLinesInHeader = 2;
        var displayLines = wrappedName.Take(maxLinesInHeader).ToList();
        
        var nameStartY = cursorPos.Y + 18;
        foreach (var nameLine in displayLines)
        {
            var nameSize = ImGui.CalcTextSize(nameLine);
            var namePosX = cursorPos.X + (CardWidth - nameSize.X) / 2;
            drawList.AddText(new Vector2(namePosX, nameStartY), ImGui.GetColorU32(ImGuiCol.Text), nameLine);
            nameStartY += ImGui.GetTextLineHeight();
        }

        var imageAreaStart = cursorPos + new Vector2(6, headerHeight + 4);
        var imageAreaEnd = imageAreaStart + new Vector2(CardWidth - 12, CardHeight - headerHeight - 10);
        var imageAreaSize = imageAreaEnd - imageAreaStart;

        var borderColor = ImGui.GetColorU32(new Vector4(0.9f, 0.7f, 0.2f, isCollected ? 1f : 0.4f));
        drawList.AddRect(imageAreaStart, imageAreaEnd, borderColor, 6, 0, 2.5f);

        var innerFrameColor = ImGui.GetColorU32(new Vector4(0.1f, 0.1f, 0.1f, 1));
        drawList.AddRectFilled(imageAreaStart + new Vector2(2, 2), imageAreaEnd - new Vector2(2, 2), innerFrameColor, 4);

        try
        {
            var cardTexture = Plugin.TextureProvider.GetFromGameIcon(new Dalamud.Interface.Textures.GameIconLookup(card.IconId)).GetWrapOrEmpty();
            if (cardTexture != null && cardTexture.Handle != nint.Zero)
            {
                const float cardAspectRatio = 208f / 256f;
                var availableWidth = imageAreaSize.X - 4;
                var availableHeight = imageAreaSize.Y - 4;

                var scaledWidth = availableHeight * cardAspectRatio;
                var scaledHeight = availableHeight;

                if (scaledWidth > availableWidth)
                {
                    scaledWidth = availableWidth;
                    scaledHeight = availableWidth / cardAspectRatio;
                }

                var offsetX = (availableWidth - scaledWidth) / 2;
                var offsetY = (availableHeight - scaledHeight) / 2;

                var imagePos = imageAreaStart + new Vector2(2 + offsetX, 2 + offsetY);
                var imageEnd = imagePos + new Vector2(scaledWidth, scaledHeight);

                drawList.AddImage(cardTexture.Handle, imagePos, imageEnd);
            }
            else
            {
                var placeholderText = "Card\nArtwork";
                var textLines = placeholderText.Split('\n');
                var totalTextHeight = textLines.Length * ImGui.GetTextLineHeight();
                var startY = imageAreaStart.Y + (imageAreaSize.Y - totalTextHeight) / 2;

                foreach (var line in textLines)
                {
                    var lineSize = ImGui.CalcTextSize(line);
                    var lineX = imageAreaStart.X + (imageAreaSize.X - lineSize.X) / 2;
                    drawList.AddText(new Vector2(lineX, startY), ImGui.GetColorU32(new Vector4(0.5f, 0.5f, 0.5f, 0.5f)), line);
                    startY += ImGui.GetTextLineHeight();
                }
            }
        }
        catch
        {
            var placeholderText = "Card\nArtwork";
            var textLines = placeholderText.Split('\n');
            var totalTextHeight = textLines.Length * ImGui.GetTextLineHeight();
            var startY = imageAreaStart.Y + (imageAreaSize.Y - totalTextHeight) / 2;

            foreach (var line in textLines)
            {
                var lineSize = ImGui.CalcTextSize(line);
                var lineX = imageAreaStart.X + (imageAreaSize.X - lineSize.X) / 2;
                drawList.AddText(new Vector2(lineX, startY), ImGui.GetColorU32(new Vector4(0.5f, 0.5f, 0.5f, 0.5f)), line);
                startY += ImGui.GetTextLineHeight();
            }
        }

        var checkmarkPos = imageAreaStart + new Vector2(4, 4);

        ImGui.PushFont(UiBuilder.IconFont);
        if (isCollected)
        {
            var checkIcon = FontAwesomeIcon.Check.ToIconString();
            drawList.AddText(checkmarkPos, ImGui.GetColorU32(new Vector4(0.2f, 0.8f, 0.2f, 1f)), checkIcon);
        }
        else
        {
            var xIcon = FontAwesomeIcon.Times.ToIconString();
            drawList.AddText(checkmarkPos, ImGui.GetColorU32(new Vector4(0.8f, 0.2f, 0.2f, 1f)), xIcon);
        }
        ImGui.PopFont();

        ImGui.SetCursorScreenPos(cursorPos);
        ImGui.InvisibleButton($"##card_hover_{card.Id}", new Vector2(CardWidth, CardHeight), ImGuiButtonFlags.None);
        if (ImGui.IsItemHovered())
        {
            ImGui.SetNextWindowSizeConstraints(
                new Vector2(300, 0),
                new Vector2(400, 500)
            );

            ImGui.BeginTooltip();
            ImGui.Text($"{card.Name}");
            ImGui.Text($"Card #{card.Id}");
            ImGui.Separator();

            if (isCollected)
            {
                ImGui.PushFont(UiBuilder.IconFont);
                ImGui.Text(FontAwesomeIcon.Check.ToIconString());
                ImGui.PopFont();
                ImGui.SameLine();
                ImGui.Text("Collected");
            }
            else
            {
                ImGui.PushFont(UiBuilder.IconFont);
                ImGui.Text(FontAwesomeIcon.Times.ToIconString());
                ImGui.PopFont();
                ImGui.SameLine();
                ImGui.Text("Not Collected");
            }

            ImGui.Separator();

            ImGui.PushTextWrapPos(ImGui.GetFontSize() * 35.0f);
            ImGui.TextWrapped(card.AcquisitionText);
            ImGui.PopTextWrapPos();

            ImGui.EndTooltip();
        }
        ImGui.SetCursorScreenPos(cursorPos + new Vector2(CardWidth, 0));
    }

    private List<string> WrapText(string text, float maxWidth)
    {
        var lines = new List<string>();
        var words = text.Split(' ');
        var currentLine = "";

        foreach (var word in words)
        {
            var testLine = string.IsNullOrEmpty(currentLine) ? word : currentLine + " " + word;
            var textSize = ImGui.CalcTextSize(testLine);

            if (textSize.X > maxWidth && !string.IsNullOrEmpty(currentLine))
            {
                lines.Add(currentLine);
                currentLine = word;
            }
            else
            {
                currentLine = testLine;
            }
        }

        if (!string.IsNullOrEmpty(currentLine))
        {
            lines.Add(currentLine);
        }

        return lines.Count == 0 ? new List<string> { text } : lines;
    }

    private void DrawPagination(List<CardData> filteredCards, int cardsPerPage)
    {
        var totalPages = (filteredCards.Count + cardsPerPage - 1) / cardsPerPage;
        
        if (totalPages <= 1)
            return;

        ImGui.Separator();
        
        if (ImGui.Button("< Previous##page") && _currentPage > 0)
        {
            _currentPage--;
        }

        ImGui.SameLine();
        ImGui.Text($"Page {_currentPage + 1} / {totalPages}");
        ImGui.SameLine();

        if (ImGui.Button("Next >##page") && _currentPage < totalPages - 1)
        {
            _currentPage++;
        }
    }
}
