using UnityEngine;
using UnityEngine.UIElements;

namespace RpgInventory.Demo
{
    public sealed class ItemIcon : VisualElement
    {
        #region Constants

        private static readonly Color Wood = new Color(0.47f, 0.31f, 0.18f);
        private static readonly Color Gold = new Color(0.88f, 0.7f, 0.32f);
        private static readonly Color Iron = new Color(0.27f, 0.28f, 0.33f);
        private static readonly Color Stone = new Color(0.42f, 0.42f, 0.46f);
        private static readonly Color Glass = new Color(0.8f, 0.86f, 0.9f, 0.85f);

        #endregion

        #region State

        private ItemDefinition definition;
        private bool rotated;
        private Painter2D painter;
        private Rect area;

        #endregion

        #region Public API

        public ItemIcon()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("item-icon");
            generateVisualContent += Draw;
        }

        public void Set(ItemDefinition item, bool isRotated)
        {
            definition = item;
            rotated = isRotated;
            MarkDirtyRepaint();
        }

        #endregion

        #region Drawing

        private void Draw(MeshGenerationContext context)
        {
            if (definition == null)
            {
                return;
            }

            Rect rect = contentRect;

            if (rect.width < 2f || rect.height < 2f)
            {
                return;
            }

            float padding = Mathf.Min(rect.width, rect.height) * 0.09f;
            area = new Rect(rect.x + padding, rect.y + padding, rect.width - padding * 2f, rect.height - padding * 2f);
            painter = context.painter2D;
            Color main = definition.IconColor;
            Color dark = Color.Lerp(main, Color.black, 0.4f);
            Color light = Color.Lerp(main, Color.white, 0.45f);

            switch (definition.Icon)
            {
                case IconShape.Sword:
                case IconShape.Dagger:
                    Poly(main, 0.5f, 0.02f, 0.68f, 0.14f, 0.68f, 0.66f, 0.32f, 0.66f, 0.32f, 0.14f);
                    Box(light, 0.46f, 0.14f, 0.08f, 0.5f);
                    Box(Gold, 0.12f, 0.66f, 0.76f, 0.065f);
                    Box(Wood, 0.41f, 0.725f, 0.18f, 0.17f);
                    Disc(Gold, 0.5f, 0.93f, 0.13f);
                    break;
                case IconShape.Axe:
                    Box(Wood, 0.45f, 0.06f, 0.1f, 0.9f);
                    Poly(main, 0.52f, 0.1f, 0.9f, 0.04f, 0.98f, 0.27f, 0.9f, 0.5f, 0.52f, 0.42f);
                    Poly(dark, 0.48f, 0.14f, 0.16f, 0.09f, 0.07f, 0.27f, 0.16f, 0.45f, 0.48f, 0.38f);
                    Poly(light, 0.86f, 0.1f, 0.94f, 0.27f, 0.86f, 0.44f, 0.9f, 0.27f);
                    break;
                case IconShape.Staff:
                    Box(Wood, 0.44f, 0.16f, 0.12f, 0.82f);
                    Disc(dark, 0.5f, 0.1f, 0.4f);
                    Disc(main, 0.5f, 0.1f, 0.3f);
                    Disc(light, 0.44f, 0.08f, 0.1f);
                    break;
                case IconShape.Bow:
                    Curve(main, 0.14f, 0.28f, 0.04f, 1.05f, 0.2f, 1.05f, 0.8f, 0.28f, 0.96f);
                    Curve(light, 0.03f, 0.28f, 0.04f, 0.28f, 0.3f, 0.28f, 0.7f, 0.28f, 0.96f);
                    Box(Wood, 0.7f, 0.42f, 0.12f, 0.16f);
                    break;
                case IconShape.Shield:
                    Poly(dark, 0.06f, 0.06f, 0.94f, 0.06f, 0.94f, 0.56f, 0.5f, 0.98f, 0.06f, 0.56f);
                    Poly(main, 0.14f, 0.13f, 0.86f, 0.13f, 0.86f, 0.53f, 0.5f, 0.88f, 0.14f, 0.53f);
                    Disc(Gold, 0.5f, 0.42f, 0.14f);
                    break;
                case IconShape.Helmet:
                    Poly(main, 0.14f, 0.88f, 0.14f, 0.42f, 0.24f, 0.2f, 0.42f, 0.09f, 0.58f, 0.09f, 0.76f, 0.2f, 0.86f, 0.42f, 0.86f, 0.88f, 0.62f, 0.88f, 0.62f, 0.56f, 0.38f, 0.56f, 0.38f, 0.88f);
                    Box(dark, 0.46f, 0.44f, 0.08f, 0.36f);
                    Box(light, 0.14f, 0.4f, 0.72f, 0.05f);
                    break;
                case IconShape.Armor:
                    Poly(main, 0.3f, 0.06f, 0.42f, 0.15f, 0.58f, 0.15f, 0.7f, 0.06f, 0.96f, 0.24f, 0.85f, 0.42f, 0.74f, 0.35f, 0.74f, 0.94f, 0.26f, 0.94f, 0.26f, 0.35f, 0.15f, 0.42f, 0.04f, 0.24f);
                    Box(dark, 0.26f, 0.66f, 0.48f, 0.07f);
                    Box(light, 0.47f, 0.2f, 0.06f, 0.42f);
                    break;
                case IconShape.Gloves:
                    Poly(main, 0.24f, 0.94f, 0.24f, 0.44f, 0.2f, 0.2f, 0.32f, 0.17f, 0.38f, 0.38f, 0.42f, 0.1f, 0.54f, 0.08f, 0.56f, 0.36f, 0.62f, 0.12f, 0.73f, 0.14f, 0.72f, 0.42f, 0.83f, 0.36f, 0.91f, 0.45f, 0.76f, 0.66f, 0.76f, 0.94f);
                    Box(dark, 0.24f, 0.8f, 0.52f, 0.14f);
                    break;
                case IconShape.Boots:
                    Poly(main, 0.28f, 0.06f, 0.62f, 0.06f, 0.62f, 0.56f, 0.9f, 0.7f, 0.95f, 0.88f, 0.28f, 0.88f);
                    Box(dark, 0.26f, 0.86f, 0.7f, 0.08f);
                    Box(light, 0.28f, 0.06f, 0.34f, 0.08f);
                    break;
                case IconShape.Ring:
                    Hoop(main, 0.5f, 0.6f, 0.3f, 0.11f);
                    Disc(light, 0.5f, 0.24f, 0.14f);
                    break;
                case IconShape.Amulet:
                    Curve(Gold, 0.04f, 0.16f, 0.06f, 0.2f, 0.7f, 0.8f, 0.7f, 0.84f, 0.06f);
                    Poly(dark, 0.5f, 0.44f, 0.72f, 0.68f, 0.5f, 0.98f, 0.28f, 0.68f);
                    Poly(main, 0.5f, 0.51f, 0.65f, 0.68f, 0.5f, 0.9f, 0.35f, 0.68f);
                    break;
                case IconShape.Potion:
                    Box(Wood, 0.39f, 0.04f, 0.22f, 0.1f);
                    Box(Glass, 0.42f, 0.14f, 0.16f, 0.2f);
                    Disc(Glass, 0.5f, 0.62f, 0.36f);
                    Disc(main, 0.5f, 0.64f, 0.29f);
                    Disc(light, 0.4f, 0.54f, 0.07f);
                    break;
                case IconShape.Ore:
                    Poly(Stone, 0.12f, 0.72f, 0.24f, 0.34f, 0.5f, 0.16f, 0.8f, 0.3f, 0.92f, 0.66f, 0.66f, 0.9f, 0.3f, 0.9f);
                    Disc(main, 0.4f, 0.44f, 0.1f);
                    Disc(main, 0.66f, 0.56f, 0.09f);
                    Disc(light, 0.44f, 0.72f, 0.07f);
                    break;
                case IconShape.Ingot:
                    Poly(light, 0.22f, 0.36f, 0.78f, 0.36f, 0.92f, 0.6f, 0.08f, 0.6f);
                    Poly(main, 0.08f, 0.6f, 0.92f, 0.6f, 0.85f, 0.8f, 0.15f, 0.8f);
                    break;
                case IconShape.Leather:
                    Poly(main, 0.2f, 0.14f, 0.45f, 0.22f, 0.8f, 0.12f, 0.9f, 0.5f, 0.78f, 0.86f, 0.5f, 0.78f, 0.22f, 0.9f, 0.1f, 0.5f);
                    Poly(dark, 0.3f, 0.3f, 0.46f, 0.34f, 0.7f, 0.28f, 0.76f, 0.5f, 0.68f, 0.7f, 0.5f, 0.64f, 0.32f, 0.72f, 0.24f, 0.5f);
                    break;
                case IconShape.Wood:
                    Box(main, 0.26f, 0.06f, 0.48f, 0.88f);
                    Box(dark, 0.36f, 0.16f, 0.05f, 0.56f);
                    Box(dark, 0.56f, 0.3f, 0.05f, 0.5f);
                    Box(light, 0.26f, 0.06f, 0.48f, 0.07f);
                    break;
                case IconShape.Gem:
                    Poly(main, 0.5f, 0.08f, 0.88f, 0.38f, 0.5f, 0.94f, 0.12f, 0.38f);
                    Poly(light, 0.5f, 0.08f, 0.68f, 0.38f, 0.5f, 0.52f, 0.32f, 0.38f);
                    break;
                default:
                    Box(dark, 0.47f, 0.4f, 0.06f, 0.54f);
                    Disc(main, 0.33f, 0.4f, 0.17f);
                    Disc(main, 0.67f, 0.4f, 0.17f);
                    Disc(light, 0.5f, 0.22f, 0.17f);
                    break;
            }

            painter = null;
        }

