using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    sealed partial class GuildEngraving
    {
        public static Texture2D DrawAtlas()
        {
            var map = new GuildEngraving(906, 720);
            map.DrawValley();
            return LedgerTexture("Riverside crossing", map.W, map.H, map.pixels);
        }

        void DrawValley()
        {
            // Steep foothills along the northern border.
            for (int i = 0; i < 45; i++)
            {
                float x = 17+J(406), y = 17+J(321);
                for (int j = 0; j < 2; j++)
                    Outline(distant, x-9, y+j*3, x-2, y-2+j*3, x+6, y-1+j*3, x+11, y+2+j*3);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = 127+i*22, y = 15+J(26), h = 16+J(18);
                Outline(distant, x-h, y+h, x, y, x+6, y+9, x+9, y+10, x+h, y+h);
                for (int j = 1; j < h; j+=3)
                    Stroke(x+j*.85f, y+j+3, x+j*.4f, y+j+7+J(7), distant, .42f);
            }
            Wood(23, 38, 5, 3);
            Wood(152, 67, 6, 2);
            Wood(238, 60, 7, 2);
            Wood(370, 33, 6, 3);
            Wood(19, 128, 5, 4);
            Wood(347, 127, 8, 4);
            Wood(395, 172, 4, 5);
            Wood(18, 299, 5, 5);
            Wood(214, 305, 7, 4);
            Wood(167, 218, 5, 2);

            Road(109, 85, 232, 150);
            Road(237, 154, 363, 57);
            Road(222, 152, 77, 203);
            Road(76, 193, 121, 249);
            Road(240, 145, 307, 232);
            Road(307, 230, 371, 194);
            Road(304, 267, 325, 362);
            River();
            Compass(367, 318);

            // Guildhall with a forked pennant, a cluster of shops and a watchtower.
            Tower(80, 85, 37);
            Stroke(80, 43, 80, 11, pen);
            Polygon(roof, 80, 12, 98, 15, 108, 13, 103, 19, 108, 23, 97, 25, 80, 22);
            Roofline(99, 85, 14);
            Roofline(140, 85, 7);
            Roofline(355, 57, 10);
            Roofline(206, 141, 9);
            Roofline(261, 140, 8);
            Tower(246, 128, 29);
            Roofline(231, 141, 12);
            Roofline(64, 190, 11);
            Roofline(95, 187, 7);
            Tower(328, 212, 26);
            Roofline(350, 211, 10);
            Roofline(378, 212, 8);
            Roofline(108, 316, 8);
            Roofline(159, 318, 9);

            // Ruled margin with a diamond at each corner.
            foreach (int d in new[] { 1, 5 })
                Outline(ochre, d, d, 452-d, d, 452-d, 359-d, d, 359-d, d, d);
            foreach (int x in new[] { 6, 446 })
            foreach (int y in new[] { 6, 353 })
                Polygon(ochre, x-5, y, x, y-5, x+5, y, x, y+5);
        }

        void Wood(int x, int y, int columns, int rows)
        {
            for (int j = 0; j < rows; j++)
            for (int i = 0; i < columns; i++)
            {
                if (J(1) < .22f) continue;
                float a = x+i*11+J(6), b = y+j*10+J(6), h = 13+J(13);
                var green = J(1)<.5f ? new Color32(111,127,82,244) : new Color32(130,139,92,242);
                Stroke(a, b, a, b-h, pen, .94f);
                float w = h*.31f;
                Polygon(green, a-w,b-3, a-w*.5f,b-h*.42f, a-w*.8f,b-h*.38f, a-w*.39f,b-h*.64f,
                    a-w*.56f,b-h*.61f, a,b-h, a+w*.62f,b-h*.59f, a+w*.4f,b-h*.63f,
                    a+w*.87f,b-h*.39f, a+w*.57f,b-h*.45f, a+w,b-3);
                Stroke(a,b-2, a,b-h*.86f, pen, .5f);
                for (int k = 0; k < 3; k++)
                    Stroke(a, b-h*(.8f-k*.19f), a+w*(.37f+k*.16f), b-h*(.6f-k*.19f), pen, .45f);
            }
        }

        void Road(float x, float y, float a, float b)
        {
            Stroke(x, y, a, b, ochre, 4.1f);
            Stroke(x, y, a, b, new Color32(238,208,147,255), 3.25f);
            int steps = CeilToInt(Sqrt((a-x)*(a-x)+(b-y)*(b-y))/8);
            float dx = (a-x)/steps, dy = (b-y)/steps;
            for (int i = 0; i < steps; i++)
                Stroke(x+i*dx, y+i*dy, x+(i+.31f)*dx, y+(i+.31f)*dy, pen);
        }

        void River()
        {
            var water = new Color32(132,170,161,248);
            var deep = new Color32(52,102,97,244);
            float Bend(float x) => 258+12*Sin(x*.018f)+7*Sin(x*.039f-1)+.039f*x;
            for (int i = 5; i <= 896; i++)
            {
                float x = i*.5f, y = Bend(x);
                Stroke(x, y-17, x, y+17, water, .45f);
            }
            for (int j = -5; j <= 5; j++)
            for (int x = 3; x < 449; x++)
            {
                if (Abs(j) < 5 && Sin((x+j*59)*.19f) < -.53f) continue;
                float Rise(int a) => Bend(a)+j*3.5f+Sin(a*.26f+j*7)*.42f;
                Stroke(x, Rise(x), x+1, Rise(x+1), Abs(j) == 5 ? pen : j%3==0 ? paper : deep, .49f);
            }

            // Stone crossing and the plank jetty at the landing.
            for (int i = 0; i < 12; i++)
            {
                float y = 225+i*5, x = 298-i*.54f;
                Polygon(i%4 == 0 ? paper : shadow, x,y, x+20,y+2, x+19.5f,y+7, x-.5f,y+5);
                Stroke(x+6+J(8), y+2, x+6+J(8), y+3, ochre, .48f);
            }
            Stroke(299,226,292,285,pen,1.2f);
            Stroke(317,228,310,287,pen,1.2f);
            for (int i = 0; i < 8; i++)
                Polygon(shadow, 127,276+i*5, 143,276+i*5, 143,281+i*5, 127,281+i*5);

            // Flat-bottomed stone barge passing the sawyers.
            Stroke(43, 272, 87, 272, deep, 1.45f);
            Polygon(ochre, 43,263, 81,265, 88,261, 81,272, 49,271);
            Polygon(paper, 64,261, 65,238, 80,261);
            Stroke(62,264,62,235,pen,1);
            Polygon(roof, 62,236, 49,239, 62,241);
        }

        void Tower(int x, int y, int height)
        {
            int top = y-height;
            Polygon(shadow, x-9,y, x-9,top, x+9,top, x+9,y);
            Polygon(roof, x-12,top+2, x,top-24, x+12,top+2);
            for (int i = -2; i <= 2; i++) Stroke(x,top-24,x+i*4,top+2,pen,.47f);
            Stroke(x,top+8,x,top+14,pen,1.4f);
            Stroke(x-9,top+5,x+9,top+5,pen);
            for (int i = top+6; i < y; i+=4) Stroke(x+4,i,x+8,i-2,pen,.42f);
        }

        void Roofline(float x, float y, float s)
        {
            // Gable, clay tiles, half-timbered walls, narrow loft and arched door.
            void Face(Color32 color, params float[] p)
            {
                for (int i = 0; i < p.Length; i+=2)
                {
                    p[i] = x+s*p[i];
                    p[i+1] = y+s*p[i+1];
                }
                Polygon(color, p);
            }
            void Line(float u, float v, float a, float b, float r=.65f) =>
                Stroke(x+s*u, y+s*v, x+s*a, y+s*b, pen, r);
            Face(shadow, 1,0, 2.25f,-.48f, 2.25f,-1.95f, 1,-1.6f);
            Face(paper, -1,0, -1,-1.5f, 0,-2.85f, 1,-1.5f, 1,0);
            Face(roof, -1.3f,-1.38f, 0,-3.1f, 1.27f,-3.5f, 2.56f,-1.88f,
                1.2f,-1.4f, 0,-2.81f, -1,-1.38f);
            for (float k=.25f; k<1; k+=.24f) Line(k, -3.1f+k*1.4f, k+1.26f, -3.5f+k*1.4f, .45f);
            Line(-1,-1.44f,1,-1.44f);
            Line(0,-2.48f,0,-1.85f,.92f);
            Line(-.75f,-1.25f,-.75f,-.81f,.94f);
            Line(.75f,-1.25f,.75f,-.81f,.94f);
            Line(1.57f,-1.3f,1.57f,-.66f,1);
            Face(pen, -.35f,0, -.35f,-.94f, 0,-1.15f, .35f,-.94f, .35f,0);
        }

        void Compass(int x, int y)
        {
            float[] rings = { 21, 25 };
            for (int i = 0; i < 64; i++)
            {
                float a = PI*i/32, b = PI*(i+1)/32;
                foreach (float r in rings)
                    Stroke(x+r*Cos(a), y+r*Sin(a), x+r*Cos(b), y+r*Sin(b), pen, r==21 ? .45f : .85f);
                if (i%2 == 0) Stroke(x+21*Cos(a), y+21*Sin(a), x+25*Cos(a), y+25*Sin(a), ochre, .4f);
            }
            for (int i = 0; i < 8; i++)
            {
                float a = i*PI/4, u = Cos(a), v = Sin(a), r = i%2==0 ? 31 : 18;
                float hx = x+r*u, hy = y+r*v;
                Polygon(paper, x,y, hx,hy, x+7*u-3*v,y+7*v+3*u);
                Polygon(i==6 ? roof : ochre, x,y, hx,hy, x+7*u+3*v,y+7*v-3*u);
            }
            Polygon(roof, x-4,y, x,y+4, x+4,y, x,y-4);
            Polygon(paper, x-6,y-31, x-6,y-43, x+6,y-43, x+6,y-31);
            Outline(pen, x-3,y-33, x-3,y-41, x+3,y-33, x+3,y-41);
        }
    }
}
