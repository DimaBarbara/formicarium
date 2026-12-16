using System;
using System.Collections.Generic;
using Formicarium.Simulation;
using UnityEngine;

namespace Formicarium.Game
{
    /// <summary>
    /// The four screens from the approved mockups (colony choice, formicarium, ant close-up, care)
    /// plus simple journal and shop tabs, drawn with IMGUI in the mockups' 390 x 844 layout.
    /// </summary>
    public sealed class GameUi : MonoBehaviour
    {
        const float ContentX = 18f;
        const float ContentW = 354f;

        FormicariumGame game;
        Ui ui;
        float now;
        bool renaming;
        string renameText = "";
        GUIStyle textField;

        static readonly Substrate[] SubstrateChoices = { Substrate.Moss, Substrate.Lava, Substrate.Oak };
        static readonly FoodKind[] Foods = { FoodKind.Seeds, FoodKind.Cricket, FoodKind.HoneyWater };

        public void Init(FormicariumGame owner) => game = owner;

        void OnGUI()
        {
            if (game == null || game.Colony == null)
                return;
            ui ??= new Ui();
            ui.Begin();
            now = Time.unscaledTime;

            if (ui.IsRepaint)
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Art.Background, ScaleMode.StretchToFill);

            switch (game.Current)
            {
                case GameScreen.Start: DrawStart(); break;
                case GameScreen.Ant: DrawAnt(); break;
                case GameScreen.Care: DrawCare(); break;
                case GameScreen.Journal: DrawJournal(); break;
                case GameScreen.Shop: DrawShop(); break;
                default: DrawColony(); break;
            }
        }

        // ================================================================ 1. colony choice

        void DrawStart()
        {
            var muted12 = ui.Style(FontKind.Strong, 12f, Palette.Muted, TextAnchor.MiddleRight);
            float stepW = ui.Measure("Крок 1 з 2", muted12);
            float barW = (ContentW - 10f - stepW - 6f) * 0.5f;
            ui.Panel(ContentX, 22f, barW, 8f, Palette.Amber, Palette.Amber, 0f, 4f);
            ui.Panel(ContentX + barW + 6f, 22f, barW, 8f, Palette.CardBorder, Palette.CardBorder, 0f, 4f);
            ui.Text(ContentX, 16f, ContentW, 20f, "Крок 1 з 2", muted12);

            ui.Text(ContentX, 40f, ContentW, 60f, "Обери колонію і формікарій", ui.Style(FontKind.Heading, 21f, Palette.Text, TextAnchor.UpperLeft, true));
            ui.Text(ContentX, 100f, ContentW, 20f, "Стартуєш з маткою і 12 робітницями.", ui.Style(FontKind.Body, 14f, Palette.Muted));

            // species
            float y = 132f, h = 108f;
            float big = (ContentW - 16f) * 1.6f / 3.6f, small = (ContentW - 16f) / 3.6f;
            ui.Panel(ContentX - 3f, y - 3f, big + 6f, h + 6f, Palette.Amber, Palette.Amber, 0f, 21f);
            ui.Panel(ContentX, y, big, h, Palette.StartCard, Palette.Shadow, 2.5f, 18f, true);
            ui.ImageRotated(new Rect(ContentX + 8f, y + 9f, 62f, 43f), new Vector2(ContentX + 39f, y + 30.5f), 200f, Art.WorkerTexture);
            var easy = ui.Style(FontKind.Strong, 11f, Color.white, TextAnchor.MiddleCenter);
            float easyW = ui.Measure("легко", easy) + 16f;
            ui.Panel(ContentX + big - 10f - easyW, y + 10f, easyW, 22f, Palette.EasyGreen, Palette.EasyGreen, 0f, 11f);
            ui.Text(ContentX + big - 10f - easyW, y + 10f, easyW, 22f, "легко", easy);
            ui.Text(ContentX + 10f, y + h - 44f, big - 20f, 22f, "Жнець", ui.Style(FontKind.Heading, 15f, Palette.DarkText));
            ui.Text(ContentX + 10f, y + h - 24f, big - 20f, 16f, Texts.Species, ui.Style(FontKind.Body, 11f, Palette.LatinText, italic: true));

            LockedSpecies(ContentX + big + 8f, y, small, h, "Чорний сад.", "Lasius niger · скоро");
            LockedSpecies(ContentX + big + small + 16f, y, small, h, "Деревоточець", "Camponotus · скоро");

            ui.Text(ContentX, 258f, ContentW, 22f, "Формікарій", ui.Style(FontKind.Heading, 15f, Palette.Text));
            DrawView(14f, 280f, 362f, 210f);

            float cw = (ContentW - 16f) / 3f;
            for (int i = 0; i < SubstrateChoices.Length; i++)
            {
                var s = SubstrateChoices[i];
                float x = ContentX + i * (cw + 8f);
                bool selected = game.Substrate == s;
                if (selected)
                    ui.Panel(x, 496f, cw, 58f, Palette.CardSelected, Palette.Amber, 2.5f, 16f, true);
                else
                    ui.Panel(x, 496f, cw, 58f, Palette.Card, Palette.CardBorder, 2f, 16f);
                ui.Image(x + 10f, 510f, 40f, 30f, Art.Swatch(s));
                ui.Text(x + 58f, 496f, cw - 58f, 58f, s.Name, ui.Style(FontKind.Strong, 13f, Palette.Text, TextAnchor.MiddleLeft));
                if (ui.Hit(x, 496f, cw, 58f))
                    game.ChooseSubstrate(s);
            }

            if (ui.AmberButton(ContentX, ui.Height - 24f - 58f, ContentW, 58f, "Заселити жнеців", FontKind.Heading, 16f, 18f))
                game.Settle();
        }

