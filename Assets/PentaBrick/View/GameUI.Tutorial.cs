using System.Collections.Generic;
using PentaBrick.Game;
using UnityEngine;
using UnityEngine.UIElements;

namespace PentaBrick.View
{
    /// <summary>튜토리얼 안내 카드의 자리 고르기와, 단계가 가리키는 버튼에 연필 동그라미 치기.</summary>
    public sealed partial class GameUI
    {
        /// <summary>
        /// 튜토리얼 단계(Tutorial의 단계 순서)마다 동그라미 칠 요소 이름. 단계 문장이 가리키는 버튼과 맞춘다.
        /// 목표·쌓기는 특정 버튼이 아니라 비워 둔다.
        /// </summary>
        public static readonly string[][] TutorialMarks =
        {
            new string[0],                            // 목표
            new[] { "blueprint-panel" },              // 평면도 읽기
            new[] { "palette", "block-count" },       // 블록 놓기
            new string[0],                            // 쌓기: 3D 바닥 자체
            new[] { "tool-erase", "undo", "camera" }, // 보는 방향 바꾸기와 고치기
            new[] { "submit" },                       // 모형 완성하기
            new[] { "score" },                        // 점수
            new[] { "view-front", "impossible" },     // 불가능한 문제
            new[] { "impossible" },                   // 불가능 선언
            new[] { "pause" },                        // 준비 완료
        };

        private static readonly Color PencilColor = new Color32(0x3b, 0x82, 0xf6, 255); // 키보드 포커스와 같은 파란 연필
        private const float MarkDraw = 0.6f, CardFade = 0.2f; // 초

        private VisualElement tutorialHolder, tutorialMarks;
        private bool tutorialBelow;          // true면 카드를 트레이 바로 위에, 아니면 HUD 바로 아래에
        private float trayClearance = 110;   // 화면 아래에서 트레이 위쪽까지(지난 프레임에 잰 값)
        private float tutorialMoved = -10f;  // 카드가 자리를 옮긴 시각: 옮긴 자리에서 서서히 나타난다
        private int tutorialMarkStep = -1;
        private float tutorialMarkStart = -10f;

        // 가로 화면은 맨 위 줄(일시정지와 표제란 사이 가운데)이 비어 있어 거기서 시작한다: 모형과 가장 멀다. 세로는 표제란이 폭을 다 써서 평면도 줄 아래.
        // 세로: 평면도 줄(BuildBlueprints: 위 150, 카드 높이 + 여백·테두리 22) 바로 아래 10px.
        private float TutorialTop => portrait ? 150 + CardHeight + 22 + 10 : 18;
        private string[] CurrentMarks => tutorial != null && tutorial.Index < TutorialMarks.Length ? TutorialMarks[tutorial.Index] : new string[0];

        /// <summary>안내 카드를 담을 자리. 펼친 평면도는 위쪽 자리와 겹치므로 그때는 처음부터 아래에 둔다.</summary>
        private VisualElement TutorialHolder()
        {
            var holder = new VisualElement { name = "tutorial-holder", pickingMode = PickingMode.Ignore };
            holder.style.position = Position.Absolute;
            holder.style.left = portrait ? 10 : 16;
            holder.style.right = portrait ? 76 : 16; // 세로: 오른쪽 층 선택 줄(GameUI.Arcade.cs) 왼쪽까지만. 겹치면 층 버튼이 카드를 덮는다
            holder.style.alignItems = Align.Center;
            center.Add(holder);
            tutorialHolder = holder;
            if (expandedView != null && !tutorialBelow) MoveTutorialCard(true);
            PlaceTutorialHolder();
            return holder;
        }

        private void PlaceTutorialHolder()
        {
            if (tutorialBelow) { tutorialHolder.style.top = StyleKeyword.Auto; tutorialHolder.style.bottom = trayClearance; }
            else { tutorialHolder.style.top = TutorialTop; tutorialHolder.style.bottom = StyleKeyword.Auto; }
        }

        private void MoveTutorialCard(bool below)
        {
            tutorialBelow = below;
            tutorialMoved = Time.unscaledTime;
        }

