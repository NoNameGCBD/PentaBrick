using System;
using System.Collections.Generic;
using PentaBrick.Core;
using PentaBrick.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace PentaBrick.View
{
    public sealed partial class GameUI
    {
        // 평면도 카드 이름: 어느 방향에서 본 그림인지. 튜토리얼·문제 설명의 "앞 평면도" 같은 말과 맞춘다.
        private static readonly string[] BlueprintNames = { "위에서", "앞에서", "뒤에서", "왼쪽에서", "오른쪽에서" };
        private string utilityPopup;

        private static void Stretch(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = element.style.top = element.style.bottom = 0;
        }

        private static void UseFont(VisualElement element, string name)
        {
            var font = Resources.Load<Font>("Fonts/" + name);
            if (font == null) return;
            // 라틴 글꼴에 없는 글자(한글, ★)가 있으면 기본 글꼴을 둔다. WebGL에는 대신 그려 줄 OS 글꼴이 없어 빈 네모가 된다.
            // shortcut: 한글 음절과 ★만 본다, 다른 기호를 숫자 글꼴 라벨에 넣으면 여기에 추가
            if (element is Label label && Array.Exists(label.text.ToCharArray(), c => c == '★' || (c >= '가' && c <= '힣'))) return;
            element.style.unityFontDefinition = FontDefinition.FromFont(font);
        }

        private static Color Ink(float alpha) => new Color(TextColor.r, TextColor.g, TextColor.b, alpha);

        /// <summary>용지 위에 놓인 도면 한 장. 정보 패널은 얇은 선, 창(strong)은 먹선으로 테두리를 두른다.</summary>
        private static void Sheet(VisualElement element, bool strong = false)
        {
            element.style.backgroundColor = PanelColor;
            Round(element, strong ? 10 : 8);
            Border(element, strong ? TextColor : Ink(0.22f), strong ? 2 : 1);
        }

        /// <summary>
        /// 누르는 것은 자판처럼: 먹선 테두리와 아래로 3px 밀린 단단한 그림자. 정보 패널에는 쓰지 않는다.
        /// 그림자는 버튼 바깥(아래 가장자리와 3px 아래 사이)만 칠한다. 자식을 붙이면 글자 버튼의 자동 너비가 바뀌어 직접 그린다.
        /// </summary>
        private static void Bevel(VisualElement element, Color color)
        {
            Border(element, color == CardColor ? TextColor : Color.Lerp(color, Color.black, 0.35f), 2);
            if (!(element is Button)) return;
            element.style.overflow = Overflow.Visible;
            element.generateVisualContent += context =>
            {
                float w = element.layout.width, h = element.layout.height;
                if (w <= 0 || h <= 0 || !element.enabledInHierarchy) return;
                const float drop = 3f;
                float r = Mathf.Min(element.resolvedStyle.borderBottomLeftRadius, h / 2);
                var painter = context.painter2D;
                painter.fillColor = Ink(0.9f);
                painter.BeginPath();
                painter.MoveTo(new Vector2(0, h - r));
                painter.LineTo(new Vector2(0, h - r + drop));
                painter.QuadraticCurveTo(new Vector2(0, h + drop), new Vector2(r, h + drop));
                painter.LineTo(new Vector2(w - r, h + drop));
                painter.QuadraticCurveTo(new Vector2(w, h + drop), new Vector2(w, h - r + drop));
                painter.LineTo(new Vector2(w, h - r));
                painter.QuadraticCurveTo(new Vector2(w, h), new Vector2(w - r, h));
                painter.LineTo(new Vector2(r, h));
                painter.QuadraticCurveTo(new Vector2(0, h), new Vector2(0, h - r));
                painter.ClosePath();
                painter.Fill();
            };
        }

        /// <summary>선택 표시: 도면에 연필로 동그라미를 친 것처럼 바깥에 한 겹 더 두른 선.</summary>
        private static void GlowRing(VisualElement element, Color color)
        {
            var halo = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(halo);
            halo.style.left = halo.style.right = halo.style.top = halo.style.bottom = -6;
            Round(halo, 14);
            Border(halo, color, 2);
            element.Add(halo);
        }

        private static void KeyBadge(VisualElement button, string key)
        {
            var badge = new Label(key) { pickingMode = PickingMode.Ignore };
            badge.AddToClassList("key-badge");
            badge.style.position = Position.Absolute;
            badge.style.top = -7;
            badge.style.left = -5;
            badge.style.backgroundColor = TextColor;
            badge.style.color = PageColor;
            badge.style.fontSize = 9;
            badge.style.paddingLeft = badge.style.paddingRight = 4;
            Round(badge, 4);
            UseFont(badge, "SpaceGrotesk-Static");
            button.Add(badge);
        }

        private static void AddCornerBadge(VisualElement element, string text, Color color)
        {
            var badge = new Label(text) { pickingMode = PickingMode.Ignore };
            badge.style.position = Position.Absolute;
            badge.style.right = -5;
            badge.style.top = -7;
            badge.style.backgroundColor = color;
            badge.style.color = Color.white;
            badge.style.fontSize = 9;
            badge.style.unityFontStyleAndWeight = FontStyle.Bold;
            badge.style.paddingLeft = badge.style.paddingRight = 4;
            Round(badge, 5);
            element.Add(badge);
        }

        private static void TileHighlight(VisualElement square, int cell)
        {
            var shine = new VisualElement { pickingMode = PickingMode.Ignore };
            shine.style.position = Position.Absolute;
            shine.style.left = shine.style.right = 1;
            shine.style.top = 1;
            shine.style.height = Mathf.Max(1, cell * 0.12f);
            shine.style.backgroundColor = new Color(1, 1, 1, 0.3f);
            Round(shine, 2);
            square.Add(shine);
            square.style.borderBottomColor = new Color(0, 0, 0, 0.3f);
            square.style.borderBottomWidth = cell >= 20 ? 3 : 2;
        }

        private VisualElement DockGroup(VisualElement parent, string caption, bool fullRow = false)
        {
            var group = new VisualElement { pickingMode = PickingMode.Ignore };
            group.style.alignItems = Align.Center;
            group.style.marginLeft = group.style.marginRight = portrait ? 4 : 7;
            group.style.marginTop = group.style.marginBottom = 4;
            if (fullRow) group.style.width = Length.Percent(100);
            // 글자 제목 대신 얇은 구분선으로 묶음을 나눈다.
            if (!portrait && parent.childCount > 0)
            {
                group.style.borderLeftWidth = 1;
                group.style.borderLeftColor = Ink(0.18f);
                group.style.paddingLeft = 12;
            }
            parent.Add(group);
            var buttons = Row(group);
            buttons.pickingMode = PickingMode.Ignore;
            buttons.style.justifyContent = Justify.Center;
            return buttons;
        }

        /// <summary>
        /// 위쪽 HUD. 오른쪽 위에 도면의 표제란(문제 이름 | 시간 | 점수), 그 아래 새 문제·공유·도움말,
        /// 오른쪽 가운데에 층 선택(엘리베이터처럼 위층이 위). 왼쪽 위는 일시정지.
        /// </summary>
        private void BuildArcadeTopHud()
        {
            var hud = new VisualElement { name = "hud", pickingMode = PickingMode.Ignore };
            hud.style.position = Position.Absolute;
            hud.style.top = portrait ? 12 : 18;
            hud.style.left = hud.style.right = portrait ? 10 : 22;
            hud.style.alignItems = portrait ? Align.Stretch : Align.FlexEnd;
            root.Add(hud);

            var block = Row(hud);
            block.name = "top-capsule";
            block.style.alignItems = Align.Stretch;
            Sheet(block, true);
            Round(block, 6);
            VisualElement Cell(bool last = false)
            {
                var cell = new VisualElement();
                cell.style.justifyContent = Justify.Center;
                cell.style.paddingLeft = cell.style.paddingRight = portrait ? 10 : 14;
                cell.style.paddingTop = cell.style.paddingBottom = 6;
                if (!last) { cell.style.borderRightWidth = 1; cell.style.borderRightColor = Ink(0.3f); }
                block.Add(cell);
                return cell;
            }
            var name = Cell();
            if (portrait) name.style.flexGrow = 1;
            string[] title = PuzzleTitle();
            Text(name, title[0], 13, true);
            if (title[1] != "") UseFont(Text(name, title[1], 11, false, DimColor), "SpaceGrotesk-Static");
            var clock = Cell();
            clock.style.alignItems = Align.Center;
            timeLabel = Text(clock, "00:00", portrait ? 18 : 22, true);
            timeLabel.name = "timer";
            UseFont(timeLabel, "SpaceGrotesk-Static");
            var points = Cell(true);
            points.style.alignItems = Align.Center;
            var score = Text(points, $"★ {state.Score}", 15, true);
            score.name = "score";
            UseFont(score, "SpaceGrotesk-Static");

            var tools = Row(hud);
            tools.style.marginTop = 10;
            tools.style.justifyContent = portrait ? Justify.SpaceBetween : Justify.FlexEnd;
            tools.pickingMode = PickingMode.Ignore;
            if (portrait) IconButton(tools, "pause", Icon.Pause, "일시정지 (Esc)", OpenMenu);
            var utility = Row(tools);
            utility.pickingMode = PickingMode.Ignore;
            UtilityButton(utility, "hud-new", Icon.Restart, "새 문제 만들기", () => OpenUtility("new"));
            UtilityButton(utility, "hud-share", Icon.Link, "문제 공유", () => OpenUtility("share"));
            UtilityButton(utility, "hud-help", Icon.Help, "게임 방법", () => OpenUtility("help"));
            if (!portrait)
            {
                var pause = new VisualElement();
                pause.style.position = Position.Absolute;
                pause.style.left = 22;
                pause.style.top = 18;
                root.Add(pause);
                IconButton(pause, "pause", Icon.Pause, "일시정지 (Esc)", OpenMenu);
            }
            BuildLayerControls();
        }

        /// <summary>표제란의 문제 이름: [제목, 코드]. 코드는 숫자 글꼴로 따로 둔다.</summary>
        private string[] PuzzleTitle() => state.IsCustom ? new[] { "튜토리얼", "" }
            : state.Mode == null ? new[] { "연습", $"샘플 {state.PuzzleIndex + 1} / {SamplePuzzles.All.Count}" }
            : new[] { DifficultySettings.Get(state.Mode.Value).Label, SeedCode.Encode(state.Puzzle.Seed.Value) };

        /// <summary>층 선택: 위층이 위에 오는 세로 버튼 줄. 맨 아래가 전체.</summary>
        private void BuildLayerControls()
        {
            // 가로 화면의 결과 창은 이 자리에 선다. 그동안은 층 선택을 숨기고 모형 전체를 보여 준다.
            if (!portrait && state.Phase == Phase.Result && !state.Revealed && tutorial == null)
            {
                if (editor.VisibleLayer >= 0) editor.SetVisibleLayer(-1);
                return;
            }
            var holder = new VisualElement { pickingMode = PickingMode.Ignore };
            holder.style.position = Position.Absolute;
            holder.style.right = portrait ? 10 : 22;
            holder.style.top = portrait ? 268 : 200;
            root.Add(holder);
            var layers = new VisualElement { name = "layer-controls" };
            layers.style.paddingLeft = layers.style.paddingRight = layers.style.paddingTop = layers.style.paddingBottom = 5;
            Sheet(layers);
            holder.Add(layers);
            for (int layer = state.Puzzle.Height - 1; layer >= -1; layer--)
            {
                int selectedLayer = layer;
                bool selected = editor.VisibleLayer == layer;
                var button = Btn(layers, layer < 0 ? "전체" : $"{layer + 1}층", () => { editor.SetVisibleLayer(selectedLayer); dirty = true; });
                button.name = layer < 0 ? "layer-all" : "layer-" + (layer + 1);
                button.tooltip = layer < 0 ? "모든 층 보기" : $"{layer + 1}층만 보기";
                button.style.width = 52;
                button.style.height = 40;
                button.style.marginLeft = button.style.marginRight = 0;
                button.style.marginTop = button.style.marginBottom = 2;
                button.style.unityFontStyleAndWeight = FontStyle.Bold;
                Round(button, 6);
                Border(button, Ink(0.25f), 1);
                if (layer < 0) { button.style.marginTop = 8; }
                if (selected) { button.AddToClassList("selected"); button.style.color = PageColor; button.style.backgroundColor = SelectColor; Border(button, SelectColor, 1); }
            }
        }

        private void UtilityButton(VisualElement parent, string name, Icon icon, string tip, Action action)
        {
            var button = IconButton(parent, name, icon, tip, action);
            button.style.marginBottom = 9;
        }

        private void BuildBlueprints()
        {
            var holder = new VisualElement { name = "blueprint-holder", pickingMode = PickingMode.Ignore };
            holder.style.position = Position.Absolute;
            holder.style.left = portrait ? 10 : 22;
            holder.style.top = portrait ? 150 : 80;
            if (portrait) holder.style.right = 10;
            root.Add(holder);
            var panel = new VisualElement { name = "blueprint-panel" };
            panel.style.paddingLeft = panel.style.paddingRight = portrait ? 8 : 12;
            panel.style.paddingTop = panel.style.paddingBottom = portrait ? 8 : 12;
            Sheet(panel);
            holder.Add(panel);
            var mine = state.ShowMine ? Projection.ProjectAll(state.Model) : null;
            void Card(VisualElement row, ViewDir dir) => BuildViewCard(row, dir, mine == null ? null : mine[(int)dir]);
            void Spacer(VisualElement row)
            {
                var blank = new VisualElement { pickingMode = PickingMode.Ignore };
                blank.style.width = CardWidth + 4;
                row.Add(blank);
            }
            if (portrait)
            {
                var row = Row(panel);
                row.style.justifyContent = Justify.Center;
                BlockCountTile(row);
                for (int i = 0; i < 5; i++) Card(row, (ViewDir)i);
            }
            else
            {
                // 전개도 왼쪽 위 빈자리에 블록 수를 크게 둔다.
                var back = Row(panel); BlockCountTile(back); Card(back, ViewDir.Back); Spacer(back);
                var middle = Row(panel); Card(middle, ViewDir.Left); Card(middle, ViewDir.Top); Card(middle, ViewDir.Right);
                var front = Row(panel); Spacer(front); Card(front, ViewDir.Front); Spacer(front);
            }
        }

        private int CardWidth => portrait ? 66 : 96;
        private int CardHeight => portrait ? 80 : 112;
        private int CardGrid => portrait ? 50 : 70; // 카드 안 격자 한 변(제목과 여백을 뺀 자리)

        /// <summary>문제에서 써야 하는 블록 수(크게)와 지금까지 놓은 수. 평면도 카드와 같은 크기의 칸.</summary>
        private void BlockCountTile(VisualElement row)
        {
            int used = state.UsedTotal, total = state.RequiredTotal;
            var tile = new VisualElement { name = "block-count", pickingMode = PickingMode.Ignore };
            tile.style.width = CardWidth;
            tile.style.height = CardHeight;
            tile.style.flexShrink = 0;
            tile.style.marginLeft = tile.style.marginRight = 2;
            tile.style.marginTop = tile.style.marginBottom = 2;
            tile.style.alignItems = Align.Center;
            tile.style.justifyContent = Justify.Center;
            tile.style.backgroundColor = TextColor;
            Round(tile, 6);
            row.Add(tile);
            foreach (var label in new[]
            {
                Text(tile, "블록", portrait ? 10 : 11, true, PageColor),
                Text(tile, total.ToString(), portrait ? 24 : 34, true, PageColor),
                Text(tile, $"{used} / {total}", portrait ? 10 : 12, true, used == total ? (Color)ColorValues[4] : new Color(1, 1, 1, 0.65f)),
            })
            {
                label.style.marginTop = label.style.marginBottom = 0;
                label.style.paddingTop = label.style.paddingBottom = 0;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
            }
            var number = (Label)tile[1];
            number.name = "block-total";
            UseFont(number, "SpaceGrotesk-Static");
            var counter = (Label)tile[2];
            counter.name = "block-counter";
            UseFont(counter, "SpaceGrotesk-Static");
        }

        private readonly Label[] gridDirectionLabels = new Label[4];
        private static readonly Vector3[] GridEdges = { Vector3.back, Vector3.forward, Vector3.left, Vector3.right };

        private void BuildGridDirections()
        {
            var holder = new VisualElement { name = "grid-directions", pickingMode = PickingMode.Ignore };
            Stretch(holder);
            center.Add(holder);
            string[] names = { "front", "back", "left", "right" };
            string[] captions = { "앞", "뒤", "왼쪽", "오른쪽" };
            for (int i = 0; i < 4; i++)
            {
                var label = new Label(captions[i]) { name = "grid-" + names[i], pickingMode = PickingMode.Ignore };
                label.style.position = Position.Absolute;
                label.style.paddingLeft = label.style.paddingRight = 7;
                label.style.height = 22;
                label.style.fontSize = 11;
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
                label.style.color = i == 0 ? PageColor : TextColor; // 앞은 기준이라 먹으로 칠한다
                label.style.backgroundColor = i == 0 ? TextColor : PanelColor;
                Border(label, TextColor, 1);
                Round(label, 4);
                holder.Add(label);
                gridDirectionLabels[i] = label;
            }
        }

        private void UpdateGridDirections()
        {
            var camera = Camera.main;
            float width = root.worldBound.width, height = root.worldBound.height;
            if (camera == null || width <= 0 || height <= 0) return;
            Vector3 middle = camera.WorldToViewportPoint(Vector3.zero);
            float edge = state.Puzzle.Size / 2f + 0.25f;
            for (int i = 0; i < gridDirectionLabels.Length; i++)
            {
                var label = gridDirectionLabels[i];
                if (label?.panel == null) continue;
                // 모형의 앞은 월드 -Z이며, 회전해도 방향의 기준은 격자에 고정된다.
                Vector3 point = camera.WorldToViewportPoint(GridEdges[i] * edge);
                bool visible = point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;
                label.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                if (!visible) continue;
                Vector2 outward = new Vector2((point.x - middle.x) * width, -(point.y - middle.y) * height).normalized * 16;
                label.style.left = point.x * width + outward.x;
                label.style.top = (1 - point.y) * height + outward.y;
            }
        }

        public void RequestBoardReset()
        {
            if (state.Phase == Phase.Playing && state.UsedTotal > 0)
                LeavePuzzle("놓은 블록을 모두 치울까요?", state.Reset, "실행 취소로 되돌릴 수 있습니다.");
        }

        private void OpenUtility(string popup)
        {
            utilityPopup = popup;
            codeMessage = "";
            RefreshInput();
            dirty = true;
        }

        private void CloseUtility()
        {
            utilityPopup = null;
            RefreshInput();
            dirty = true;
        }

        private void BuildUtilityPopup()
        {
            var box = Modal(420);
            box.name = "utility-" + utilityPopup;
            var head = Row(box);
            head.style.alignItems = Align.Center;
            Text(head, utilityPopup == "new" ? "새 문제" : utilityPopup == "share" ? "문제 공유" : "게임 방법", 20, true).style.flexGrow = 1;
            IconButton(head, "utility-close", Icon.Erase, "닫기 (Esc)", CloseUtility, 36);
            if (utilityPopup == "new")
            {
                Text(box, "현재 난이도로 새로운 문제를 만듭니다. 놓은 블록과 시간은 초기화됩니다.", 13, false, DimColor).style.marginTop = 16;
                var button = TrayButton(box, "utility-new-confirm", "새 문제 만들기", () => { CloseUtility(); state.NewPuzzle(); }, SelectColor, PageColor);
                button.style.marginTop = 20;
            }
            else if (utilityPopup == "share")
            {
                UseFont(Text(box, state.Puzzle.Id, 26, true), "SpaceGrotesk-Static");
                box[box.childCount - 1].style.marginTop = 16;
                box[box.childCount - 1].style.marginBottom = 12;
                if (state.Mode != null) TrayButton(box, "utility-copy", string.IsNullOrEmpty(Application.absoluteURL) ? "문제 코드 복사" : "링크 복사", CopyShare, SelectColor, PageColor);
                else Text(box, "연습 샘플은 누구에게나 같은 순서로 나옵니다. 번호로 알려 주세요.", 13, false, DimColor);
                if (codeMessage != "") Text(box, codeMessage, 11, false, GoodColor).style.marginTop = 12;
            }
            else
            {
                HelpStep(box, "1", "평면도 읽기", "다섯 평면도는 모형을 위, 앞, 뒤, 왼쪽, 오른쪽에서 본 모습입니다. 각 칸은 그 방향에서 가장 먼저 보이는 블록의 색입니다.");
                HelpStep(box, "2", "쌓기", "색을 고르고 바닥을 누르세요. Q 놓기, E 지우기(위에 쌓인 블록까지), R 모두 치우기. 점선 상자 높이까지 쌓을 수 있습니다. 드래그로 돌리고 휠로 확대합니다.");
                HelpStep(box, "3", "제출", "블록 수를 정확히 맞추고 다섯 평면도를 모두 만족시키면 정답입니다. 색별 개수는 자유입니다. 틀려도 감점 없이 다시 도전할 수 있고, 만들 수 없는 문제라면 '불가능'을 누르세요.");
                var tutorialButton = TrayButton(box, "utility-tutorial", "튜토리얼 시작", () => { CloseUtility(); LeavePuzzle("튜토리얼을 시작할까요?", StartTutorial); }, SelectColor, PageColor);
                tutorialButton.style.marginTop = 18;
            }
        }

        /// <summary>게임 방법의 한 단계: 번호, 제목, 설명. 실제 순서가 있는 내용이라 번호를 붙인다.</summary>
        private static void HelpStep(VisualElement box, string number, string title, string text)
        {
            var row = Row(box);
            row.style.marginTop = 14;
            var badge = Text(row, number, 13, true, PageColor);
            badge.style.width = badge.style.height = 24;
            badge.style.unityTextAlign = TextAnchor.MiddleCenter;
            badge.style.backgroundColor = TextColor;
            badge.style.marginRight = 12;
            Round(badge, 12);
            UseFont(badge, "SpaceGrotesk-Static");
            var body = new VisualElement();
            body.style.flexShrink = 1;
            row.Add(body);
            Text(body, title, 15, true);
            Text(body, text, 13, false, DimColor).style.marginTop = 2;
        }

        private void ResultStat(VisualElement parent, string label, string value)
        {
            var stat = new VisualElement();
            stat.style.alignItems = Align.Center;
            stat.style.flexGrow = 1;
            stat.style.paddingTop = stat.style.paddingBottom = 6;
            if (parent.childCount > 0) { stat.style.borderLeftWidth = 1; stat.style.borderLeftColor = Ink(0.2f); }
            parent.Add(stat);
            Text(stat, label, 11, false, DimColor);
            var number = Text(stat, value, 22, true, TextColor);
            UseFont(number, "SpaceGrotesk-Static");
        }

        private Label stamp; // 결과 도장: 창이 뜰 때 크게 내려와 찍힌다

        /// <summary>검토 도장. 비스듬히 기울어진 테두리 글자. 정답은 초록, 다시 도전은 빨강.</summary>
        private Label Stamp(VisualElement parent, string text, Color color)
        {
            var label = Text(parent, text, portrait ? 30 : 36, true, color);
            label.name = "result-stamp";
            UseFont(label, "Fredoka-Static");
            label.style.paddingLeft = label.style.paddingRight = 16;
            label.style.paddingTop = label.style.paddingBottom = 2;
            label.style.marginTop = 4;
            label.style.marginBottom = 12;
            Border(label, color, 4);
            Round(label, 8);
            label.style.rotate = new Rotate(Angle.Degrees(-6));
            stamp = label;
            return label;
        }

        /// <summary>도장 찍기: 크고 흐릿하게 떠 있다가 0.22초 만에 내려와 찍히고, 아주 살짝 튄다.</summary>
        private void AnimateStamp(float age)
        {
            if (stamp?.panel == null) return;
            float p = Mathf.Clamp01(age / 0.22f);
            float s = Mathf.Lerp(1.9f, 1f, p * p) + (p >= 1 ? 0.04f * Mathf.Sin(Mathf.Clamp01((age - 0.22f) / 0.16f) * Mathf.PI) : 0);
            stamp.style.scale = new Scale(Vector2.one * s);
            stamp.style.opacity = Mathf.Clamp01(p * 2.5f);
        }
    }
}