        void LockedSpecies(float x, float y, float w, float h, string name, string latin)
        {
            ui.DashedPanel(x, y, w, h, Palette.Card, Palette.LockedBorder, 18f);
            ui.Icon(Icon.Lock, x + 10f, y + 10f, 20f, Palette.Muted);
            float tw = w - 16f;
            float nameSize = 13f;
            foreach (var word in name.Split(' '))
                while (nameSize > 10f && ui.Measure(word, ui.Style(FontKind.Strong, nameSize, Palette.Muted)) > tw)
                    nameSize -= 0.5f;
            var nameStyle = ui.Style(FontKind.Strong, nameSize, Palette.Muted, TextAnchor.UpperLeft, true);
            var latinStyle = ui.Style(FontKind.Body, 10.5f, Palette.Muted, TextAnchor.UpperLeft, true, true);
            float latinH = ui.MeasureHeight(latin, latinStyle, tw);
            float nameH = ui.MeasureHeight(name, nameStyle, tw);
            float bottom = y + h - 9f;
            ui.Text(x + 10f, bottom - latinH, tw, latinH, latin, latinStyle);
            ui.Text(x + 10f, bottom - latinH - nameH, tw, nameH, name, nameStyle);
        }

        // ================================================================ 2. formicarium

        void DrawColony()
        {
            var colony = game.Colony;
            ui.Text(ContentX, 16f, 220f, 30f, Texts.ColonyName, ui.Style(FontKind.Heading, 22f, Palette.Text));
            ui.Text(ContentX, 47f, 240f, 18f, $"{Texts.Species} · день {colony.Day}", ui.Style(FontKind.Body, 13f, Palette.Muted));
            bool gear = ui.IconButton(328f, 16f, 44f, Icon.Settings);
            ui.Pill(320f, 23f, Texts.Summer, Icon.Sun, Palette.CardSelected, Palette.Amber, Palette.Amber);

            float cw = (ContentW - 16f) / 3f;
            StatChip(ContentX, 74f, cw, colony.WorkerCount.ToString(), Texts.Workers(colony.WorkerCount), Palette.Text);
            StatChip(ContentX + cw + 8f, 74f, cw, colony.Brood.Count.ToString(), "розплід", Palette.Text);
            var queen = colony.Queen;
            string queenState = queen == null ? "немає" : queen.Health < 0.5f ? "слабка" : "ок";
            var queenColour = queen == null ? Palette.Danger : queen.Health < 0.5f ? Palette.Amber : Palette.Ok;
            StatChip(ContentX + 2f * (cw + 8f), 74f, cw, queenState, "матка", queenColour);

            var region = new Rect(14f, 120f, 362f, 262f);
            DrawView(region.x, region.y, region.width, region.height);
            ColonyLabels(region);

            string hint = game.FollowedAntId >= 0
                ? "Стежиш за мурашкою · натисни поруч, щоб відпустити"
                : "Натисни на мурашку, щоб подивитися, що вона робить";
            ui.Text(ContentX, 384f, ContentW, 16f, hint, ui.Style(FontKind.Body, 12f, Palette.Muted, TextAnchor.MiddleCenter));

            var climate = colony.Climate;
            float days = colony.FoodDays;
            GaugeColumn(0, Mathf.InverseLerp(10f, 35f, climate.Temperature), Palette.Orange, $"{climate.Temperature:0}°", "Тепло",
                $"норма {CareRules.IdealTemperatureMin:0}–{CareRules.IdealTemperatureMax:0}");
            GaugeColumn(1, climate.Humidity / 100f, Palette.Blue, $"{climate.Humidity:0}%", "Волога",
                $"норма {CareRules.IdealHumidityMin:0}–{CareRules.IdealHumidityMax:0}");
            GaugeColumn(2, days / 7f, Palette.Amber, days < 1f ? "<1 дн" : $"{(int)days} дн", "Корм", "запас");
            GaugeColumn(3, colony.Cleanliness / 100f, Palette.Green, $"{colony.Cleanliness:0}%", "Чистота", "смітник");

            AlertCard(colony, 516f);
            TabBar(GameScreen.Colony);

            if (gear)
                game.SettingsOpen = !game.SettingsOpen;
            if (game.SettingsOpen)
                SettingsPopover();
        }

