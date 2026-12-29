using BlackFlowSpire.Audio;
using BlackFlowSpire.Combat;
using BlackFlowSpire.Integration.Patches.Combat;
using BlackFlowSpire.Map.Presentation;
using BlackFlowSpire.Ui.Common;
using BlackFlowSpire.Ui.Map;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Models;

namespace BlackFlowSpire.Ui.Battle;

internal static class BattleSettlementArt
{
    internal static readonly Vector2 DesignSize = new(1422.2222f, 800);
    internal static readonly Color Hope = new("ffda12");
    private static readonly Color Muted = new("8c9498");

    internal static string Text(string key, params (string Name, object Value)[] variables) =>
        BlackFlowSpireText.Get("UI.BATTLE_SETTLEMENT." + key, variables);

    internal static Texture2D Texture(string name) => MapAssets.Texture(
        $"res://BlackFlowSpire/Images/Ui/BattleSettlement/{name}.png");

    internal static TextureRect AddImage(Control parent, string name, float x, float y, float width, float height,
        bool keepAspect = false) => AddImage(parent, Texture(name), x, y, width, height, keepAspect);

    internal static TextureRect AddImage(Control parent, Texture2D texture, float x, float y, float width, float height,
        bool keepAspect = false)
    {
        var image = MapAssets.Image(texture, new(width, height));
        if (!keepAspect) image.StretchMode = TextureRect.StretchModeEnum.Scale;
        image.Position = new(x, y);
        parent.AddChild(image);
        return image;
    }

    internal static Label Label(Control parent, string text, float x, float y, float width, float height, int fontSize,
        Color? color = null, HorizontalAlignment alignment = HorizontalAlignment.Left, Font? font = null)
    {
        var label = MapAssets.Label(text, fontSize, color ?? Colors.White);
        if (font != null) label.AddThemeFontOverride("font", font);
        label.Position = new(x, y);
        label.Size = new(width, height);
        label.HorizontalAlignment = alignment;
        label.VerticalAlignment = VerticalAlignment.Center;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        parent.AddChild(label);
        return label;
    }