        private Vector2 Point(float u, float v)
        {
            return rotated
                ? new Vector2(area.x + (1f - v) * area.width, area.y + u * area.height)
                : new Vector2(area.x + u * area.width, area.y + v * area.height);
        }

        private float Unit()
        {
            return Mathf.Min(area.width, area.height);
        }

        private void Poly(Color color, params float[] points)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(Point(points[0], points[1]));

            for (int i = 2; i < points.Length; i += 2)
            {
                painter.LineTo(Point(points[i], points[i + 1]));
            }

            painter.ClosePath();
            painter.Fill();
        }

        private void Box(Color color, float u, float v, float width, float height)
        {
            Poly(color, u, v, u + width, v, u + width, v + height, u, v + height);
        }

        private void Disc(Color color, float u, float v, float radius)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.Arc(Point(u, v), radius * Unit(), 0f, 360f);
            painter.ClosePath();
            painter.Fill();
        }

        private void Hoop(Color color, float u, float v, float radius, float thickness)
        {
            painter.strokeColor = color;
            painter.lineWidth = thickness * Unit();
            painter.BeginPath();
            painter.Arc(Point(u, v), radius * Unit(), 0f, 360f);
            painter.ClosePath();
            painter.Stroke();
        }

        private void Curve(Color color, float thickness, float u0, float v0, float u1, float v1, float u2, float v2, float u3, float v3)
        {
            painter.strokeColor = color;
            painter.lineWidth = Mathf.Max(1f, thickness * Unit());
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.MoveTo(Point(u0, v0));
            painter.BezierCurveTo(Point(u1, v1), Point(u2, v2), Point(u3, v3));
            painter.Stroke();
        }

        #endregion
    }
}