        void StatChip(float x, float y, float w, string value, string label, Color valueColour)
        {
            ui.Panel(x, y, w, 40f, Palette.Card, Palette.CardBorder, 2f, 14f);
            var v = ui.Style(FontKind.Heading, 15f, valueColour, TextAnchor.MiddleLeft);
            var l = ui.Style(FontKind.Body, 12f, Palette.Muted, TextAnchor.MiddleLeft);
            float vw = ui.Measure(value, v), lw = ui.Measure(label, l);
            float start = x + (w - vw - 6f - lw) * 0.5f;
            ui.Text(start, y, vw + 2f, 40f, value, v);
            ui.Text(start + vw + 6f, y + 1f, lw + 2f, 40f, label, l);
        }

        void GaugeColumn(int index, float fraction, Color colour, string value, string label, string note)
        {
            float x = 14f + index * 94f;
            ui.Gauge(x + 8f, 408f, 64f, fraction, colour, value);
            ui.Text(x - 6f, 474f, 92f, 16f, label, ui.Style(FontKind.Strong, 12f, Palette.Text, TextAnchor.MiddleCenter));
            ui.Text(x - 6f, 489f, 92f, 15f, note, ui.Style(FontKind.Body, 11f, Palette.Muted, TextAnchor.MiddleCenter));
        }

        void AlertCard(Colony colony, float y)
        {
            var (message, button, action) = Alert(colony);
            var style = ui.Style(FontKind.Body, 13f, Palette.Text, TextAnchor.MiddleLeft, true);
            var buttonStyle = ui.Style(FontKind.Strong, 14f, Palette.DarkText, TextAnchor.MiddleCenter);
            float bw = button != null ? ui.Measure(button, buttonStyle) + 32f : 0f;
            float textW = ContentW - 24f - (button != null ? bw + 10f : 0f);
            float th = ui.MeasureHeight(message, style, textW);
            float h = Mathf.Max(th, button != null ? 44f : 0f) + 24f;
            ui.Panel(ContentX, y, ContentW, h, Palette.AlertCard, Palette.Amber, 2f, 16f, true);
            ui.Text(ContentX + 12f, y + (h - th) * 0.5f, textW, th, message, style);
            if (button != null && ui.AmberButton(ContentX + ContentW - 12f - bw, y + (h - 44f) * 0.5f, bw, 44f, button, FontKind.Strong, 14f, 12f))
                action();
        }

        (string message, string button, Action action) Alert(Colony colony)
        {
            if (!colony.IsQueenAlive)
                return ("Матка загинула. Без неї колонія не зростатиме.", "Нова колонія", game.NewColony);
            if (colony.HasLeftovers)
                return ("На арені залишки цвіркуна. Прибери, поки не зʼявилась пліснява.", "Прибрати", game.Clean);

            var issues = colony.Wellbeing.Issues;
            if (issues.Count > 0)
            {
                var c = colony.Climate;
                switch (issues[0])
                {
                    case CareIssue.TooDry:
                        return ($"Гніздо пересихає: вологість {c.Humidity:0}%. Долий води у водяну камеру.", "Долити", game.Water);
                    case CareIssue.TooCold:
                        return ($"Холодно: {c.Temperature:0}°. Увімкни нагрівач під ареною.", "Нагріти",
                            () => game.SetHeater(c.Heater == HeaterMode.Off ? HeaterMode.Low : HeaterMode.High));
                    case CareIssue.TooHot:
                        return ($"Спекотно: {c.Temperature:0}°. Зменш нагрів, щоб розплід не перегрівся.", "Зменшити",
                            () => game.SetHeater(c.Heater == HeaterMode.High ? HeaterMode.Low : HeaterMode.Off));
                    case CareIssue.NoSeeds:
                    case CareIssue.Starving:
                        return ("Комори порожні. Насип насіння на арену, поки колонія не голодує.", "Насипати", () => game.PlaceFood(FoodKind.Seeds));
                    case CareIssue.Dirty:
                        return ($"У гнізді брудно: чистота {colony.Cleanliness:0}%. Прибери смітник, поки не зʼявилась пліснява.", "Прибрати", game.Clean);
                    case CareIssue.Mould:
                    case CareIssue.TooHumid:
                        return ($"Забагато вологи ({c.Humidity:0}%) — ризик плісняви. Поки не доливай воду.", null, null);
                }
            }

            int eggs = colony.CountBrood(BroodStage.Egg);
            return ($"Колонія в нормі: матка відклала {Texts.Count(eggs, "яйце", "яйця", "яєць")}, робітниці носять насіння в комори.", null, null);
        }

        void ColonyLabels(Rect region)
        {
            var colony = game.Colony;
            var queen = colony.Queen;
            bool following = game.FollowedAntId >= 0;
            if (queen != null && !following)
            {
                int eggs = colony.CountBrood(BroodStage.Egg);
                Label(NestView.ToWorld(queen.Position), new Vector2(-30f, 42f), $"Матка і {Texts.Count(eggs, "яйце", "яйця", "яєць")}", Palette.PillDefault, region);
            }

            Chamber store = null;
            foreach (var s in colony.Nest.SeedStores)
                if (store == null || colony.SeedsInStore(s.Id) > colony.SeedsInStore(store.Id))
                    store = s;
            if (store != null && !following)
                Label(NestView.ToWorld(store.Center), new Vector2(26f, 40f), "Комора з насінням", Palette.PillDefault, region);

            int highlighted = game.FollowedAntId >= 0 ? game.FollowedAntId : game.SpotlightAntId;
            var ant = highlighted >= 0 ? colony.FindAnt(highlighted) : null;
            if (ant != null)
                Label(NestView.ToWorld(ant.Position), new Vector2(0f, -56f), Texts.MapLabel(colony, ant), Palette.PillHighlight, region);
        }