        /// <summary>
        /// 매 프레임: 위·아래 두 자리 중 모형, 강조한 버튼, 펼친 평면도를 덜 가리는 쪽으로 카드를 옮긴다.
        /// 카메라를 돌리거나 확대해 모형이 커져도 따라간다. 확실히 나을 때만 옮겨서 두 자리를 오가며 깜박이지 않는다.
        /// </summary>
        private void UpdateTutorialLayout()
        {
            tutorialMarks?.MarkDirtyRepaint(); // 그려지는 중이거나 숨 쉬는 동그라미
            if (tutorialHolder?.panel == null || tutorialHolder.childCount == 0) return;
            var card = tutorialHolder[0];
            card.style.opacity = Mathf.Clamp01((Time.unscaledTime - tutorialMoved) / CardFade);
            Rect screen = root.worldBound;
            var tray = root.Q("tray");
            if (tray != null && tray.layout.height > 0) trayClearance = screen.yMax - tray.worldBound.yMin + 10;
            Rect box = card.worldBound;
            if (box.height <= 0) return;
            Rect Spot(bool below) => new Rect(box.x, below ? screen.yMax - trayClearance - box.height : screen.y + TutorialTop, box.width, box.height);
            var avoid = TutorialAvoid();
            float here = Covered(Spot(tutorialBelow), avoid), there = Covered(Spot(!tutorialBelow), avoid);
            if (there < here * 0.6f - 1) MoveTutorialCard(!tutorialBelow);
            PlaceTutorialHolder();
        }

        /// <summary>카드가 가리면 안 되는 곳과 그 무게: 강조한 버튼은 모형보다 더 피한다.</summary>
        private List<(Rect rect, float weight)> TutorialAvoid()
        {
            var avoid = new List<(Rect, float)>();
            if (ModelScreenRect(out Rect model)) avoid.Add((model, 1));
            var expanded = root.Q("view-expanded");
            // 펼친 평면도는 방금 보려고 연 것이라 절대 가리지 않는다. 시점이 돌아가는 도중의 모형 크기에 밀려 그 위로 올라가지 않게 무게를 크게 둔다.
            if (expanded != null) avoid.Add((expanded.worldBound, 1000));
            foreach (var name in CurrentMarks)
            {
                var target = root.Q(name);
                if (target != null) avoid.Add((target.worldBound, 3));
            }
            return avoid;
        }

        private static float Covered(Rect spot, List<(Rect rect, float weight)> avoid)
        {
            float sum = 0;
            foreach (var (rect, weight) in avoid)
            {
                float w = Mathf.Min(spot.xMax, rect.xMax) - Mathf.Max(spot.xMin, rect.xMin);
                float h = Mathf.Min(spot.yMax, rect.yMax) - Mathf.Max(spot.yMin, rect.yMin);
                if (w > 0 && h > 0) sum += w * h * weight;
            }
            return sum;
        }

        /// <summary>바닥과 지금 쌓인 블록을 감싸는 상자를 화면에 투영한 영역(패널 좌표). 빈 상한선 상자는 넣지 않는다.</summary>
        private bool ModelScreenRect(out Rect rect)
        {
            rect = default;
            var camera = Camera.main;
            Rect screen = root.worldBound;
            if (camera == null || screen.width <= 0) return false;
            int size = state.Puzzle.Size, stack = 0;
            for (int z = 0; z < size; z++)
                for (int x = 0; x < size; x++)
                    stack = Mathf.Max(stack, state.Model.Column(x, z).Count);
            float half = size / 2f, top = Mathf.Max(stack, 1);
            float xMin = float.MaxValue, yMin = float.MaxValue, xMax = float.MinValue, yMax = float.MinValue;
            for (int i = 0; i < 8; i++)
            {
                // 바닥판(y −1~0)부터 쌓인 높이까지. 모형의 칸 중심은 정수 좌표라 바깥 가장자리가 ±half다.
                var corner = new Vector3((i & 1) == 0 ? -half : half, (i & 2) == 0 ? -1 : top, (i & 4) == 0 ? -half : half);
                Vector3 p = camera.WorldToViewportPoint(corner);
                if (p.z <= 0) return false;
                float px = screen.x + p.x * screen.width, py = screen.y + (1 - p.y) * screen.height;
                xMin = Mathf.Min(xMin, px); xMax = Mathf.Max(xMax, px);
                yMin = Mathf.Min(yMin, py); yMax = Mathf.Max(yMax, py);
            }
            rect = Rect.MinMaxRect(xMin, yMin, xMax, yMax);
            return true;
        }

