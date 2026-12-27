using System.Numerics;
using AethertekUI;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using footballer.Models;

namespace footballer.Windows;

public sealed partial class MainWindow
{
    private void DrawPresentation(Configuration cfg, int scalePercent, IReadOnlyList<FootShowcaseCard> cards)
    {
        var s = MaterialTheme.Metrics.Scale;
        var start = ImGui.GetCursorScreenPos();
        DrawPresentationHeader();
        ImGui.SetCursorScreenPos(new Vector2(start.X, ImGui.GetItemRectMax().Y + 10 * s));
        ImGui.BeginGroup();
        DrawNormalToolbar(cfg, scalePercent);
        ImGui.EndGroup();
        ImGui.SetCursorScreenPos(new Vector2(start.X, ImGui.GetItemRectMax().Y + 10 * s));
        DrawPresentationStatus(cfg, cards);
        var statusBottom = ImGui.GetItemRectMax().Y;

        if (cards.Count == 0)
        {
            ImGui.SetCursorScreenPos(new Vector2(start.X, statusBottom + FootballerPresentation.RegionGap * s));
            UiGui.TextWrapped("No local player or party members are available yet, so there is nothing to render in the live showcase.");
            if (MaterialTheme.Current.IsLcars) MaterialLcars.Footer(PluginInfo.DisplayName);
            return;
        }

        var lcars = MaterialTheme.Current.IsLcars;
        ImGui.SetCursorScreenPos(new Vector2(start.X, statusBottom + FootballerPresentation.RegionGap * s));
        var footer = lcars ? ImGui.GetFrameHeightWithSpacing() : 0;
        var listHeight = Math.Max((FootballerPresentation.Compact ? 96 : 118) * s, ImGui.GetContentRegionAvail().Y - footer);
        using (var rows = new MaterialStyleScope())
        {
            rows.Style(ImGuiStyleVar.CellPadding, new Vector2(0, 4 * s));
            if (ImGui.BeginTable("FootballerFootShowcaseTable", 1, ImGuiTableFlags.ScrollY | ImGuiTableFlags.NoPadOuterX, new Vector2(0, listHeight)))
            {
                try
                {
                    foreach (var card in cards)
                    {
                        ImGui.TableNextRow();
                        ImGui.TableSetColumnIndex(0);
                        DrawPresentationCard(card);
                    }
                }
                finally { ImGui.EndTable(); }
            }
        }
        if (lcars) MaterialLcars.Footer(PluginInfo.DisplayName);
    }