        void Label(Vector2 world, Vector2 offset, string text, Color fill, Rect region)
        {
            var screen = game.WorldToScreen(world);
            if (screen == null)
                return;
            var anchor = ui.ToDesign(screen.Value);
            if (!region.Contains(anchor))
                return;
            float w = ui.Measure(text, ui.Style(FontKind.Strong, 11.5f, Palette.Ink, TextAnchor.MiddleCenter)) + 24f;
            var centre = anchor + offset;
            centre.x = Mathf.Clamp(centre.x, region.xMin + w * 0.5f + 2f, region.xMax - w * 0.5f - 2f);
            centre.y = Mathf.Clamp(centre.y, region.yMin + 14f, region.yMax - 14f);
            ui.MapLabel(anchor, centre, text, fill);
        }

        void SettingsPopover()
        {
            float x = 190f, y = 66f, w = 182f;
            ui.Panel(x, y, w, 122f, Palette.Card, Palette.CardBorder, 2f, 16f, true);
            if (ui.DarkButton(x + 12f, y + 12f, w - 24f, 44f, $"Швидкість ×{game.Speed:0}", FontKind.Strong, 14f, 12f))
                game.ToggleSpeed();
            if (ui.AmberButton(x + 12f, y + 64f, w - 24f, 44f, "Нова колонія", FontKind.Strong, 14f, 12f))
                game.NewColony();

            var e = Event.current;
            if (e.type == EventType.MouseDown && !ui.R(x, y, w, 122f).Contains(e.mousePosition) && !ui.R(328f, 16f, 44f, 44f).Contains(e.mousePosition))
                game.SettingsOpen = false;
        }

        // ================================================================ 3. ant close-up

        void DrawAnt()
        {
            var colony = game.Colony;
            var ant = colony.FindAnt(game.SelectedAntId);
            if (ui.IconButton(ContentX, 16f, 44f, Icon.Back) && !renaming)
            {
                game.GoTo(GameScreen.Colony);
                return;
            }

            if (ant == null)
            {
                ui.Text(74f, 26f, 300f, 26f, "Мурашки немає", ui.Style(FontKind.Heading, 19f, Palette.Text));
                ui.Text(ContentX, 90f, ContentW, 40f, "Вона загинула або зникла з колонії.", ui.Style(FontKind.Body, 14f, Palette.Muted, TextAnchor.UpperLeft, true));
                return;
            }

            ui.Text(74f, 16f, 300f, 28f, Texts.AntTitle(ant), ui.Style(FontKind.Heading, 19f, Palette.Text));
            ui.Text(74f, 44f, 300f, 18f, Texts.ChamberWithLevel(colony.Nest.Get(ant.ChamberId), ant), ui.Style(FontKind.Body, 13f, Palette.Muted));

            Lens(ant);
            Tag(Texts.SizeTag(ant));

            float cw = (ContentW - 16f) / 3f;
            InfoChip(ContentX, 352f, cw, "Вік", Texts.Age(ant));
            InfoChip(ContentX + cw + 8f, 352f, cw, "Розмір", $"{Texts.SizeMillimetres(ant)} мм");
            InfoChip(ContentX + 2f * (cw + 8f), 352f, cw, "Роль", Texts.Role(ant.Role));

            // what she is doing now
            float y = 414f;
            string doing = "Зараз: " + Texts.Activity(colony, ant);
            var doingStyle = ui.Style(FontKind.Strong, 15f, Palette.Text, TextAnchor.UpperLeft, true);
            float doingH = ui.MeasureHeight(doing, doingStyle, ContentW - 28f - 40f);
            string fact = Texts.Fact(ant);
            var factStyle = ui.Style(FontKind.Body, 13f, Palette.Soft, TextAnchor.UpperLeft, true);
            float factH = ui.MeasureHeight(fact, factStyle, ContentW - 28f);
            float h = 12f + doingH + 8f + 12f + 8f + factH + 14f;
            int pct = Mathf.RoundToInt(ant.TaskProgress * 100f);
            ui.Panel(ContentX, y, ContentW, h, Palette.Card, Palette.CardBorder, 2f, 18f, true);
            ui.Text(ContentX + 14f, y + 12f, ContentW - 28f - 40f, doingH, doing, doingStyle);
            ui.Text(ContentX + 14f, y + 14f, ContentW - 28f, 18f, $"{pct}%", ui.Style(FontKind.Strong, 12f, Palette.Amber, TextAnchor.UpperRight));
            float barY = y + 12f + doingH + 8f;
            ui.Panel(ContentX + 14f, barY, ContentW - 28f, 12f, Palette.Track, Palette.Shadow, 2f, 6f);
            float fill = (ContentW - 32f) * ant.TaskProgress;
            if (fill > 1f)
                ui.Panel(ContentX + 16f, barY + 2f, fill, 8f, Palette.Amber, Palette.Amber, 0f, Mathf.Min(4f, fill * 0.5f));
            ui.Text(ContentX + 14f, barY + 20f, ContentW - 28f, factH, fact, factStyle);

            // today's diary
            float ty = y + h + 14f;
            ui.Text(ContentX, ty, ContentW, 20f, "Сьогодні", ui.Style(FontKind.Heading, 14f, Palette.Text));
            float listY = ty + 26f;
            float bottom = ui.Height - 24f - 54f - 8f;
            int today = colony.Day;
            int shown = 0;
            for (int i = ant.Diary.Count - 1; i >= 0 && listY + 24f <= bottom; i--)
            {
                var entry = ant.Diary[i];
                if (1 + (int)(entry.Time / Colony.DayLength) != today)
                    continue;
                ui.Panel(ContentX, listY, 46f, 24f, Palette.Track, Palette.CardBorder, 1.5f, 12f);
                ui.Text(ContentX, listY, 46f, 24f, Texts.Clock(entry.Time), ui.Style(FontKind.Strong, 11f, Palette.Amber, TextAnchor.MiddleCenter));
                ui.Text(ContentX + 56f, listY, ContentW - 56f, 24f, Texts.Diary(entry), ui.Style(FontKind.Body, 13f, Palette.Text, TextAnchor.MiddleLeft));
                listY += 30f;
                shown++;
            }

            if (shown == 0)
                ui.Text(ContentX, listY, ContentW, 24f, "Сьогодні вона ще нічого не встигла.", ui.Style(FontKind.Body, 13f, Palette.Muted, TextAnchor.MiddleLeft));

            float by = ui.Height - 24f - 54f;
            float followW = (ContentW - 10f) * 1.3f / 2.3f;
            if (ui.AmberButton(ContentX, by, followW, 54f, "Стежити за нею") && !renaming)
                game.Follow(ant.Id);
            if (ui.DarkButton(ContentX + followW + 10f, by, ContentW - followW - 10f, 54f, "Дати імʼя") && !renaming)
            {
                renaming = true;
                renameText = ant.Nickname ?? "";
            }

            if (renaming)
                RenameDialog(ant);
        }

