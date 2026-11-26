using System.Collections.Generic;
using PentaBrick.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace PentaBrick.View
{
    public sealed partial class GameUI
    {
        private static void Round(VisualElement element, float radius)
        {
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius =
                element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;
        }

        // 모눈 용지: 32단위 가는 선, 다섯 칸마다 굵은 선. 입력을 가로채지 않는다. 3D 배경(ArcadeBackdrop)과 같은 간격이다.
        private static void AddPagePattern(VisualElement page)
        {
            var pattern = new VisualElement { pickingMode = PickingMode.Ignore };
            Stretch(pattern);
            pattern.style.overflow = Overflow.Hidden;
            page.Add(pattern);
            pattern.generateVisualContent += context =>
            {
                float w = pattern.layout.width, h = pattern.layout.height;
                const float cell = 32f;
                var painter = context.painter2D;
                for (int major = 0; major < 2; major++)
                {
                    painter.strokeColor = major == 1 ? GridMajor : GridMinor;
                    painter.lineWidth = major == 1 ? 1.2f : 0.8f;
                    painter.BeginPath();
                    // 가운데에서 시작해 양쪽으로: 화면 크기가 달라도 가운데 굵은 선이 제자리에 있다.
                    float ox = Mathf.Repeat(w / 2, cell * 5), oy = Mathf.Repeat(h / 2, cell * 5);
                    for (int i = 0; ox - cell * 5 + i * cell <= w; i++)
                    {
                        if ((i % 5 == 0) != (major == 1)) continue;
                        float x = ox - cell * 5 + i * cell;
                        painter.MoveTo(new Vector2(x, 0)); painter.LineTo(new Vector2(x, h));
                    }
                    for (int i = 0; oy - cell * 5 + i * cell <= h; i++)
                    {
                        if ((i % 5 == 0) != (major == 1)) continue;
                        float y = oy - cell * 5 + i * cell;
                        painter.MoveTo(new Vector2(0, y)); painter.LineTo(new Vector2(w, y));
                    }
                    painter.Stroke();
                }
            };
        }

        // --- 메인 화면 등장 효과: 다섯 블록이 차례로 튀어나오고, 이어서 게임 이름이 튀어나온다 ---
        private float mainStart = -10f; // 메인 화면에 들어온 시각. 창이 열려 화면을 다시 그려도 처음부터 다시 하지 않는다
        private readonly List<VisualElement> mainBlocks = new List<VisualElement>();
        private VisualElement mainTitle, mainSubtitle;
        private const float PopDelay = 0.15f, PopGap = 0.09f, PopTime = 0.45f, TitlePop = 0.55f; // 초
        private float TitleStart => PopDelay + (mainBlocks.Count - 1) * PopGap + PopTime * 0.6f;
        private float MainPopEnd => TitleStart + TitlePop + 0.5f;

        /// <summary>메인 화면 위쪽의 다섯 색 블록(가운데가 가장 높은 계단).</summary>
        private void BuildBrandBlocks(VisualElement page)
        {
            var row = Row(page);
            row.name = "brand-blocks";
            row.style.alignItems = Align.FlexEnd;
            row.style.marginBottom = 26;
            mainBlocks.Clear();
            int size = portrait ? 34 : 42;
            for (int i = 0; i < 5; i++)
            {
                Color color = ColorValues[i + 1];
                var block = new VisualElement { pickingMode = PickingMode.Ignore };
                block.style.width = block.style.height = size;
                block.style.marginLeft = block.style.marginRight = portrait ? 4 : 6;
                block.style.marginBottom = (2 - Mathf.Abs(i - 2)) * size * 0.25f;
                block.style.backgroundColor = color;
                Round(block, 8);
                // 윗면은 밝게, 아랫면은 어둡게 해서 입체감을 준다.
                Border(block, TextColor, 2);
                block.style.borderBottomWidth = 6; // 아랫면은 먹으로 두껍게: 버튼의 단단한 그림자와 같은 말투
                var shine = new VisualElement { pickingMode = PickingMode.Ignore };
                shine.style.position = Position.Absolute;
                shine.style.left = shine.style.right = 4;
                shine.style.top = 3;
                shine.style.height = 4;
                shine.style.backgroundColor = new Color(1, 1, 1, 0.45f);
                Round(shine, 2);
                block.Add(shine);
                row.Add(block);
                mainBlocks.Add(block);
            }
        }

        /// <summary>등장 효과의 현재 모습을 적용한다. 끝난 뒤에는 최종 모습 그대로다.</summary>
        private void UpdateMainPop()
        {
            if (mainTitle == null) return;
            float t = Time.unscaledTime - mainStart;
            for (int i = 0; i < mainBlocks.Count; i++)
            {
                float p = Mathf.Clamp01((t - PopDelay - i * PopGap) / PopTime);
                var block = mainBlocks[i];
                block.style.opacity = Mathf.Clamp01(p * 4);
                block.style.scale = new Scale(Vector2.one * Mathf.Max(0f, BackOut(p, 2.6f)));
                block.style.translate = new Translate(0, 22 * (1 - p));
            }
            float q = Mathf.Clamp01((t - TitleStart) / TitlePop);
            mainTitle.style.opacity = Mathf.Clamp01(q * 3);
            mainTitle.style.scale = new Scale(Vector2.one * Mathf.LerpUnclamped(0.4f, 1f, BackOut(q, 2.2f)));
            float fade = Mathf.Clamp01((t - TitleStart - TitlePop * 0.5f) / 0.4f);
            mainSubtitle.style.opacity = fade;
        }

        /// <summary>목표를 살짝 지나쳤다가 돌아오는 움직임(0 → 1). overshoot가 클수록 더 튄다.</summary>
        private static float BackOut(float p, float overshoot)
        {
            float x = p - 1;
            return 1 + (overshoot + 1) * x * x * x + overshoot * x * x;
        }
    }
}
