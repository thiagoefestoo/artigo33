using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Artigo33.Tests.InventoryEquipment
{
    internal static class PhoneWidgets
    {
        internal static Color Hex(int rgb, float alpha = 1f) =>
            new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)(alpha*255));

        // Coordinates are measured from the top centre of the 420 x 850 display.
        internal static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var go = new GameObject(name,typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f,1);
            rect.anchoredPosition = new Vector2(x,-y);
            rect.sizeDelta = new Vector2(w,h);
            return rect;
        }

        internal static RectTransform Panel(Transform parent,string name,float x,float y,float w,float h,
            float radius,Color tint,Color? end=null)
        {
            var rect = Rect(parent,name,x,y,w,h);
            var g = rect.gameObject.AddComponent<PhoneGraphic>();
            g.radius = radius;
            g.color = tint;
            g.bottom = end ?? tint;
            return rect;
        }

        internal static void Symbol(Transform parent,Glyph glyph,float x,float y,float size,Color tint)
        {
            var g = Rect(parent,glyph.ToString(),x,y,size,size).gameObject.AddComponent<PhoneGraphic>();
            g.glyph = glyph;
            g.color = tint;
        }

        internal static TextMeshProUGUI Label(Transform parent,string text,float x,float y,float w,float size,
            Color? tint=null,TextAlignmentOptions align=TextAlignmentOptions.Center,bool bold=false)
        {
            var label = Rect(parent,text,x,y,w,size*1.5f).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = TMP_Settings.defaultFontAsset;
            label.text = text;
            label.richText = false;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.alignment = align;
            label.color = tint ?? Color.white;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.raycastTarget = false;
            return label;
        }

        internal static void Bind(RectTransform rect,Action action) =>
            rect.gameObject.AddComponent<PhoneAction>().Activate = action;

        internal static void Button(Transform parent,string title,float x,float y,float w,Color tint,Action action)
        {
            var rect = Panel(parent,title,x,y,w,50,16,tint);
            Bind(rect,action);
            Label(rect,title,0,25,w-6,19,null,TextAlignmentOptions.Center,true);
        }

        internal static void Icon(Transform parent,Glyph glyph,Color accent,float x,float y,float size)
        {
            var tile = Panel(parent,"Tile",x,y,size,size,size*.31f,
                Color.Lerp(accent,Color.white,.21f),Color.Lerp(accent,Color.black,.19f));
            Symbol(tile,glyph,0,size/2,size,accent);
        }

        static Texture2D wallpaper;

        internal static void Wallpaper(Transform parent)
        {
            if (!wallpaper)
            {
                const int w=256, h=512;
                wallpaper = new Texture2D(w,h,TextureFormat.RGBA32,false)
                    { name="Aurora", wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave };
                var pixels = new Color32[w*h];
                for (int i=0;i<w;i++)
                {
                    float x=i/(float)w;
                    float crest=.30f+.102f*Mathf.Sin(4.7f*x+.3f);
                    float fold=.64f-.31f*x+.08f*Mathf.Sin(4*x);
                    for(int j=0;j<h;j++)
                    {
                        float y=1-j/(float)h;
                        Color c=Hex(0x050619);
                        c += Hex(0x272599)*Mathf.Exp(-5*x*x-16*(y-.2f)*(y-.2f));
                        float d=y-crest;
                        float light = 1f - .76f*Mathf.Exp(-1100*(y-.23f)*(y-.23f));
                        c += Hex(0x2859ee)*(light*Mathf.Exp(-Mathf.Abs(d)*(d<0?12:48)));
                        c += Hex(0x58aaff)*(light*Mathf.Exp(-Mathf.Abs(d)*225));
                        d=y-fold;
                        c += Hex(0x913bfb)*Mathf.Exp(-Mathf.Abs(d)*(d<0?24:9))*(.55f+.45f*x);
                        c += Hex(0x7327eb)*Mathf.Exp(-9*(x-1)*(x-1)-20*(y-.84f)*(y-.84f));
                        c *= 1f - .38f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.46f,y));
                        c.a=1;
                        pixels[j*w+i]=c;
                    }
                }
                wallpaper.SetPixels32(pixels);
                wallpaper.Apply(false,true);
            }
            Rect(parent,"Aurora",0,425,420,850).gameObject.AddComponent<RawImage>().texture=wallpaper;
        }
    }
}