        void Lens(Ant ant)
        {
            const float x = 57f, y = 68f, size = 276f;
            float k = size / 300f;
            ui.Image(x, y, size, size, Art.LensBackground(game.Substrate));

            // a worker walking past, as in the mockup
            float t = now % 7f / 7f;
            var a = new Vector2(-40f, 262f);
            var b = new Vector2(120f, 244f);
            var c = new Vector2(330f, 260f);
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude, d = t * (l1 + l2);
            var pos = d < l1 ? Vector2.Lerp(a, b, d / l1) : Vector2.Lerp(b, c, (d - l1) / l2);
            var dir = d < l1 ? b - a : c - b;
            float alpha = Mathf.Clamp01((126f - (pos - new Vector2(150f, 150f)).magnitude) / 14f);
            if (alpha > 0f)
            {
                const float scale = 3.2f;
                var rect = new Rect(x + (pos.x - 8f * scale) * k, y + (pos.y - 7f * scale) * k, 20f * scale * k, 14f * scale * k);
                ui.ImageRotated(rect, new Vector2(x + pos.x * k, y + pos.y * k), Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, Art.WorkerTexture, alpha);
            }

            bool queen = ant.Role == AntRole.Queen;
            bool seed = !queen && (ant.CarryingSeed || ant.Task == AntTask.MillingSeed || ant.Task == AntTask.StoringSeed);
            var origin = new Vector2(x + 152f * k, y + 192f * k);
            float s = (queen ? 0.66f : 0.76f) * k;
            var bounds = Art.BigAntBounds;
            var antRect = new Rect(origin.x + bounds.xMin * s, origin.y - bounds.yMax * s, bounds.width * s, bounds.height * s);
            float wiggle = (ant.IsMoving || ant.Task == AntTask.MillingSeed ? 3f : 1.2f) * Mathf.Sin(now * Mathf.PI * 2f / 0.9f);
            ui.ImageRotated(antRect, origin, -12f + wiggle, Art.BigAnt(queen, seed));

            ui.Image(x, y, size, size, Art.LensFrame);
        }

        void Tag(string text)
        {
            var style = ui.Style(FontKind.Strong, 12f, Palette.DarkText, TextAnchor.MiddleCenter);
            float w = ui.Measure(text, style) + 24f;
            var rect = new Rect(Ui.FrameWidth - 22f - w, 82f, w, 30f);
            var matrix = GUI.matrix;
            GUIUtility.RotateAroundPivot(4f, ui.R(rect).center);
            ui.Panel(rect, Palette.Amber, Palette.Shadow, 2f, 12f);
            ui.Text(rect.x, rect.y, rect.width, rect.height, text, style);
            GUI.matrix = matrix;
        }

