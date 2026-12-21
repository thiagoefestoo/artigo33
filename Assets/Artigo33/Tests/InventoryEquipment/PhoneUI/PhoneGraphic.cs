using UnityEngine;
using UnityEngine.UI;

namespace Artigo33.Tests.InventoryEquipment
{
    internal enum Glyph
    {
        Panel, Bag, Map, Contacts, Bank, Chat, Car, Target, Settings, Camera, Shop, Profile, News,
        Signal, Battery, Back, Pix, Statement, Eye,
        Cross, Bolt, Meal, Drop, Breath, Pulse, Clean, Plane, Fitness, Tools, Chip, Fish, Career, Bars
    }

    // Each glyph uses a 64-unit drawing area, independent of the world-space canvas scale.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class PhoneGraphic : MaskableGraphic
    {
        internal Glyph glyph;
        internal float radius;
        internal Color bottom;
        VertexHelper mesh;
        Vector2 scale;

        void Vertex(float x, float y, Color tint)
        {
            mesh.AddVert(new Vector3((x - 32) * scale.x, (32 - y) * scale.y), tint, new Vector2(.5f,.5f));
        }

        void Box(float x, float y, float w, float h, float r, Color top, Color end)
        {
            int first = mesh.currentVertCount;
            Vertex(x + w/2, y + h/2, Color.Lerp(top, end, .5f));
            float rx = Mathf.Min(w/2, r/scale.x);
            float ry = Mathf.Min(h/2, r/scale.y);
            const int steps = 8;
            for (int corner = 0; corner < 4; ++corner)
            {
                float cx = x + (corner == 0 || corner == 3 ? w-rx : rx);
                float cy = y + (corner < 2 ? h-ry : ry);
                for (int i=0; i<=steps; ++i)
                {
                    float angle = (corner + i/(float)steps) * Mathf.PI/2;
                    float py = cy + ry*Mathf.Sin(angle);
                    Vertex(cx + rx*Mathf.Cos(angle), py, Color.Lerp(top,end,(py-y)/h));
                    int n = mesh.currentVertCount-1;
                    if (n > first+1) mesh.AddTriangle(first,n-1,n);
                }
            }
            mesh.AddTriangle(first, mesh.currentVertCount-1, first+1);
        }

        void Fill(float x,float y,float w,float h,float r,Color c) => Box(x,y,w,h,r*scale.x,c,c);
        void Dot(float x,float y,float r,Color c) => Fill(x-r,y-r,r*2,r*2,r,c);

        void Line(float x,float y,float u,float v,float width,Color c)
        {
            var d = new Vector2(y-v,u-x).normalized * width/2;
            int n = mesh.currentVertCount;
            Vertex(x+d.x,y+d.y,c); Vertex(x-d.x,y-d.y,c);
            Vertex(u-d.x,v-d.y,c); Vertex(u+d.x,v+d.y,c);
            mesh.AddTriangle(n,n+1,n+2); mesh.AddTriangle(n,n+2,n+3);
            Dot(x,y,width/2,c); Dot(u,v,width/2,c);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            mesh = vh;
            vh.Clear();
            scale = rectTransform.rect.size / 64;
            if (scale.x <= 0 || scale.y <= 0) return;
            var white = Color.white;
            var ink = new Color(.06f,.095f,.19f);
            var soft = new Color(1,1,1,.65f);
            if (glyph == Glyph.Panel)
            {
                Box(0,0,64,64,radius,color,bottom);
                return;
            }
            switch (glyph)
            {
                case Glyph.Cross:
                    Fill(24,8,16,48,3,white); Fill(8,24,48,16,3,white); break;
                case Glyph.Bolt:
                    Line(39,8,18,34,9,white); Line(18,34,46,30,8,white); Line(46,30,25,56,9,white); break;
                case Glyph.Meal:
                    for(int i=0;i<3;i++) Line(11+i*8,9,11+i*8,26,4,white);
                    Line(11,26,27,26,5,white); Line(19,26,19,56,5,white);
                    Fill(40,8,12,30,6,white); Line(49,28,49,56,5,white); break;
                case Glyph.Drop:
                    for(int i=0;i<16;i++) Dot(32,10+i*2,2+i,white);
                    Dot(26,42,4,color); break;
                case Glyph.Breath:
                    for(int i=0;i<3;i++) Line(8,19+i*13,48-i*6,19+i*13,5,white);
                    Dot(47,14,8,white); Dot(47,14,3,color); break;
                case Glyph.Pulse:
                    Line(6,33,19,33,5,white); Line(19,33,26,10,5,white); Line(26,10,37,54,5,white);
                    Line(37,54,44,33,5,white); Line(44,33,58,33,5,white); break;
                case Glyph.Clean:
                    Dot(23,38,16,white); Dot(23,38,11,color); Dot(42,17,10,white); Dot(50,43,5,white); break;
                case Glyph.Plane:
                    Fill(28,5,8,53,4,white); Line(5,37,32,23,8,white); Line(59,37,32,23,8,white);
                    Line(20,55,44,55,5,white); break;
                case Glyph.Fitness:
                    Fill(4,19,10,26,3,white); Fill(50,19,10,26,3,white); Fill(10,29,44,6,2,white); break;
                case Glyph.Tools:
                    Line(12,52,42,22,10,white); Dot(42,22,13,white); Dot(48,16,9,color); break;
                case Glyph.Chip:
                    for(int i=16;i<=48;i+=8){ Line(i,7,i,57,3,white); Line(7,i,57,i,3,white); }
                    Fill(12,12,40,40,5,white); Fill(20,20,24,24,3,color); break;
                case Glyph.Fish:
                    Fill(7,17,37,30,15,white); Dot(18,28,3,color);
                    Line(40,32,55,19,6,white); Line(40,32,55,45,6,white); break;
                case Glyph.Career:
                    Fill(21,9,22,16,5,white); Fill(26,14,12,10,2,color);
                    Fill(6,20,52,33,6,white); Fill(6,32,52,4,1,color); break;
                case Glyph.Bars:
                    for(int i=0;i<3;i++) Fill(10+17*i,36-13*i,11,17+13*i,3,white); break;
                case Glyph.Bag:
                    Fill(24,11,16,14,6,white); Fill(28,15,8,9,3,color);
                    Fill(14,18,36,35,10,white); Fill(18,34,28,15,5,color);
                    Fill(21,37,22,3,1.5f,white); Fill(37,39,3,5,1,white);
                    break;
                case Glyph.Map:
                    Line(13,44,24,22,10,soft); Line(24,22,41,43,10,white); Line(41,43,51,24,10,soft);
                    Dot(32,25,14,Color.white); Line(32,25,32,40,10,white);
                    Dot(32,25,6,color); break;
                case Glyph.Contacts:
                    Fill(14,12,36,40,6,white); Fill(17,15,5,34,2,color);
                    Dot(35,26,6,color); Fill(26,34,18,9,4,color); break;
                case Glyph.Pix:
                    Line(6,32,32,6,5,color); Line(32,6,58,32,5,color);
                    Line(58,32,32,58,5,color); Line(32,58,6,32,5,color);
                    Line(16,22,22,22,4,color); Line(22,22,42,42,4,color);
                    Line(42,42,48,42,4,color); Line(16,42,22,42,4,color);
                    Line(22,42,42,22,4,color); Line(42,22,48,22,4,color); break;
                case Glyph.Statement:
                    Fill(11,5,42,54,8,color); Fill(16,10,32,44,4,white);
                    for(int i=0;i<3;i++) Fill(21,20+10*i,i==2?14:22,4,2,color);
                    break;
                case Glyph.Eye:
                    for(int i=0;i<16;i++){
                        float a=i*2*Mathf.PI/16,b=(i+1)*2*Mathf.PI/16;
                        Line(32+26*Mathf.Cos(a),32+17*Mathf.Sin(a),32+26*Mathf.Cos(b),32+17*Mathf.Sin(b),4,color);
                    }
                    Dot(32,32,8,color); break;
                case Glyph.Bank:
                    Line(13,24,32,14,5,white); Line(32,14,51,24,5,white);
                    Fill(13,24,38,4,2,white); Fill(12,46,40,5,2,white);
                    for(int i=0;i<4;i++) Fill(16+i*9,30,5,14,2,white);
                    break;
                case Glyph.Chat:
                    Fill(11,14,42,32,13,white); Line(19,49,28,41,6,white);
                    for(int i=0;i<3;i++) Dot(23+i*9,30,2.7f,color);
                    break;
                case Glyph.Car:
                    Fill(15,17,34,22,9,white); Fill(19,21,26,13,6,color);
                    Fill(11,29,42,17,6,white); Fill(14,42,7,9,3,white); Fill(43,42,7,9,3,white);
                    Dot(19,37,3,color); Dot(45,37,3,color); break;
                case Glyph.Target:
                    Dot(31,33,20,white); Dot(31,33,15,color); Dot(31,33,10,white); Dot(31,33,5,color);
                    Line(32,32,51,13,4,white); Fill(43,13,8,8,2,white); break;
                case Glyph.Settings:
                    for(int i=0;i<8;i++)
                    {
                        float a = i*Mathf.PI/4;
                        Line(32,32,32+18*Mathf.Cos(a),32+18*Mathf.Sin(a),9,white);
                    }
                    Dot(32,32,17,white); Dot(32,32,10,color); Dot(32,32,5,white); break;
                case Glyph.Camera:
                    Fill(22,13,20,12,4,white); Fill(10,19,44,31,8,white);
                    Dot(32,34,12,ink); Dot(32,34,7,color); Dot(35,31,2.5f,white); Dot(48,25,2,ink); break;
                case Glyph.Shop:
                    Fill(14,25,36,26,4,white); Fill(21,34,10,17,2,color); Fill(35,34,10,9,2,color);
                    for(int i=0;i<5;i++) Fill(12+8*i,15,8,15,3,i%2==0?white:soft); break;
                case Glyph.Profile:
                    Dot(32,23,11,white); Fill(14,37,36,16,8,white); break;
                case Glyph.News:
                    Fill(12,14,40,36,5,white); Fill(17,20,30,5,2,color); Fill(17,29,13,15,2,color);
                    for(int i=0;i<3;i++) Fill(33,29+i*6,14,3,1,color); break;
                case Glyph.Signal:
                    for(int i=0;i<4;i++) Fill(5+i*14,41-i*10,10,13+i*10,2,white); break;
                case Glyph.Battery:
                    Fill(1,13,56,38,8,white); Fill(5,18,48,28,4,ink); Fill(8,21,38,22,2,white);
                    Fill(59,25,5,14,2,white); break;
                case Glyph.Back:
                    Line(40,13,21,32,6,white); Line(21,32,40,51,6,white); break;
            }
        }
    }
}