        /// <summary>
        /// 이 단계가 가리키는 버튼에 파란 연필로 동그라미를 친다. 단계가 바뀌면 한 바퀴 그려지고, 그 뒤로는 천천히 숨 쉰다.
        /// 연필로 두 번 그은 것처럼 살짝 어긋난 흐린 선을 한 겹 더 두른다. 결과가 나온 동안은 숨긴다.
        /// </summary>
        private void BuildTutorialMarks()
        {
            if (tutorial.Index != tutorialMarkStep)
            {
                tutorialMarkStep = tutorial.Index;
                tutorialMarkStart = Time.unscaledTime;
            }
            tutorialMarks = null;
            string[] names = CurrentMarks;
            if (names.Length == 0 || state.Phase == Phase.Result) return;
            var layer = new VisualElement { name = "tutorial-marks", pickingMode = PickingMode.Ignore };
            Stretch(layer);
            root.Add(layer);
            tutorialMarks = layer;
            layer.generateVisualContent += context =>
            {
                float age = Time.unscaledTime - tutorialMarkStart;
                float p = 1 - Mathf.Pow(1 - Mathf.Clamp01(age / MarkDraw), 3); // 빠르게 그리다 끝에서 느려진다
                float breathe = age < MarkDraw ? 0 : 1.5f * Mathf.Sin((age - MarkDraw) * 2.4f);
                var painter = context.painter2D;
                painter.lineCap = LineCap.Round;
                painter.lineJoin = LineJoin.Round;
                Vector2 origin = layer.worldBound.position;
                foreach (var name in names)
                {
                    var target = root.Q(name);
                    if (target == null || target.worldBound.width <= 0) continue;
                    Rect r = target.worldBound;
                    r.position -= origin;
                    float pad = 7 + breathe;
                    r = Rect.MinMaxRect(r.xMin - pad, r.yMin - pad, r.xMax + pad, r.yMax + pad);
                    PencilLoop(painter, r, p, 0.02f, PencilColor, 2.5f);
                    var echo = new Rect(r.x + 1.5f, r.y - 1.5f, r.width + 3, r.height + 2);
                    PencilLoop(painter, echo, Mathf.Clamp01(p * 1.2f - 0.2f), 0.1f, new Color(PencilColor.r, PencilColor.g, PencilColor.b, 0.4f), 1.5f);
                }
            };
        }

        /// <summary>둥근 사각형 둘레를 start 지점부터 progress만큼 그린다. 끝은 시작점을 살짝 지나쳐 손으로 그은 느낌을 낸다.</summary>
        private static void PencilLoop(Painter2D painter, Rect r, float progress, float start, Color color, float width)
        {
            if (progress <= 0) return;
            float radius = Mathf.Min(14, r.height / 2, r.width / 2);
            int steps = Mathf.Max(48, Mathf.CeilToInt(2 * (r.width + r.height) / 5)); // 5px마다 한 점: 큰 패널도 모서리가 각지지 않는다
            float length = progress * 1.04f;
            painter.strokeColor = color;
            painter.lineWidth = width;
            painter.BeginPath();
            painter.MoveTo(RoundRectPoint(r, radius, start));
            for (int i = 1; i <= steps; i++) painter.LineTo(RoundRectPoint(r, radius, start + length * i / steps));
            painter.Stroke();
        }

        /// <summary>둥근 사각형 둘레 위의 점. t는 위쪽 변 왼쪽 끝에서 시계 방향으로 0~1(넘으면 한 바퀴 더).</summary>
        public static Vector2 RoundRectPoint(Rect r, float radius, float t)
        {
            float w = r.width - 2 * radius, h = r.height - 2 * radius, arc = Mathf.PI * radius / 2;
            float d = Mathf.Repeat(t, 1) * (2 * w + 2 * h + 4 * arc);
            Vector2 Arc(float cx, float cy, float fromDeg, float along) =>
                new Vector2(cx, cy) + radius * new Vector2(Mathf.Cos((fromDeg + 90 * along / arc) * Mathf.Deg2Rad), Mathf.Sin((fromDeg + 90 * along / arc) * Mathf.Deg2Rad));
            if (d < w) return new Vector2(r.xMin + radius + d, r.yMin); d -= w;
            if (d < arc) return Arc(r.xMax - radius, r.yMin + radius, -90, d); d -= arc;
            if (d < h) return new Vector2(r.xMax, r.yMin + radius + d); d -= h;
            if (d < arc) return Arc(r.xMax - radius, r.yMax - radius, 0, d); d -= arc;
            if (d < w) return new Vector2(r.xMax - radius - d, r.yMax); d -= w;
            if (d < arc) return Arc(r.xMin + radius, r.yMax - radius, 90, d); d -= arc;
            if (d < h) return new Vector2(r.xMin, r.yMax - radius - d); d -= h;
            return Arc(r.xMin + radius, r.yMin + radius, 180, d);
        }
    }
}