        void InfoChip(float x, float y, float w, string label, string value)
        {
            ui.Panel(x, y, w, 50f, Palette.Card, Palette.CardBorder, 2f, 14f);
            ui.Text(x + 12f, y + 8f, w - 16f, 16f, label, ui.Style(FontKind.Body, 11f, Palette.Muted));
            ui.Text(x + 12f, y + 25f, w - 16f, 18f, value, ui.Style(FontKind.Heading, 13f, Palette.Text));
        }

        void RenameDialog(Ant ant)
        {
            ui.Fill(-200f, -50f, Ui.FrameWidth + 400f, ui.Height + 100f, new Color(0f, 0f, 0f, 0.6f));
            float y = 250f;
            ui.Panel(30f, y, 330f, 176f, Palette.Card, Palette.CardBorder, 2f, 18f, true);
            ui.Text(46f, y + 16f, 298f, 22f, "Імʼя для мурашки", ui.Style(FontKind.Heading, 15f, Palette.Text));
            ui.Panel(46f, y + 50f, 298f, 48f, Palette.Track, Palette.Shadow, 2f, 12f);
            textField ??= new GUIStyle();
            var fieldStyle = ui.Style(FontKind.Strong, 15f, Palette.Text, TextAnchor.MiddleLeft);
            textField.font = fieldStyle.font;
            textField.fontSize = fieldStyle.fontSize;
            textField.normal.textColor = Palette.Text;
            textField.alignment = TextAnchor.MiddleLeft;
            textField.padding = new RectOffset(Mathf.RoundToInt(12f * ui.S), Mathf.RoundToInt(12f * ui.S), 0, 0);
            GUI.SetNextControlName("rename");
            renameText = GUI.TextField(ui.R(46f, y + 50f, 298f, 48f), renameText, 24, textField);
            GUI.FocusControl("rename");
            if (ui.AmberButton(46f, y + 112f, 160f, 48f, "Зберегти", FontKind.Strong, 14f, 12f))
            {
                game.Rename(ant.Id, renameText);
                renaming = false;
            }

            if (ui.DarkButton(216f, y + 112f, 128f, 48f, "Скасувати", FontKind.Strong, 14f, 12f))
                renaming = false;
        }

        // ================================================================ 4. care

