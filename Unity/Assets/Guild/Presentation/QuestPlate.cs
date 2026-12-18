using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    Texture2D questPlate;

    void ReleaseQuest()
    {
        if (questPlate) Destroy(questPlate);
        if (skillCompass) Destroy(skillCompass);
        foreach (var plate in skillPlates) if (plate) Destroy(plate);
    }

    // Printed once on transparent vellum. The image belongs to the posting,
    // so it stays the same through the journey and the return report.
    sealed partial class GuildEngraving
    {
        public static Texture2D DrawQuest()
        {
            var p = new GuildEngraving(906, 294);
            p.Clearing();
            return LedgerTexture("Clearing at dusk", p.W, p.H, p.pixels);
        }

        void Clearing()
        {
            var pine = new Color32(40, 77, 64, 250);
            var amber = new Color32(233, 153, 46, 254);

            // Shaded ridgeline, a setting sun and crows above the road.
            for (int i = -18; i <= 18; i++)
            {
                float r = Sqrt(324 - i*i);
                Stroke(208-r, 29+i, 208+r, 29+i, amber, .55f);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = 115 + J(65), y = 12 + J(16);
                Outline(pen, x-4,y-2, x,y, x+4,y-3);
            }
            for (int x = 6; x < 447; x++)
            {
                float y = 52 + 11*Sin(x*.038f) + 5*Cos(x*.122f) + 2*Sin(x*.26f) + J(2);
                Stroke(x, y, x, 79, paper);
                if (x%3 == 0) Stroke(x,y,x-5,y+13+J(14),distant,.42f);
                Stroke(x, y, x+1, y, distant);
            }
            for (int i = 0; i < 98; i++) Fir(16+J(417), 87+J(8), 15+J(26), distant);
            for (int i = 0; i < 34; i++) Fir(21+J(405), 95+J(9), 15+J(32), pine);

            // Two ranks of canvas, guy ropes and the company's forked banner.
            Pavilion(195,91,28);
            Pavilion(339,96,34);
            Pavilion(270,105,54);
            Stroke(270,51,270,11,pen,1);
            Polygon(roof,270,13, 291,17, 310,13, 301,22, 310,28, 290,31, 270,27);
            Stroke(278,17,287,26,paper,1);
            Stroke(287,18,278,25,paper,1);
            for (int i = 0; i < 120; i++)
            {
                float x = 18+J(415), y = 109+J(29);
                Stroke(x,y,x+J(12),y-1,distant,.48f);
            }
            for (int i = 0; i < 16; i++)
            {
                float x = 25+J(105);
                Fir(i%2 == 0 ? x : 453-x, 105+J(25), 45+J(59), pine);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = 17+i*12;
                Fir(x,139,127-i*9,pen);
                Fir(453-x,139,120-i*8,pen);
            }
            for (int i = 0; i < 130; i++)
            {
                float x = 13+J(145);
                if (i%2 == 1) x = 453-x;
                float y = 124+J(16);
                Stroke(x,y,x+J(11)-5,y-2-J(9),pine,.6f);
            }

            // The watchman's brass lantern on a weathered timber spar.
            Polygon(shadow,50,141, 48,22, 58,16, 62,141);
            Polygon(shadow,39,27, 107,20, 112,28, 43,35);
            for (int i = 0; i < 6; i++) Stroke(51+J(7),37+J(29),54+J(5),95+J(43),ochre,.46f);
            Outline(pen,88,22, 89,35, 82,42, 88,49, 95,42, 89,35);
            Polygon(amber,68,64, 108,64, 105,108, 71,108);
            Polygon(paper,83,104, 77,94, 83,80, 86,87, 91,74, 99,95, 93,104);
            Polygon(roof,63,65, 82,50, 82,46, 95,46, 95,50, 114,65);
            Polygon(ochre,63,65, 114,65, 111,70, 66,70);
            Polygon(ochre,71,105, 105,105, 109,112, 68,112);
            for (int i = 0; i < 4; i++) Stroke(69+i*13,70,72+i*11,105,pen,1.45f);
            for (int i = 0; i < 4; i++) Stroke(80+i*5,54,72+i*10,64,pen,.56f);
            Stroke(68,88,108,88,pen,1);
            for (int i = 0; i < 7; i++)
                Stroke(116,68+i*7, 122+J(9),60+i*10,ochre,.65f);

            foreach (int d in new[]{1,5})
                Outline(ochre, d,d, 452-d,d, 452-d,146-d, d,146-d, d,d);
            foreach (int x in new[]{6,446})
            foreach (int y in new[]{6,140})
                Polygon(ochre,x-5,y,x,y-5,x+5,y,x,y+5);
        }

        void Pavilion(int x, int y, int h)
        {
            float w = h*.84f;
            Stroke(x-w*1.4f,y+3,x,y-h,pen);
            Stroke(x+w*1.4f,y+3,x,y-h,pen);
            Polygon(paper,x-w,y,x-w,y-h*.4f,x,y-h,x+w,y-h*.4f,x+w,y);
            Polygon(shadow,x,y-h,x+w,y-h*.4f,x+w,y,x+w*.52f,y);
            Polygon(roof,x-w*1.12f,y-h*.4f,x,y-h,x+w*1.12f,y-h*.4f);
            for (int i = -2; i <= 2; i++)
                Stroke(x,y-h,x+i*w*.38f,y-h*.4f,pen,.5f);
            Polygon(pen,x-w*.45f,y,x,y-h*.4f,x+w*.4f,y);
            Stroke(x,y-h,x,y-h-10,pen);
        }
    }
}
