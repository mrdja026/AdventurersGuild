using UnityEngine;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    // Original two-colour frontispiece. All marks are drawn once, on a
    // transparent plate, so the parchment fibres show through the illustration.
    sealed partial class GuildEngraving
    {
        readonly int W,H;
        readonly Color32[] pixels;

        // Each unit on the engraved plate covers two pixels in either direction.
        public GuildEngraving(int width=828,int height=536)
        {
            W=width;
            H=height;
            pixels=new Color32[W*H];
        }
        readonly System.Random rng=new System.Random(1863);
        readonly Color32 pen=new Color32(66,48,30,250);
        readonly Color32 ochre=new Color32(157,91,40,225);
        readonly Color32 distant=new Color32(127,97,66,145);
        readonly Color32 paper=new Color32(245,227,190,244);
        readonly Color32 shadow=new Color32(183,146,100,232);
        readonly Color32 roof=new Color32(167,76,42,243);

        float J(float n) => (float)rng.NextDouble()*n;

        public static Texture2D Draw()
        {
            var plate=new GuildEngraving();
            plate.Sketch();
            return LedgerTexture("Riverside guildhall",plate.W,plate.H,plate.pixels);
        }

        void Stroke(float x,float y,float a,float b,Color32 color,float radius=.65f)
        {
            float dx=2*(a-x),dy=2*(b-y);
            int steps=Max(1,CeilToInt(Max(Abs(dx),Abs(dy))));
            int reach=CeilToInt(radius*2);
            for(int n=0;n<=steps;n++)
            {
                float fx=x*2+dx*n/steps,fy=y*2+dy*n/steps;
                int ix=RoundToInt(fx),iy=RoundToInt(fy);
                for(int j=iy-reach;j<=iy+reach;j++)
                for(int i=ix-reach;i<=ix+reach;i++)
                {
                    if ((uint)i>=W || (uint)j>=H) continue;
                    float r=2*radius;
                    if ((fx-i)*(fx-i)+(fy-j)*(fy-j)<r*r) pixels[(H-1-j)*W+i]=color;
                }
            }
        }

        void Outline(Color32 color,params float[] p)
        {
            for(int i=2;i<p.Length;i+=2) Stroke(p[i-2],p[i-1],p[i],p[i+1],color);
        }

        void Polygon(Color32 fill,params float[] p)
        {
            var xs=new float[p.Length/2];
            for(int row=0;row<H;row++)
            {
                float y=row*.5f;
                int count=0;
                for(int i=0;i<p.Length;i+=2)
                {
                    int k=(i+2)%p.Length;
                    if ((p[i+1]>y)==(p[k+1]>y)) continue;
                    xs[count++]=2*(p[i]+(p[k]-p[i])*(y-p[i+1])/(p[k+1]-p[i+1]));
                }
                System.Array.Sort(xs,0,count);
                for(int i=1;i<count;i+=2)
                    for(int x=Max(0,(int)xs[i-1]);x<Min(W,xs[i]);x++)
                        pixels[(H-1-row)*W+x]=fill;
            }
            Outline(pen,p);
            Stroke(p[0],p[1],p[p.Length-2],p[p.Length-1],pen);
        }

        void Fir(float x,float y,float size,Color32 color)
        {
            Stroke(x,y,x,y-size,color,size>45?1:.5f);
            for(float s=4;s<size*.9f;s+=1.5f+J(1.6f))
            {
                float v=y-size+s;
                for(int side=-1;side<=1;side+=2)
                {
                    float w=side*s*(.11f+J(.13f));
                    Stroke(x,v,x+w,v+size*.086f+J(2),color,.86f);
                    Stroke(x,v+2,x+w*.7f,v+size*.08f+J(1),color,.55f);
                }
            }
        }

        void Window(int x,int y)
        {
            Polygon(pen,x-5,y+9,x-5,y-5,x,y-10,x+5,y-5,x+5,y+9);
            Stroke(x,y-7,x,y+8,paper,.55f);
            Stroke(x-4,y,x+4,y,paper,.52f);
            Stroke(x-7,y+10,x+7,y+10,pen,1);
        }

        void Sketch()
        {
            // Mountains, sun and flocks behind the ridge.
            for(int n=0;n<32;n++)
            {
                float a=PI*n/16;
                Stroke(263+29*Cos(a),62+29*Sin(a),263+(31+n%2*7)*Cos(a),62+(31+n%2*7)*Sin(a),ochre,.45f);
            }
            for(float y=-24;y<=24;y+=1.8f)
            {
                float half=Sqrt(576-y*y);
                Stroke(263-half,62+y,263+half,62+y,ochre,.47f);
            }
            for(int i=0;i<8;i++)
            {
                float x=46+J(84),y=22+J(26);
                Outline(pen,x-5,y-2,x,y,x+4,y-3);
            }
            for(int m=0;m<2;m++)
            {
                float last=0;
                for(int x=10;x<=402;x++)
                {
                    float v=121+32*m-65*Exp(-Pow((x-119)/37f,2))-53*Exp(-Pow((x-308)/40f,2))
                        +13*Sin(x*.09f+m)+9*Cos(x*.185f)+J(2);
                    if (x>10) Stroke(x-1,last,x,v,distant,.62f);
                    if (x%3==0) Stroke(x,v,x+7+J(7),v+13+J(23),distant,.44f);
                    last=v;
                }
            }
            for(int i=0;i<62;i++) Fir(27+J(350),165+J(17),15+J(60),distant);
            // Far bank and the hall's stone retaining wall.
            Polygon(paper,46,176,105,165,296,153,357,178,324,195,135,193);
            Polygon(shadow,111,160,308,149,319,178,112,184);
            for(int i=0;i<5;i++)
            {
                Stroke(112,162+i*5,309,152+i*5,pen,.44f);
                for(int x=115+(i%2)*6;x<302;x+=12)
                    Stroke(x,167+i*5-x*.05f,x,172+i*5-x*.05f,pen,.45f);
            }
            // Tower cap and a forked banner.
            Polygon(shadow,126,160,126,82,158,82,158,157);
            Polygon(roof,118,86,143,32,166,85);
            for(int i=0;i<7;i++) Stroke(143,36,121+i*6,85,pen,.46f);
            Stroke(143,33,143,7,pen,1);
            Polygon(roof,143,8,159,13,179,9,171,16,178,21,159,25,143,21);
            Window(141,104);
            // South wing, clay-tiled roof and chimney.
            Polygon(shadow,213,171,214,99,298,106,298,165);
            Polygon(paper,265,91,265,64,276,64,276,95);
            Polygon(roof,262,64,262,59,279,59,279,64);
            Polygon(roof,202,45,275,81,307,116,229,110);
            for(int i=0;i<10;i++)
                Stroke(207+i*7,49+i*3.3f,235+i*7.5f,110+i*.52f,pen,.48f);
            for(int i=0;i<4;i++) Stroke(231,87+i*7,277+i*8,91+i*8,pen,.46f);
            Window(278,133);
            Stroke(264,113,264,167,pen,1.4f);
            Stroke(296,116,296,164,pen,1.5f);
            Stroke(259,147,298,145,pen,1.4f);
            // Steep front gable, timber braces and arched door.
            Polygon(paper,155,174,155,102,202,45,250,104,250,171);
            Polygon(roof,143,111,202,35,261,112,252,113,202,48,152,114);
            for(int side=-1;side<=1;side+=2)
            {
                Stroke(202+side*44,105,202+side*44,172,pen,2);
                Stroke(202+side*16,86,202+side*16,170,pen,1.36f);
                Stroke(202+side*42,131,202+side*19,146,pen,1.27f);
                Stroke(202+side*42,167,202+side*19,148,pen,1.27f);
                Window(202+side*30,120);
            }
            Stroke(155,105,250,105,pen,2);
            Stroke(155,134,249,134,pen,1.62f);
            Stroke(202,48,202,105,pen,1.45f);
            Polygon(roof,190,82,202,78,214,82,212,95,202,101,192,95);
            Outline(paper,196,85,207,95);
            Outline(paper,208,85,197,95);
            Polygon(pen,190,173,190,149,195,142,202,140,209,142,214,149,214,173);
            for(int i=0;i<5;i++) Stroke(194+i*4,149,194+i*4,171,ochre,.49f);
            for(int i=0;i<4;i++) Stroke(187-i*2,174+i*3,217+i*2,174+i*3,pen,.92f);
            // Stone bridge, shadow under its arch and river ripples.
            for(int i=0;i<212;i++)
            {
                float y=192+J(65),x=206+(J(2)-1)*(248-y+62)*1.68f;
                Stroke(x,y,x+3+J(19),y,distant,.53f);
            }
            Polygon(shadow,69,232,156,195,246,175,256,188,216,198,199,202,190,194,172,193,148,207,139,223,84,244);
            Polygon(paper,69,232,58,224,125,184,199,174,246,175,156,195);
            Stroke(71,226,156,191,pen,.76f);
            for(int i=0;i<9;i++) Stroke(85+i*6,223-i*2,90+i*6,238-i*2.5f,pen,.53f);
            for(int i=0;i<11;i++) Stroke(163+i*7,193-i*1.6f,165+i*7,188-i*1.6f,pen,.54f);
            for(int i=0;i<19;i++)
            {
                float x=34+J(67);
                if (i%2==1) x=414-x;
                Fir(x,177+J(29),44+J(68),pen);
            }
            for(int i=0;i<112;i++)
            {
                float x=20+J(97);
                if(i%2==1)x=414-x;
                float y=196+J(42);
                Stroke(x,y,x+J(11)-5,y-3-J(9),pen,.55f);
            }
        }
    }
}