        void DrawCare()
        {
            var colony = game.Colony;
            var climate = colony.Climate;
            ui.Text(ContentX, 16f, 200f, 30f, "Догляд", ui.Style(FontKind.Heading, 22f, Palette.Text));
            int toWinter = Mathf.Max(1, Texts.HibernationDay - colony.Day);
            ui.Pill(Ui.FrameWidth - ContentX, 17f, $"Зимівля через {Texts.Days(toWinter)}", Icon.Snowflake, Palette.WinterFill, Palette.Blue, Palette.WinterText);

            var region = new Rect(14f, 52f, 362f, 214f);
            DrawView(region.x, region.y, region.width, region.height);
            int stacked = 0;
            foreach (var item in colony.ArenaItems)
            {
                if (stacked == 2)
                    break;
                string text = item.Kind switch
                {
                    ArenaItemKind.Leftovers => "Залишки цвіркуна",
                    ArenaItemKind.Cricket => "Цвіркун",
                    _ => "Медова вода"
                };
                Label(NestView.ToWorld(item.Position), new Vector2(-90f, -18f - 30f * stacked), text,
                    item.Kind == ArenaItemKind.Leftovers ? Palette.PillLeftovers : Palette.PillDefault, region);
                stacked++;
            }

            Label(game.Nest.WaterAnchor, new Vector2(30f, 26f), "Водяна камера", Palette.PillWater, region);

            // humidity card
            float y = 276f, h = 142f, w = (ContentW - 10f) * 0.5f;
            ui.Panel(ContentX, y, w, h, Palette.Card, Palette.CardBorder, 2f, 18f, true);
            ui.Text(ContentX + 12f, y + 10f, w - 24f, 16f, "Вологість гнізда", ui.Style(FontKind.Strong, 12f, Palette.Muted));
            ui.Text(ContentX + 12f, y + 28f, w - 24f, 28f, $"{climate.Humidity:0}%", ui.Style(FontKind.Heading, 20f, Palette.Text));
            float barX = ContentX + 12f, barW = w - 24f, barY = y + 64f;
            ui.Panel(barX, barY, barW, 10f, Palette.Track, Palette.Shadow, 2f, 5f);
            ui.Fill(barX + 2f + (barW - 4f) * CareRules.IdealHumidityMin / 100f, barY + 2f,
                (barW - 4f) * (CareRules.IdealHumidityMax - CareRules.IdealHumidityMin) / 100f, 6f, Palette.IdealZone);
            ui.Panel(barX + barW * climate.Humidity / 100f - 2f, barY - 3f, 4f, 16f, Palette.Text, Palette.Text, 0f, 2f);
            ui.Panel(barX, y + h - 12f - 44f, barW, 44f, Palette.WaterButton, Palette.Shadow, 2f, 12f, true);
            var waterStyle = ui.Style(FontKind.Strong, 14f, Palette.WaterText, TextAnchor.MiddleLeft);
            float waterW = ui.Measure("Долити воду", waterStyle);
            float waterX = barX + (barW - 22f - waterW) * 0.5f;
            ui.Icon(Icon.Drop, waterX, y + h - 12f - 44f + 14f, 16f, Palette.WaterText);
            ui.Text(waterX + 22f, y + h - 12f - 44f, waterW + 4f, 44f, "Долити воду", waterStyle);
            if (ui.Hit(barX, y + h - 12f - 44f, barW, 44f))
                game.Water();

            // temperature card
            float x2 = ContentX + w + 10f;
            ui.Panel(x2, y, w, h, Palette.Card, Palette.CardBorder, 2f, 18f, true);
            ui.Text(x2 + 12f, y + 10f, w - 24f, 16f, "Гніздо / арена", ui.Style(FontKind.Strong, 12f, Palette.Muted));
            ui.Text(x2 + 12f, y + 28f, w - 24f, 28f, $"{climate.Temperature:0}° / {climate.ArenaTemperature:0}°", ui.Style(FontKind.Heading, 20f, Palette.Text));
            ui.Text(x2 + 12f, y + 60f, w - 24f, 16f, "Нагрівач під ареною", ui.Style(FontKind.Body, 11f, Palette.Muted));
            float segY = y + h - 12f - 44f, segW = (w - 24f) / 3f;
            ui.Panel(x2 + 12f, segY, w - 24f, 44f, Palette.Track, Palette.Shadow, 2f, 12f);
            for (int i = 0; i < 3; i++)
            {
                var mode = (HeaterMode)i;
                float sx = x2 + 12f + i * segW;
                bool active = climate.Heater == mode;
                if (active)
                    ui.Panel(sx + (i == 0 ? 0f : 1f), segY, segW - (i == 0 ? 0f : 1f), 44f, Palette.Orange, Palette.Shadow, 2f, i == 1 ? 0f : 12f);
                if (i > 0)
                    ui.Fill(sx, segY, 2f, 44f, Palette.Shadow);
                ui.Text(sx, segY, segW, 44f, Texts.Heater(mode), ui.Style(FontKind.Strong, 12f, active ? Palette.DarkText : Palette.Text, TextAnchor.MiddleCenter));
                if (ui.Hit(sx, segY, segW, 44f))
                    game.SetHeater(mode);
            }

            // feeding
            ui.Text(ContentX, 432f, ContentW, 22f, "Годування", ui.Style(FontKind.Heading, 15f, Palette.Text));
            float fw = (ContentW - 16f) / 3f, fy = 460f;
            for (int i = 0; i < Foods.Length; i++)
            {
                var food = Foods[i];
                float fx = ContentX + i * (fw + 8f);
                bool selected = game.SelectedFood == food;
                if (selected)
                    ui.Panel(fx, fy, fw, 76f, Palette.CardSelected, Palette.Amber, 2.5f, 16f, true);
                else
                    ui.Panel(fx, fy, fw, 76f, Palette.Card, Palette.CardBorder, 2f, 16f);
                ui.Image(fx + (fw - 34f) * 0.5f, fy + 12f, 34f, 28f, Art.FoodIcon(food));
                var nameStyle = ui.Style(FontKind.Strong, 13f, Palette.Text, TextAnchor.MiddleLeft);
                var noteStyle = ui.Style(FontKind.Strong, 13f, Palette.Muted, TextAnchor.MiddleLeft);
                string name = Texts.Food(food), note = " " + Texts.FoodNote(food);
                float nw = ui.Measure(name, nameStyle), ow = ui.Measure(note, noteStyle);
                float tx = fx + (fw - nw - ow) * 0.5f;
                ui.Text(tx, fy + 44f, nw + 2f, 20f, name, nameStyle);
                ui.Text(tx + nw, fy + 44f, ow + 2f, 20f, note, noteStyle);
                if (ui.Hit(fx, fy, fw, 76f))
                    game.SelectedFood = food;
            }

            float by = fy + 76f + 12f, placeW = (ContentW - 10f) * 1.4f / 2.4f;
            if (ui.AmberButton(ContentX, by, placeW, 50f, "Покласти на арену"))
                game.PlaceFood();
            float cx = ContentX + placeW + 10f, cw = ContentW - placeW - 10f;
            ui.Panel(cx, by, cw, 50f, Palette.Card, Palette.CardBorder, 2f, 16f, true);
            var cleanStyle = ui.Style(FontKind.Strong, 14f, Palette.Text, TextAnchor.MiddleLeft);
            var pctStyle = ui.Style(FontKind.Strong, 14f, Palette.CleanValue, TextAnchor.MiddleLeft);
            string pct = $" {colony.Cleanliness:0}%";
            float lw = ui.Measure("Почистити", cleanStyle), pw = ui.Measure(pct, pctStyle);
            float lx = cx + (cw - lw - pw) * 0.5f;
            ui.Text(lx, by, lw + 2f, 50f, "Почистити", cleanStyle);
            ui.Text(lx + lw, by, pw + 2f, 50f, pct, pctStyle);
            if (ui.Hit(cx, by, cw, 50f))
                game.Clean();

            TabBar(GameScreen.Care);
        }