    internal static void AddRewardDescription(Control parent, string description, float x, float y, float height)
    {
        var detail = new MegaRichTextLabel
        {
            Position = new(x, y), Size = new(228, height), AutoSizeEnabled = false, BbcodeEnabled = true,
            Text = description, HorizontalAlignment = HorizontalAlignment.Center, ScrollActive = false,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        detail.AddThemeFontOverride("normal_font", MapAssets.Font);
        detail.AddThemeColorOverride("default_color", new("919191"));
        parent.AddChild(detail);
        for (var size = 18; size >= 1; size--)
        {
            detail.AddThemeFontSizeOverride("normal_font_size", size);
            if (detail.GetContentHeight() <= height) break;
        }
    }

    internal static NinePatchRect AddSlice(Control parent, string name, float x, float y, float width, float height, int cap, Color tint)
    {
        var panel = new NinePatchRect
        {
            Texture = Texture(name), Position = new(x, y), Size = new(width, height),
            PatchMarginLeft = cap, PatchMarginRight = cap, Modulate = tint,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        parent.AddChild(panel);
        return panel;
    }

    internal static ColorRect Rect(Control parent, Color color, float x, float y, float width, float height)
    {
        var rect = new ColorRect { Color = color, Position = new(x, y), Size = new(width, height), MouseFilter = Control.MouseFilterEnum.Ignore };
        parent.AddChild(rect);
        return rect;
    }

    internal static Tween? BuildResult(Control canvas, Texture2D background, CharacterModel? character, string title, string kind, bool chinese,
        (int Current, int Maximum, int Shield) life, int experience, BlackFlowSpireHope hope,
        CombatHealthRuntime.Settlement? result, bool animate)
    {
        var command = CommandLevel.FromExperience(experience);
        AddImage(canvas, background, 0, 0, DesignSize.X, DesignSize.Y);
        var portrait = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
        canvas.AddChild(portrait);
        BattlePortrait.Add(portrait, character);
        Shade(canvas, new(425, 0), new(DesignSize.X - 425, 800), Vector2.Zero, Vector2.Right,
            [0, 0.23f, 1], [new(0, 0, 0, 0), new(0, 0, 0, 0.58f), new(0, 0, 0, 0.64f)]);
        Shade(canvas, new(0, 344), new(DesignSize.X, 456), Vector2.Zero, Vector2.Down,
            [0, 0.46f, 1], [new(0, 0, 0, 0), new(0, 0, 0, 0.54f), Colors.Black]);

        var previous = CommandLevel.FromExperience(experience - (result?.Experience ?? 0));
        var leveledUp = command.Level > previous.Level;

        var copy = new Control { Position = Vector2.Zero, MouseFilter = Control.MouseFilterEnum.Ignore };
        canvas.AddChild(copy);
        AddImage(copy, "stage", 17, 488, 259, 91);
        Label(copy, kind, 83, 489, 491, 47, 25);
        Label(copy, title, 83, 530, 493, 35, 27);
        var rescued = result is { Rescued: true };
        Control outcome = chinese ? AddImage(canvas, rescued ? "const_fail" : "victory", 28, 595, 288, 72)
            : Label(canvas, Text(rescued ? "rescued" : "victory"), 28, 586, 517, 90, 68, font: UiFonts.Title);

        var numbers = ResourceLoader.Load<Font>("res://BlackFlowSpire/Fonts/Numbers.tres");
        var (lifeWindow, stats) = CreateReveal(canvas, 738);
        AddImage(stats, "life", 648, 174, 217, 97);
        Label(stats, Text("life"), 696, 174, 164, 30, 18, alignment: HorizontalAlignment.Center);
        var lossTexture = Texture("lose_hp_light");
        var lifeLoss = AddImage(stats, lossTexture, 686, 166, 197, 137);
        lifeLoss.Modulate = Colors.Transparent;
        var lifeValue = Label(stats, life.Current.ToString(), 704, 207, 73, 63, 50, new("53b9e4"), HorizontalAlignment.Right, numbers);
        Label(stats, $"/{life.Maximum}", 784, 218, 74, 53, 30, font: numbers);
        FitNumber(lifeValue, 50, 73);

        AddImage(stats, "shield", 873, 174, 113, 97);
        AddImage(stats, "shield-icon", 885, 181, 14, 17, true);
        Label(stats, Text("shield"), 909, 174, 74, 30, 18);
        var shieldLoss = AddImage(stats, lossTexture, 865.5f, 197, 128, 89);
        shieldLoss.Modulate = Colors.Transparent;
        var shieldValue = Label(stats, life.Shield.ToString(), 885, 204, 90, 63, 48, Muted, HorizontalAlignment.Center, numbers);

        Control? perfect = null;
        if (result is { } change)
        {
            AddImage(stats, change.Damage == 0 ? "life-intact" : "life-loss", 995, 174, 242, 97).Modulate = new(1, 1, 1, 0.65f);
            Label(stats, Text("this_battle"), 1014, 174, 150, 30, 18, Muted);
            Label(stats, change.Damage == 0 ? "0" : $"−{change.Damage}", 1004, 204, 102, 63, 40, Muted,
                HorizontalAlignment.Center, numbers);
            if (change.PerfectChain > 0 && !change.Rescued)
            {
                perfect = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
                stats.AddChild(perfect);
                AddImage(perfect, "perfect", 1132, 142, 181, 158, true);
                Label(perfect, change.PerfectChain.ToString(), 1202, 239, 42, 29, 21, alignment: HorizontalAlignment.Center, font: numbers);
            }
        }

        var (commandWindow, commandArt) = CreateReveal(canvas, 738);
        stats = commandArt;
        AddImage(stats, "command", 639, 290, 225, 111);
        Label(stats, Text("command"), 729, 299, 129, 30, 18);
        var level = Label(stats, command.Level.ToString(), 616, 307, 75, 75, 57, alignment: HorizontalAlignment.Center, font: numbers);
        var experienceValue = Label(stats, command.ExperienceToNext > 0 ? $"{command.Experience}/{command.ExperienceToNext}" : Text("level_max"),
            727, 334, 130, 56, command.ExperienceToNext > 0 ? 37 : 24, font: numbers);

        if (result is { } earned)
        {
            AddImage(stats, "experience", 873, 299, 242, 97).Modulate = new(1, 1, 1, 0.65f);
            Label(stats, Text("this_battle"), 896, 299, 154, 30, 18, Muted);
            Label(stats, $"+{earned.Experience}", 886, 327, 117, 68, 39, Muted, HorizontalAlignment.Center, numbers);
            var handBonus = command.HandSizeBonus - previous.HandSizeBonus;
            if (handBonus > 0)
                Label(stats, BlackFlowSpireText.Get("UI.STATUS.hand_bonus", ("Count", handBonus)), 1094, 365, 220, 26, 17, Hope, HorizontalAlignment.Center);
            if (earned.Hope > 0)
            {
                var pill = new Panel
                {
                    Position = new(1094, 338), Size = new(187, 25), MouseFilter = Control.MouseFilterEnum.Ignore
                };
                var skin = new StyleBoxFlat { BgColor = Hope };
                skin.SetCornerRadiusAll(12);
                pill.AddThemeStyleboxOverride("panel", skin);
                stats.AddChild(pill);
                AddImage(pill, "hope-bonus", 12, -1, 27, 27, true);
                Label(pill, Text("hope_bonus", ("Amount", earned.Hope)), 40, 0, 145, 25, 17, new("242017"), HorizontalAlignment.Center);
            }
        }

        var (hopeWindow, hopeArt) = CreateReveal(canvas, 738);
        stats = hopeArt;
        const float barLeft = 704, barWidth = 477;
        var fill = hope.Maximum == 0 ? 0 : barWidth * hope.Balance / hope.Maximum;
        AddImage(stats, "hope", 648, 445, 480, 98);
        var capacity = Rect(stats, new(0.19f, 0.11f, 0, 0.83f), barLeft, 475, barWidth, 68);
        var hopeFill = Rect(stats, new("f0cb01"), barLeft, 475, fill, 68);
        Label(stats, Text("hope"), 727, 443, 340, 32, 18, Hope);
        var balance = Label(stats, $"{hope.Balance}", barLeft, 480, 91, 58, 34, Hope, font: numbers);
        var maximum = Label(stats, $"{hope.Maximum}", 1190, 480, 111, 58, 34, Muted, font: numbers);

        var marker = MapAssets.Texture("res://BlackFlowSpire/Images/Ui/TopBar/hope-marker.png");
        TextureRect AddMarker(Label value)
        {
            var triangle = AddImage(value, marker, -10, 25, 7.2f, 8.4f);
            triangle.FlipH = triangle.FlipV = true;
            return triangle;
        }

        AddMarker(maximum).Modulate = Muted;
        var balanceMarker = AddMarker(balance);
        var onFill = new Color("2b2000");
        void UpdateBalance()
        {
            var edge = barLeft + hopeFill.Size.X;
            var x = Math.Min(edge + 8, 1100);
            balance.Position = new(x, balance.Position.Y);
            var textWidth = FitNumber(balance, 34, 82);
            // Once the label stops moving the fill crosses the arrow before the digits.
            var ink = edge >= x + textWidth / 2 ? onFill : Hope;
            if (balance.GetThemeColor("font_color") != ink)
                balance.AddThemeColorOverride("font_color", ink);
            var markerCenter = x + balanceMarker.Position.X + balanceMarker.Size.X / 2;
            balanceMarker.Modulate = edge >= markerCenter ? onFill : Hope;
        }
        UpdateBalance();

        if (!animate) return null;

        var entry = Clip("rl_reward_state_entry");
        var health = Clip(perfect != null ? "show" : "show_hp_more");
        var healthEnd = Clip(perfect != null ? "show2" : "show2_hp_more");
        var hopeClip = Clip("show3");
        const float entryDelay = 0.1f, healthAt = entryDelay + 1f / 60;
        const float healthDeltaAt = healthAt + 0.8f, deltaDuration = 0.3f;
        var damage = result.GetValueOrDefault();
        var afterHealth = healthDeltaAt + (damage.Damage > 0 ? deltaDuration : 0);
        var hopeAt = afterHealth + (damage.Experience > 0 ? deltaDuration : 0);
        const float hopeDuration = 1f;
        var hopeEnd = Math.Max(hopeClip.Length, damage.Hope > 0 ? hopeDuration : 0);
        var finish = Math.Max(entryDelay + entry.Length, Math.Max(afterHealth + healthEnd.Length, hopeAt + hopeEnd));
        var outcomeX = outcome.Position.X;
        var lifeOrigin = lifeWindow.Position;
        var lifeContent = lifeWindow.GetChild<Control>(0);
        var lifeContentOrigin = lifeContent.Position;
        var hopeOrigin = hopeWindow.Position;
        var timeline = canvas.CreateTween().SetParallel();
        timeline.TweenCallback(Callable.From(() => { UiSound.Play(canvas, "b_ui_rewardappear"); })).SetDelay(healthAt);
        if (leveledUp)
            timeline.TweenCallback(Callable.From(() =>
            {
                UiSound.Play(canvas, "g_ui_rewardrecieve_each");
                UiSound.Play(canvas, "g_ui_tick");
                PlayLevelBurst(canvas);
            })).SetDelay(hopeAt);
        void Sample(float time)
        {
            var intro = time - entryDelay;
            portrait.Position = new(entry.Sample("portrait_container", "m_AnchoredPosition.x", intro) - 285f, 0);
            copy.Position = new(entry.Sample("const_img", "m_AnchoredPosition.x", intro) - 146.7f, 0);
            copy.Modulate = new(1, 1, 1, entry.Sample("const_img", "m_Alpha", intro));
            outcome.Position = new(outcomeX + entry.Sample("panel_const_success", "m_AnchoredPosition.x", intro), outcome.Position.Y);
            outcome.Modulate = new(1, 1, 1, entry.Sample("panel_const_success", "m_Alpha", intro));

            var lifeProgress = Mathf.Clamp((time - healthDeltaAt) / deltaDuration, 0, 1);
            var lossAlpha = Mathf.Sin(lifeProgress * Mathf.Pi) * 0.85f;
            if (damage.Damage > damage.ShieldUsed) lifeLoss.Modulate = new(Colors.White, lossAlpha);
            if (damage.ShieldUsed > 0) shieldLoss.Modulate = new(Colors.White, lossAlpha);
            lifeValue.Text = Mathf.RoundToInt(life.Current + (damage.Damage - damage.ShieldUsed) * (1 - lifeProgress)).ToString();
            FitNumber(lifeValue, 50, 73);
            shieldValue.Text = Mathf.RoundToInt(life.Shield + damage.ShieldUsed * (1 - lifeProgress)).ToString();
            lifeWindow.Position = lifeOrigin + Vector2.Right * (health.Sample("", "m_AnchoredPosition.x", time - healthAt)
                - health.Sample("", "m_AnchoredPosition.x", health.Length));
            hopeWindow.Position = hopeOrigin + Vector2.Right * (hopeClip.Sample("", "m_AnchoredPosition.x", time - hopeAt)
                - hopeClip.Sample("", "m_AnchoredPosition.x", hopeClip.Length));
            var width = time < afterHealth
                ? health.Sample("", "m_SizeDelta.x", time - healthAt)
                : healthEnd.Sample("", "m_SizeDelta.x", time - afterHealth);
            lifeWindow.Size = new(738 * width / 753.37f, DesignSize.Y);
            if (perfect != null)
            {
                var at = time - afterHealth;
                var x = at < 0 ? health.Sample("container", "m_AnchoredPosition.x", time - healthAt)
                    : healthEnd.Sample("container", "m_AnchoredPosition.x", at);
                lifeContent.Position = lifeContentOrigin + Vector2.Right * (x - healthEnd.Sample("container", "m_AnchoredPosition.x", healthEnd.Length));
                const string holder = "layout/back_image_perfect/perfect_item_holder";
                perfect.Position = new(healthEnd.Sample(holder, "m_AnchoredPosition.x", at) - 187, 0);
                perfect.Modulate = new(1, 1, 1, healthEnd.Sample(holder, "m_Alpha", at));
            }

            var xpProgress = Mathf.Clamp((time - afterHealth) / deltaDuration, 0, 1);
            commandWindow.Size = new(738 * xpProgress, DesignSize.Y);
            var shownExperience = experience - Mathf.RoundToInt(damage.Experience * (1 - xpProgress));
            var shownCommand = CommandLevel.FromExperience(shownExperience);
            level.Text = shownCommand.Level.ToString();
            experienceValue.Text = shownCommand.ExperienceToNext > 0
                ? $"{shownCommand.Experience}/{shownCommand.ExperienceToNext}" : Text("level_max");
            hopeWindow.Size = new(738 * hopeClip.Sample("", "m_SizeDelta.x", time - hopeAt) / 744.69f, DesignSize.Y);
            // RenderTween grows the maximum at a constant cost, using the final units per hope.
            var remaining = 1f - Mathf.Clamp((time - hopeAt) / hopeDuration, 0f, 1f);
            var pending = damage.Hope * remaining * remaining;
            var shownMax = Math.Max(0, hope.Maximum - pending);
            var shownHope = Math.Max(0, hope.Balance - pending);
            var units = hope.Maximum > 0 ? barWidth / hope.Maximum : 0f;
            capacity.Size = new(units * shownMax, capacity.Size.Y);
            hopeFill.Size = new(units * shownHope, hopeFill.Size.Y);
            maximum.Text = $"{Mathf.RoundToInt(shownMax)}";
            balance.Text = $"{Mathf.RoundToInt(shownHope)}";
            UpdateBalance();
        }
        timeline.TweenMethod(Callable.From<float>(Sample), 0f, (float)finish, finish);
        Sample(0);
        return timeline;
    }

    internal static PresentationClip Clip(string name) =>
        PresentationClip.Load("battle-settlement", name);

    private static (Control Window, Control Art) CreateReveal(Control canvas, float width)
    {
        const float left = 610;
        var window = new Control { Position = new(left, 0), Size = new(width, DesignSize.Y), ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        var art = new Control { Position = new(-left, 0), MouseFilter = Control.MouseFilterEnum.Ignore };
        canvas.AddChild(window);
        window.AddChild(art);
        return (window, art);
    }

    internal static float FitNumber(Label label, int fontSize, float availableWidth)
    {
        var textWidth = label.GetThemeFont("font").GetStringSize(label.Text, fontSize: fontSize).X;
        var size = textWidth > availableWidth ? Math.Max(1, (int)(fontSize * availableWidth / textWidth)) : fontSize;
        if (label.GetThemeFontSize("font_size") != size) label.AddThemeFontSizeOverride("font_size", size);
        return size == fontSize ? textWidth : label.GetThemeFont("font").GetStringSize(label.Text, fontSize: size).X;
    }

    private static void Shade(Control parent, Vector2 position, Vector2 size, Vector2 from, Vector2 to, float[] offsets, Color[] colors)
    {
        var texture = new GradientTexture2D
        {
            FillFrom = from, FillTo = to, Width = 512, Height = 512,
            Gradient = new Gradient { Offsets = offsets, Colors = colors }
        };
        AddImage(parent, texture, position.X, position.Y, size.X, size.Y);
    }

    private static void PlayLevelBurst(Control canvas)
    {
        // UI_level_up is a separate overlay. Start its particles only at the level change.
        var burst = new Control { MouseFilter = Control.MouseFilterEnum.Ignore, Position = new(654, 346), ZIndex = 10 };
        canvas.AddChild(burst);
        var additive = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
        var tween = burst.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);

        void Emit(Texture2D texture, float size, float alpha, float duration, Vector2 travel, float delay = 0,
            float rotation = 0)
        {
            var image = AddImage(burst, texture, -size / 2, -size / 2, size, size);
            image.PivotOffset = image.Size / 2;
            image.Material = additive;
            image.RotationDegrees = rotation;
            image.Modulate = new(Colors.White, 0);
            tween.TweenProperty(image, "modulate:a", alpha, duration * 0.12).SetDelay(delay);
            tween.TweenProperty(image, "modulate:a", 0f, duration * 0.88).From(alpha).SetDelay(delay + duration * 0.12);
            tween.TweenProperty(image, "scale", Vector2.One, duration).From(Vector2.One * 0.18f).SetDelay(delay);
            tween.TweenProperty(image, "position", image.Position + travel, duration).SetDelay(delay);
        }

        Emit(Texture("smoke"), 300, 0.6f, 2.5f, Vector2.Zero, rotation: 146.5f);
        Emit(Texture("ray_15"), 138, 0.63f, 1, Vector2.Zero);
        const string stars = "res://BlackFlowSpire/Animations/Enemies/HeterogeneousSlug/";
        Emit(MapAssets.Texture(stars + "star_02.png"), 180, 0.95f, 0.15f, Vector2.Zero);
        Emit(MapAssets.Texture(stars + "star_06.png"), 240, 0.55f, 0.35f, Vector2.Zero);
        var star = Texture("star");
        // xingdian emits ten points at once. xingdian_02 follows at ten per second for half a second.
        for (var i = 0; i < 15; i++)
        {
            var follow = i >= 10;
            var direction = Vector2.Right.Rotated(i * 2.39996f);
            var speed = 60 + i * 97 % 241;
            var duration = (follow ? 1.2f : 0.7f) + (i * 7 % 11) * (follow ? 0.08f : 0.05f);
            Emit(star, (follow ? 6 : 9) + i * 5 % 13, 0.9f, duration,
                direction * (speed * duration * 0.5f), follow ? (i - 10) * 0.1f : 0);
        }
        tween.Finished += burst.QueueFree;
    }
}
