using UnityEngine;

public sealed partial class GuildBoard
{
    LeafSurface leafSurface;

    void BuildLeaf(Mesh mesh, Rect paper, float progress, bool forward)
    {
        leafSurface ??= new LeafSurface();
        leafSurface.Build(mesh, paper, Mathf.Clamp01(progress), forward ? 1 : -1);
    }

    // Pixel coordinates run down the screen. UV0 addresses the entire captured
    // frame, UV1 selects the outgoing frame, incoming frame or plain pigment.
    sealed class LeafSurface
    {
        const int Columns = 56, Rows = 16;
        const int Shadow = 4, ShadowStops = 9;
        const int Front = Shadow + ShadowStops * (Rows + 1);
        const int Back = Front + (Columns + 1) * (Rows + 1);
        const int Edge = Back + (Columns + 1) * (Rows + 1);
        const int Count = Edge + 4 * (Rows + 1);
        readonly Vector3[] positions = new Vector3[Count];
        readonly Vector2[] uv = new Vector2[Count], source = new Vector2[Count];
        readonly Color[] tint = new Color[Count];
        readonly int[] indices = new int[6 * (1 + Rows * (ShadowStops - 1 + Columns + 3))];
        int index;

        void Paint(int i, Vector2 point, Color color)
        {
            positions[i] = point;
            source[i] = new Vector2(2, 0);
            tint[i] = color;
        }

        void Triangle(int a, int b, int c)
        {
            indices[index++] = a;
            indices[index++] = b;
            indices[index++] = c;
        }

        void Quad(int i, int stride)
        {
            Triangle(i, i + 1, i + stride);
            Triangle(i + stride, i + 1, i + stride + 1);
        }

        // A fold can cross a single cell. Switch each triangle only where
        // its projection goes edge-on, keeping the reverse legible throughout.
        void Face(int a, int b, int c, int direction)
        {
            Vector3 ab = positions[b] - positions[a], ac = positions[c] - positions[a];
            int side = direction * (ab.x * ac.y - ab.y * ac.x) < 0 ? Back - Front : 0;
            Triangle(a + side, b + side, c + side);
        }

        public void Build(Mesh mesh, Rect paper, float t, int direction)
        {
            float spine = paper.center.x, width = paper.width * .5f;
            float phase = Mathf.PI * t, lift = 4 * t * (1 - t);
            Vector2 scale = new Vector2(1f / Screen.width, -1f / Screen.height);
            index = 0;

            // The destination spread is already underneath. Retain the old
            // stationary half until it is entirely covered by the turned leaf.
            for (int i = 0; i < 4; i++)
            {
                var p = new Vector2(spine - direction * width * (i % 2), i < 2 ? paper.y : paper.yMax);
                positions[i] = p;
                uv[i] = Vector2.up + Vector2.Scale(p, scale);
                tint[i] = Color.white;
            }
            Quad(0, 2);

            for (int row = 0; row <= Rows; row++)
            {
                float v = (float)row / Rows, y = paper.y + paper.height * v;
                float x = 0, z = 0, left = 0, right = 0;
                Vector2 point = default;
                for (int col = 0; col <= Columns; col++)
                {
                    // Integrate equal lengths along an arc. The lower corner
                    // leads the upper one, twisting the free edge around the spine.
                    float u = (float)col / Columns;
                    float s = Mathf.Max(0, u - .5f / Columns);
                    float bend = 2.75f * (s - .5f) + .48f * (v - .5f) * (1 + s);
                    float angle = Mathf.Clamp(phase + lift * bend, 0, Mathf.PI);
                    float dx = Mathf.Cos(angle), dz = Mathf.Sin(angle);
                    if (col > 0)
                    {
                        x += dx / Columns;
                        z += dz / Columns;
                    }
                    point = new Vector2(spine + direction * width * x, y + (v - .64f) * paper.height * .13f * z);
                    left = Mathf.Min(left, x - .12f * z);
                    right = Mathf.Max(right, x + .22f * z);

                    int k = col * (Rows + 1) + row;
                    positions[Front + k] = positions[Back + k] = point;
                    float offset = direction * width * u;
                    uv[Front + k] = Vector2.up + Vector2.Scale(new Vector2(spine + offset, y), scale);
                    uv[Back + k] = Vector2.up + Vector2.Scale(new Vector2(spine - offset, y), scale);
                    source[Back + k] = Vector2.right;

                    float sheen = 1 - Mathf.Clamp01(Mathf.Abs(dx + .82f) * 4);
                    float shade = dz * dz;
                    float light = 1 - .54f * shade + .31f * lift * sheen * sheen;
                    tint[Front + k] = tint[Back + k] = new Color(light, light - .05f * shade, light - .11f * shade, 1);
                }

                // Feather the projected silhouette on both sides. The shadow
                // widens as the paper lifts and stops at the edge of the book.
                int j = Shadow + row * ShadowStops;
                float blur = .18f * lift;
                for (int i = -4; i <= 4; i++)
                {
                    int step = Mathf.Abs(i);
                    float extent = i < 0 ? -left : right;
                    float distance = Mathf.Clamp(extent + (step - 2) * blur * .5f, 0, 1);
                    float alpha = step == 0 ? .66f : step == 1 ? .49f : step == 2 ? .32f : step == 3 ? .10f : 0;
                    float px = spine + (i == 0 ? 0 : Mathf.Sign(i) * direction * width * distance);
                    Paint(j + 4 + i, new Vector2(px, y), new Color(.066f, .021f, .01f, alpha * lift));
                }

                // A thin, lit paper edge with a darker cut just beneath it.
                j = Edge + row * 4;
                Vector2 rim = Vector2.right * direction * width * .002f;
                Paint(j, point - 2 * rim, Color.clear);
                Paint(j + 1, point - rim, new Color(.12f, .04f, .01f, lift));
                Paint(j + 2, point, new Color(1, .86f, .56f, lift));
                Paint(j + 3, point + rim, Color.clear);
            }

            // Painter's order. The outer strips rise above the inner strips,
            // so the curling tip can obscure the print below it without a depth buffer.
            for (int row = 0; row < Rows; row++)
                for (int i = 0; i < ShadowStops - 1; i++)
                    Quad(Shadow + row * ShadowStops + i, ShadowStops);
            for (int col = 0; col < Columns; col++)
                for (int row = 0; row < Rows; row++)
                {
                    int a = Front + col * (Rows + 1) + row, b = a + Rows + 1;
                    Face(a, b, a + 1, direction);
                    Face(a + 1, b, b + 1, direction);
                }
            for (int row = 0; row < Rows; row++)
                for (int i = 0; i < 3; i++)
                    Quad(Edge + row * 4 + i, 4);

            mesh.SetVertices(positions);
            mesh.SetUVs(0, uv);
            mesh.SetUVs(1, source);
            mesh.SetColors(tint);
            mesh.SetTriangles(indices, 0);
        }
    }
}