        // ================================================================ journal and shop

        void DrawJournal()
        {
            var colony = game.Colony;
            ui.Text(ContentX, 16f, 300f, 30f, "Журнал", ui.Style(FontKind.Heading, 22f, Palette.Text));
            ui.Text(ContentX, 47f, 300f, 18f, $"Події колонії · день {colony.Day}", ui.Style(FontKind.Body, 13f, Palette.Muted));

            float y = 80f, bottom = ui.Height - 16f - 62f - 12f;
            var style = ui.Style(FontKind.Body, 13f, Palette.Text, TextAnchor.UpperLeft, true);
            for (int i = colony.Events.Count - 1; i >= 0; i--)
            {
                var e = colony.Events[i];
                string text = Texts.Event(colony, e);
                float th = ui.MeasureHeight(text, style, ContentW - 24f - 82f);
                float h = Mathf.Max(24f, th) + 20f;
                if (y + h > bottom)
                    break;
                ui.Panel(ContentX, y, ContentW, h, Palette.Card, Palette.CardBorder, 2f, 14f);
                ui.Panel(ContentX + 10f, y + 10f, 72f, 24f, Palette.Track, Palette.CardBorder, 1.5f, 12f);
                ui.Text(ContentX + 10f, y + 10f, 72f, 24f, $"д{1 + (int)(e.Time / Colony.DayLength)} {Texts.Clock(e.Time)}",
                    ui.Style(FontKind.Strong, 11f, Palette.Amber, TextAnchor.MiddleCenter));
                ui.Text(ContentX + 92f, y + 10f + Mathf.Max(0f, (24f - th) * 0.5f), ContentW - 104f, th, text, style);
                y += h + 8f;
            }

            TabBar(GameScreen.Journal);
        }

        void DrawShop()
        {
            ui.Text(ContentX, 16f, 300f, 30f, "Магазин", ui.Style(FontKind.Heading, 22f, Palette.Text));
            ui.Text(ContentX, 47f, ContentW, 18f, "У прототипі покупок поки немає.", ui.Style(FontKind.Body, 13f, Palette.Muted));
            ShopCard(84f, "Чорний садовий мураха", "Lasius niger · скоро");
            ShopCard(164f, "Деревоточець", "Camponotus · скоро");
            ShopCard(244f, "Формікарії «Мох», «Лава», «Дуб»", "Уже твої — обираються на старті");
            TabBar(GameScreen.Shop);
        }

        void ShopCard(float y, string title, string note)
        {
            ui.DashedPanel(ContentX, y, ContentW, 68f, Palette.Card, Palette.LockedBorder, 18f);
            ui.Icon(Icon.Lock, ContentX + 16f, y + 24f, 20f, Palette.Muted);
            ui.Text(ContentX + 50f, y + 14f, ContentW - 60f, 20f, title, ui.Style(FontKind.Strong, 14f, Palette.Text));
            ui.Text(ContentX + 50f, y + 36f, ContentW - 60f, 18f, note, ui.Style(FontKind.Body, 12f, Palette.Muted, italic: true));
        }

        // ================================================================ shared

        void DrawView(float x, float y, float w, float h)
        {
            var rect = ui.R(x, y, w, h);
            game.ShowView(rect);
            if (ui.IsRepaint && game.View != null)
                GUI.DrawTexture(rect, game.View, ScaleMode.StretchToFill, true);
        }

        void TabBar(GameScreen active)
        {
            float y = ui.Height - 16f - 62f;
            ui.Panel(14f, y, 362f, 62f, Palette.Card, Palette.CardBorder, 2f, 22f, true);
            var tabs = new (Icon icon, string label, GameScreen screen)[]
            {
                (Icon.Colony, "Колонія", GameScreen.Colony), (Icon.Drop, "Догляд", GameScreen.Care),
                (Icon.Journal, "Журнал", GameScreen.Journal), (Icon.Shop, "Магазин", GameScreen.Shop)
            };
            float slot = 362f / tabs.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                var (icon, label, screen) = tabs[i];
                float tx = 14f + i * slot + (slot - 76f) * 0.5f, ty = y + 9f;
                bool on = screen == active;
                if (on)
                    ui.Panel(tx, ty, 76f, 44f, Palette.Amber, Palette.Shadow, 2f, 14f);
                var colour = on ? Palette.DarkText : Palette.Muted;
                ui.Icon(icon, tx + 28f, ty + 4f, 20f, colour);
                ui.Text(tx, ty + 25f, 76f, 15f, label, ui.Style(on ? FontKind.Strong : FontKind.Body, 11f, colour, TextAnchor.MiddleCenter));
                if (ui.Hit(tx, ty, 76f, 44f))
                    game.GoTo(screen);
            }
        }
    }
}