    private void DrawPresentationHeader()
    {
        if (MaterialTheme.Current.IsLcars) MaterialLcars.Header(string.Empty);
        var s = MaterialTheme.Metrics.Scale;
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var c = MaterialTheme.Current.Colors;
        var compact = FootballerPresentation.Compact;
        var titleX = compact ? 54 : 61;
        var icon = plugin.OriginalIcon;
        var imageMin = start + new Vector2(2, 2) * s;
        var imageSize = (compact ? new Vector2(40, 44) : new Vector2(46, 51)) * s;
        MaterialCanvas.DrawImage(ImGui.GetWindowDrawList(), icon.Handle, icon.Size, imageMin, imageMin + imageSize);
        ImGui.SetCursorScreenPos(start + new Vector2(titleX, 0) * s);
        float titleWidth;
        using (UiText.Font(compact ? UiFontRole.CompactTitle : UiFontRole.Title))
        {
            var callerScale = ImGuiP.GetCurrentWindow().FontWindowScale;
            ImGui.SetWindowFontScale(callerScale * FootballerPresentation.TitleScale);
            try
            {
                MaterialText.Text(PluginInfo.DisplayName);
                titleWidth = ImGui.GetItemRectSize().X;
            }
            finally { ImGui.SetWindowFontScale(callerScale); }
        }
        var titleBottom = ImGui.GetItemRectMax().Y;
        ImGui.SetCursorScreenPos(new Vector2(start.X + titleX * s + titleWidth + 10 * s, Math.Max(start.Y, titleBottom - ImGui.GetTextLineHeight())));
        MaterialText.TextColored(c.OnSurfaceVariant, "v" + typeof(Plugin).Assembly.GetName().Version);
        var titleRight = ImGui.GetItemRectMax().X;
        ImGui.SetCursorScreenPos(new Vector2(start.X + titleX * s, titleBottom + 2 * s));
        using (UiText.Font(UiFontRole.Body))
        {
            var callerScale = ImGuiP.GetCurrentWindow().FontWindowScale;
            ImGui.SetWindowFontScale(callerScale * FootballerPresentation.SubtitleScale);
            try { UiGui.TextColored(c.OnSurfaceVariant, "Party feet previews, simply."); }
            finally { ImGui.SetWindowFontScale(callerScale); }
        }

        var headerBottom = Math.Max(ImGui.GetItemRectMax().Y, imageMin.Y + imageSize.Y);
        titleRight = Math.Max(titleRight, ImGui.GetItemRectMax().X);
        using (UiText.Font(UiFontRole.Body))
        {
            var gap = 8 * s;
            var linksWidth = HeaderLinkWidth("Ko-fi") + HeaderLinkWidth("Discord") + gap;
            var linksX = start.X + Math.Max(0, width - linksWidth);
            var sameRow = linksX >= titleRight + gap;
            ImGui.SetCursorScreenPos(new Vector2(linksX, sameRow ? start.Y + 6 * s : headerBottom + gap));
            if (DrawHeaderLink("Ko-fi", c.Primary, false)) plugin.OpenUrl(PluginInfo.SupportUrl);
            ImGui.SameLine(0, gap);
            if (DrawHeaderLink("Discord", FootballerPresentation.Rgb(0x928DFF), true)) plugin.OpenUrl(PluginInfo.DiscordUrl);
            headerBottom = Math.Max(headerBottom, ImGui.GetItemRectMax().Y);
        }
        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(width, headerBottom - start.Y + 8 * s));
        ImGui.GetWindowDrawList().AddLine(new Vector2(start.X, ImGui.GetItemRectMax().Y), ImGui.GetItemRectMax(), MaterialCanvas.Color(c.OutlineVariant));
    }

    private static float HeaderLinkWidth(string id)
        => MaterialText.Measure(UiText.T(id)).X + 36 * MaterialTheme.Metrics.Scale;

    private static bool DrawHeaderLink(string id, Vector4 color, bool discord)
    {
        var s = MaterialTheme.Metrics.Scale;
        var label = UiText.T(id);
        var width = HeaderLinkWidth(id);
        var height = Math.Max(28 * s, MaterialText.Measure(label).Y + 8 * s);
        var colors = MaterialTheme.Current.Colors;
        using var button = new MaterialStyleScope();
        button.Style(ImGuiStyleVar.FrameBorderSize, s);
        button.Style(ImGuiStyleVar.FrameRounding, 5 * s);
        button.Color(ImGuiCol.Text, Vector4.Zero);
        button.Color(ImGuiCol.Button, colors.SurfaceContainer);
        var clicked = ImGui.Button(id, new Vector2(width, height));
        var min = ImGui.GetItemRectMin();
        var max = ImGui.GetItemRectMax();
        if (ImGui.IsItemHovered()) color = MaterialColor.Layer(color, MaterialTheme.Current.Colors.OnSurface, .12f);
        color.W *= ImGui.GetStyle().Alpha;
        var iconPosition = min + new Vector2(8 * s, (height - 16 * s) * .5f);
        if (discord) FootballerPresentation.Discord(iconPosition, 16 * s, color);
        else MaterialIcons.Draw(MaterialIcon.Heart, iconPosition, 16 * s, color);
        var dl = ImGui.GetWindowDrawList();
        dl.PushClipRect(min, max, true);
        try { MaterialText.AddText(dl, min + new Vector2(28 * s, (height - MaterialText.Measure(label).Y) * .5f), MaterialCanvas.Color(colors.OnSurface), label); }
        finally { dl.PopClipRect(); }
        MaterialLcars.Feedback(clicked);
        return clicked;
    }

    // Keep each complete group together when the translated toolbar needs another row.
    private static void ToolbarNext(float width)
    {
        var window = ImGuiP.GetCurrentWindow();
        var gap = ImGui.GetStyle().ItemSpacing.X;
        var right = window.InnerRect.Max.X - window.WindowPadding.X - window.Scroll.X;
        if (ImGui.GetItemRectMax().X + gap + width <= right) ImGui.SameLine(0, gap);
    }

    private void DrawPresentationStatus(Configuration cfg, IReadOnlyList<FootShowcaseCard> cards)
    {
        var s = MaterialTheme.Metrics.Scale;
        var c = MaterialTheme.Current.Colors;
        var refresh = plugin.PartyFeetRefreshService;
        var start = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var state = UiText.T(refresh.IsActive ? "Party feet workflow: Refreshing" : "Party feet workflow: Ready");
        var previews = cards.Count(card => !IsPrivacyHidden(card) && !string.IsNullOrWhiteSpace(card.FootImagePath));
        var hidden = cards.Count(IsPrivacyHidden);
        var counts = UiText.F("{0} previews available · {1} hidden by privacy", previews, hidden);
        var textWidth = Math.Max(1, width - 46 * s);
        var stateSize = MaterialText.Measure(state, false, textWidth);
        var countsSize = MaterialText.Measure(counts, false, textWidth);
        var wrapped = stateSize.X + countsSize.X + 60 * s > width;
        var textHeight = wrapped ? stateSize.Y + countsSize.Y + 4 * s : Math.Max(stateSize.Y, countsSize.Y);
        var height = Math.Max(FootballerPresentation.StatusHeight * s, textHeight + 12 * s);
        FootballerPresentation.Surface(start, start + new Vector2(width, height), true);
        var textTop = start.Y + (height - textHeight) * .5f;
        var dot = new Vector2(start.X + 18 * s, textTop + ImGui.GetTextLineHeight() * .5f);
        ImGui.GetWindowDrawList().AddCircleFilled(dot, 5 * s, MaterialCanvas.Color(refresh.IsActive ? FootballerPresentation.Pending : FootballerPresentation.Ready), 24);
        ImGui.SetCursorScreenPos(new Vector2(start.X + 32 * s, textTop));
        DrawRowText(state, textWidth, c.OnSurface);
        ShowHoverTooltip(refresh.LastStatus);
        ImGui.SetCursorScreenPos(new Vector2(wrapped ? start.X + 32 * s : start.X + width - countsSize.X - 14 * s,
            wrapped ? textTop + stateSize.Y + 4 * s : textTop));
        DrawRowText(counts, wrapped ? textWidth : countsSize.X + 1, c.OnSurfaceVariant);
        ImGui.SetCursorScreenPos(start);
        ImGui.Dummy(new Vector2(width, height));
        if (refresh.IsActive) UiGui.TextWrapped(refresh.LastStatus);
        else if (!cfg.PluginEnabled) UiGui.TextDisabled("Footballer is disabled — enable it before refreshing party feet.");
        else if (cards.Count <= 1) UiGui.TextDisabled("No party members detected — join or form a party, then Refresh party.");
        else if (previews == 0) UiGui.TextDisabled("No feet previews yet — match Scaling to CharacterInspect, then Refresh party.");
    }

    private void DrawPresentationCard(FootShowcaseCard card)
    {
        var s = MaterialTheme.Metrics.Scale;
        var c = MaterialTheme.Current.Colors;
        var compact = FootballerPresentation.Compact;
        var privacyHidden = IsPrivacyHidden(card);
        var name = GetUiDisplayName(card.Member);
        var job = UiText.F("Lv {0}  {1}", card.Member.Level, card.Member.JobAbbreviation);
        var status = UiText.T(privacyHidden ? "Hidden by privacy" : card.FootStatusLabel);
        var hint = privacyHidden ? "Feet are hidden when Lodestone does not expose a face." : CardGuidance(card);
        var guidance = privacyHidden || card.FootStatusLabel is "Preview captured" or "Inspect-ready" or "Pending capture" ? UiText.T(hint) : "";
        var hasPreview = !privacyHidden && !string.IsNullOrEmpty(card.FootImagePath) && File.Exists(card.FootImagePath);
        var width = ImGui.GetContentRegionAvail().X;
        var padding = new Vector2(12, compact ? 8 : 10) * s;
        var contentWidth = Math.Max(1, width - padding.X * 2);
        var stacked = contentWidth < 630 * s;
        var gap = 12 * s;
        var iconSize = (compact ? 28 : 32) * s;
        var nameX = iconSize + gap;
        var identityWidth = stacked ? contentWidth : Math.Max(168 * s, contentWidth * .18f);
        var nameWidth = Math.Max(1, identityWidth - nameX - gap);
        var faceSize = Math.Min((compact ? 54 : 70) * s, contentWidth * .15f);
        var faceX = stacked ? 0 : identityWidth;
        var statusX = stacked
            ? privacyHidden ? 0 : faceSize + gap
            : Math.Max(contentWidth * .28f, faceX + faceSize + 2 * gap);
        var previewWidth = privacyHidden ? 0 : Math.Min((compact ? 238 : 310) * s, contentWidth * (stacked ? .32f : .24f));
        var previewX = contentWidth - previewWidth;
        var statusWidth = Math.Max(1, previewX - statusX - gap);
        var statusIcon = (privacyHidden ? 20 : 12) * s;
        var statusTextX = statusX + statusIcon + 7 * s;
        var statusTextWidth = Math.Max(1, statusWidth - statusIcon - 7 * s);
        var statusHeight = Math.Max(statusIcon, MaterialText.Measure(status, false, statusTextWidth).Y);
        var guidanceHeight = guidance.Length == 0 ? 0 : MaterialText.Measure(guidance, false, statusWidth).Y + 3 * s;
        var previewLabel = UiText.T(hasPreview ? "Feet preview" : "No image yet.");
        var previewLabelHeight = privacyHidden ? 0 : MaterialText.Measure(previewLabel, false, previewWidth).Y;
        var previewHeight = hasPreview ? (compact ? 62 : 82) * s : 0;
        var previousScale = ImGuiP.GetCurrentWindow().FontWindowScale;
        float nameHeight;
        using (UiText.Font(UiFontRole.PluginName))
        {
            ImGui.SetWindowFontScale(previousScale * FootballerPresentation.CardNameScale);
            try { nameHeight = MaterialText.Measure(name, false, nameWidth).Y; }
            finally { ImGui.SetWindowFontScale(previousScale); }
        }
        var identityHeight = Math.Max(iconSize, nameHeight + MaterialText.Measure(job, false, nameWidth).Y + 2 * s);
        var detailHeight = Math.Max(statusHeight + guidanceHeight, privacyHidden ? 0 : Math.Max(faceSize, previewLabelHeight + previewHeight + (hasPreview ? 3 * s : 0)));
        var rowHeight = (stacked ? identityHeight + gap + detailHeight : Math.Max(identityHeight, detailHeight)) + padding.Y * 2;
        var origin = ImGui.GetCursorScreenPos();
        FootballerPresentation.Surface(origin, origin + new Vector2(width, rowHeight));
        using var row = new MaterialStyleScope();
        row.Style(ImGuiStyleVar.WindowPadding, padding);
        row.Style(ImGuiStyleVar.ChildBorderSize, 0);
        row.Color(ImGuiCol.ChildBg, Vector4.Zero);
        if (ImGui.BeginChild($"FootCard##{card.Member.CharacterKey}", new Vector2(0, rowHeight), false,
            ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoScrollbar))
        {
            var start = ImGui.GetCursorScreenPos();
            var contentHeight = rowHeight - 2 * padding.Y;
            var identityY = stacked ? 0 : (contentHeight - identityHeight) * .5f;
            var detailY = stacked ? identityHeight + gap : 0;
            var detailArea = contentHeight - detailY;
            var list = ImGui.GetWindowDrawList();
            if (!privacyHidden)
            {
                var icon = Plugin.TextureProvider.GetFromGameIcon(new GameIconLookup(62100u + card.Member.JobId)).GetWrapOrEmpty();
                if (icon.Handle != nint.Zero)
                {
                    var iconPosition = start + new Vector2(0, identityY + (identityHeight - iconSize) * .5f);
                    list.AddImage(icon.Handle, iconPosition, iconPosition + new Vector2(iconSize));
                }
            }
            ImGui.SetCursorScreenPos(start + new Vector2(privacyHidden ? 0 : nameX, identityY));
            using (UiText.Font(UiFontRole.PluginName))
            {
                ImGui.SetWindowFontScale(previousScale * FootballerPresentation.CardNameScale);
                try { DrawRowText(name, nameWidth, c.OnSurface); }
                finally { ImGui.SetWindowFontScale(previousScale); }
            }
            ShowHoverTooltip($"{GetSafeWorldLabel(card.Member)} | {card.Member.JobAbbreviation} {card.Member.Level}\n{GetUiVariantLabel(card)}", false);
            ImGui.SetCursorScreenPos(start + new Vector2(privacyHidden ? 0 : nameX, identityY + nameHeight + 2 * s));
            DrawRowText(job, nameWidth, c.OnSurfaceVariant);

            if (!privacyHidden)
                DrawImageBox(card.FaceImagePath, start + new Vector2(faceX, detailY + (detailArea - faceSize) * .5f), new Vector2(faceSize), feet: false);

            var statusY = detailY + (detailArea - statusHeight - guidanceHeight) * .5f;
            var statusColor = privacyHidden ? c.OnSurfaceVariant : GetCardStatusColor(card.FootStatusLabel);
            var symbol = start + new Vector2(statusX, statusY + (statusHeight - statusIcon) * .5f);
            if (privacyHidden)
            {
                var ink = MaterialCanvas.Color(statusColor);
                list.AddCircle(symbol + new Vector2(10, 7) * s, 5 * s, ink, 16, 2 * s);
                list.AddRectFilled(symbol + new Vector2(3, 8) * s, symbol + new Vector2(17, 19) * s, ink, 2 * s);
            }
            else list.AddCircleFilled(symbol + new Vector2(statusIcon * .5f), 4 * s, MaterialCanvas.Color(statusColor), 16);
            if (!stacked)
                list.AddLine(start + new Vector2(statusX - gap, 0), start + new Vector2(statusX - gap, contentHeight), MaterialCanvas.Color(c.OutlineVariant));
            ImGui.SetCursorScreenPos(start + new Vector2(statusTextX, statusY));
            DrawRowText(status, statusTextWidth, statusColor);
            ShowHoverTooltip(hint);
            if (guidanceHeight > 0)
            {
                ImGui.SetCursorScreenPos(start + new Vector2(statusX, statusY + statusHeight + 3 * s));
                DrawRowText(guidance, statusWidth, c.OnSurfaceVariant);
            }

            if (!privacyHidden)
            {
                var previewY = detailY + (detailArea - previewHeight - previewLabelHeight - (hasPreview ? 3 * s : 0)) * .5f;
                var labelInset = hasPreview ? 0 : Math.Max(0, previewWidth - MaterialText.Measure(previewLabel).X);
                ImGui.SetCursorScreenPos(start + new Vector2(previewX + labelInset, previewY));
                DrawRowText(previewLabel, previewWidth - labelInset, c.OnSurfaceVariant);
                if (hasPreview)
                    DrawImageBox(card.FootImagePath, start + new Vector2(previewX, previewY + previewLabelHeight + 3 * s), new Vector2(previewWidth, previewHeight), feet: true);
                ShowHoverTooltip(CardGuidance(card));
            }
        }
        ImGui.EndChild();
    }

    private static void DrawRowText(string text, float width, Vector4 color)
    {
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + Math.Max(1, width));
        try { MaterialText.TextColored(color, text); }
        finally { ImGui.PopTextWrapPos(); }
    }

    private static bool IsPrivacyHidden(FootShowcaseCard card) => card.FeetGateLabel == "Hidden" || card.FootStatusLabel == "Hidden";

    private string GetUiDisplayName(PartyShowcaseMember member)
        => member.IsLocalPlayer ? UiText.F("{0} (You)", plugin.FormatCharacterName(member.Name)) : plugin.FormatCharacterName(member.Name);

    private static string CardGuidance(FootShowcaseCard card) => card.FootStatusLabel switch
    {
        "Preview captured" => "Last saved CharacterInspect preview. Refresh party to capture a new image.",
        "Inspect-ready" or "Pending capture" => "Match Scaling to CharacterInspect, then Refresh party to capture a preview.",
        "Hidden" => "Feet are hidden when Lodestone does not expose a face.",
        "Hold" => "Waiting for the Lodestone privacy check. Use Refresh Lodestone to retry.",
        "Off" => "The foot showcase toggle is currently off.",
        "Filtered" or "Self hidden" => "Hidden by your display settings.",
        "No live entity" => "This member is not available for inspection in the current game scene.",
        _ => card.FootStatusNote,
    };

    private static void DrawImageBox(string? path, Vector2 min, Vector2 size, bool feet)
    {
        var c = MaterialTheme.Current.Colors;
        var s = MaterialTheme.Metrics.Scale;
        var dl = ImGui.GetWindowDrawList();
        if (MaterialTheme.Current.IsGlassmorphism || MaterialTheme.Current.IsSpatial || MaterialTheme.Current.IsCyberpunk)
            MaterialSkin.PanelFrame(min, min + size, inset: true);
        else
        {
            MaterialCanvas.Surface(min, min + size, c.SurfaceContainerHigh, c.SurfaceContainerLowest, 4 * s);
            dl.AddRect(min, min + size, MaterialCanvas.Color(c.Outline), 4 * s);
        }
        var wrap = string.IsNullOrWhiteSpace(path) || !File.Exists(path) ? default : Plugin.TextureProvider.GetFromFile(path).GetWrapOrEmpty();
        if (wrap is not null && wrap.Handle != nint.Zero && wrap.Width > 0 && wrap.Height > 0)
        {
            var fit = ScaleToFit(wrap.Size, size - new Vector2(2 * s));
            var p = min + (size - fit) * .5f;
            dl.AddImage(wrap.Handle, p, p + fit);
        }
        else if (feet)
        {
            var iconSize = Math.Min(36 * s, size.Y * .6f);
            FootballerPresentation.Footprint(min + (size - new Vector2(iconSize)) * .5f, iconSize, MaterialColor.Alpha(c.OnSurfaceVariant, .5f));
        }
        else
        {
            var center = min + size * .5f;
            dl.AddCircleFilled(center - new Vector2(0, 18) * s, size.X * .14f, MaterialCanvas.Color(MaterialColor.Alpha(c.OnSurfaceVariant, .45f)), 24);
            dl.AddRectFilled(center + new Vector2(-size.X * .25f, size.Y * .10f), center + new Vector2(size.X * .25f, size.Y * .35f), MaterialCanvas.Color(MaterialColor.Alpha(c.OnSurfaceVariant, .45f)), size.X * .15f);
        }
        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(size);
    }
}
