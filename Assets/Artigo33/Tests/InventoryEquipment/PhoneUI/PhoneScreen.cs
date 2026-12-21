using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using static Artigo33.Tests.InventoryEquipment.PhoneWidgets;

namespace Artigo33.Tests.InventoryEquipment
{
    // The shell owns only the contents of the existing display. It cannot close the handset.
    internal sealed class PhoneScreen
    {
        sealed class App
        {
            internal readonly string title;
            internal readonly Glyph glyph;
            internal readonly Color accent;
            internal readonly Action<Transform> build;
            internal readonly bool favorite;
            internal App(string title,Glyph glyph,int rgb,Action<Transform> build=null,bool favorite=false)
            {
                this.title=title;
                this.glyph=glyph;
                accent=Hex(rgb);
                this.build=build;
                this.favorite=favorite;
            }
        }

        readonly Canvas canvas;
        readonly PhoneInventoryApp inventory;
        readonly PhoneBankApp bank;
        readonly PhoneProfileApp profile = new PhoneProfileApp();
        readonly CanvasGroup home, app;
        readonly TextMeshProUGUI time, status, date;
        readonly CultureInfo culture = CultureInfo.GetCultureInfo("pt-BR");
        DateTime nextMinute;
        App current;
        float progress = 1;
        internal string Page => current?.title ?? "Home";

        internal PhoneScreen(Canvas canvas,InventoryController items,EquipmentController gear,BankApiClient banking=null)
        {
            this.canvas=canvas;
            inventory=new PhoneInventoryApp(items,gear);
            bank=new PhoneBankApp(banking);
            var apps=new App[]
            {
                new("Inventário",Glyph.Bag,0x6854fd,inventory.Build),
                new("Mapa",Glyph.Map,0x00b78b,favorite:true),
                new("Contatos",Glyph.Contacts,0x2287ff,favorite:true),
                new("BB",Glyph.Bank,0x0959ff,bank.Build),
                new("Mensagens",Glyph.Chat,0x16bf65,favorite:true),
                new("Veículos",Glyph.Car,0xf96726),
                new("Missões",Glyph.Target,0xf44362),
                new("Configurações",Glyph.Settings,0x647899),
                new("Câmera",Glyph.Camera,0x526589,favorite:true),
                new("Loja",Glyph.Shop,0xf03c91),
                new("Meu Perfil",Glyph.Profile,0x009dce,profile.Build),
                new("Notícias",Glyph.News,0x3461ed)
            };
            var root=canvas.transform;
            Wallpaper(root);
            home=Rect(root,"Home Screen",0,425,420,850).gameObject.AddComponent<CanvasGroup>();
            app=Rect(root,"Aplicativo",0,425,420,850).gameObject.AddComponent<CanvasGroup>();
            var grid=home.transform;
            time=Label(grid,"00:00",0,128,380,85);
            time.characterSpacing=-4;
            date=Label(grid,"Data",0,194,400,21);
            var dock=Panel(grid,"Favoritos",0,728,382,96,36,Hex(0xd2dbff,.19f));
            int favorite=0;
            for(int i=0;i<apps.Length;i++)
            {
                var entry=apps[i];
                float x=(i%4-1.5f)*99;
                float y=315+i/4*126;
                var button=Rect(grid,entry.title,x,y+10,98,108);
                Bind(button,()=>Open(entry));
                if(entry.glyph==Glyph.Bank) PhoneBankApp.Logo(button,0,39,66);
                else Icon(button,entry.glyph,entry.accent,0,39,66);
                Label(button,entry.title,0,92,98,entry.title.Length>11?14:17);
                if (!entry.favorite) continue;
                var shortcut=Rect(dock,"Dock "+entry.title,(favorite++-1.5f)*92,48,88,88);
                Bind(shortcut,()=>Open(entry));
                Icon(shortcut,entry.glyph,entry.accent,0,44,62);
            }
            Panel(grid,"Página atual",0,651,22,6,3,Color.white);
            status=Label(root,"Hora",-154,24,82,17,null,TextAlignmentOptions.Center,true);
            Symbol(root,Glyph.Signal,111,24,21,Color.white);
            Label(root,"82%",148,24,49,15);
            Symbol(root,Glyph.Battery,184,24,24,Color.white);
            var back=Rect(root,"Voltar",-132,814,108,62);
            Symbol(back,Glyph.Back,0,31,30,Color.white);
            Bind(back,Back);
            var bar=Rect(root,"Home",0,814,142,62);
            Panel(bar,"Indicador",0,31,100,6,3,Color.white);
            Bind(bar,()=>ShowHome(false));
            ShowHome(true);
        }

        static void Clear(Transform parent)
        {
            foreach(Transform child in parent)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
        }

        void Open(App entry)
        {
            if (current!=null) return;
            current=entry;
            Clear(app.transform);
            var page=Panel(app.transform,entry.title+" Page",0,425,420,850,0,
                Color.Lerp(Hex(0x10132b),entry.accent,.29f),Hex(0x070b19));
            if(entry.build!=null) entry.build(page);
            else
            {
                Icon(page,entry.glyph,entry.accent,0,330,110);
                Label(page,entry.title,0,442,390,35,null,TextAlignmentOptions.Center,true);
                Label(page,"Em desenvolvimento",0,495,390,22,Hex(0xc3c9df));
            }
            Transition(false);
        }

        void Back()
        {
            if(current?.glyph==Glyph.Bank && bank.Back()) return;
            if(current?.glyph==Glyph.Bag && inventory.Back()) return;
            ShowHome(false);
        }

        internal void ShowHome(bool instant)
        {
            if(current==null && !instant) return;
            if(current?.glyph==Glyph.Bank) bank.Close();
            if(current?.glyph==Glyph.Profile) profile.Close();
            current=null;
            Transition(instant);
        }

        void Transition(bool instant)
        {
            progress=instant?1:0;
            home.gameObject.SetActive(true);
            app.gameObject.SetActive(true);
            Animate();
        }

        void Animate()
        {
            var entering=current==null?home:app;
            var leaving=current==null?app:home;
            float t=Mathf.SmoothStep(0,1,progress);
            entering.alpha=t;
            entering.transform.localScale=Vector3.one*Mathf.Lerp(.94f,1,t);
            leaving.alpha=1-t;
            if(progress>=1) leaving.gameObject.SetActive(false);
        }

        internal void Tick()
        {
            if(progress<1)
            {
                progress=Mathf.Min(1,progress+Time.deltaTime/.18f);
                Animate();
            }
            if(current?.glyph==Glyph.Bank) bank.Tick();
            if(current?.glyph==Glyph.Profile) profile.Tick(canvas);
            AnimatePress();
            var now=GameClock.Now;
            if(now>=nextMinute || (nextMinute-now).TotalMinutes>1)
            {
                time.text=status.text=now.ToString("HH:mm",culture);
                string day=now.ToString("dddd, d 'de' MMMM",culture);
                date.text=char.ToUpper(day[0],culture)+day.Substring(1);
                nextMinute=now.Date.AddMinutes(Math.Floor(now.TimeOfDay.TotalMinutes)+1);
            }
        }

        PhoneAction pending;
        Transform pressed;
        Vector2 localPoint;
        RectTransform ripple;
        CanvasGroup rippleAlpha;
        float pressAge, releaseAge;
        AudioSource speaker;
        AudioClip tick;

        internal bool Press(Vector2 point, out Vector3 contact)
        {
            contact=default;
            var display=(RectTransform)canvas.transform;
            if(pending || progress<1 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(display,point,canvas.worldCamera,out var local) ||
                !display.rect.Contains(local)) return false;
            foreach(var hit in canvas.GetComponentsInChildren<PhoneAction>())
            {
                if(!RectTransformUtility.RectangleContainsScreenPoint((RectTransform)hit.transform,point,canvas.worldCamera)) continue;
                if(pressed) pressed.localScale=Vector3.one;
                pending=hit;
                pressed=hit.transform;
                pressAge=0;
                localPoint=local;
                contact=display.TransformPoint(local);
                return true;
            }
            return false;
        }

        internal void Contact(float volume)
        {
            if(!pending) return;
            var button=pending;
            pending=null;
            releaseAge=0;
            pressed.localScale=Vector3.one*.91f;
            if(!ripple)
            {
                ripple=Panel(canvas.transform,"Touch",0,0,42,42,21,Color.white);
                ripple.anchorMin=ripple.anchorMax=new Vector2(.5f,.5f);
                rippleAlpha=ripple.gameObject.AddComponent<CanvasGroup>();
                rippleAlpha.blocksRaycasts=false;
            }
            ripple.anchoredPosition=localPoint;
            ripple.localScale=Vector3.one*.3f;
            rippleAlpha.alpha=.42f;
            ripple.gameObject.SetActive(true);
            if(volume>0) PlayTick(volume);
            button.Activate();
        }

        void AnimatePress()
        {
            if(pending)
            {
                pressAge+=Time.deltaTime;
                pressed.localScale=Vector3.one*Mathf.SmoothStep(1,.96f,pressAge/.08f);
            }
            releaseAge+=Time.deltaTime;
            if(!pending && pressed)
            {
                pressed.localScale=Vector3.one*Mathf.SmoothStep(.91f,1,releaseAge/.12f);
                if(releaseAge>=.12f) pressed=null;
            }
            if(!ripple || !ripple.gameObject.activeSelf) return;
            float t=Mathf.Clamp01(releaseAge/.17f);
            ripple.localScale=Vector3.one*Mathf.Lerp(.3f,1,t);
            rippleAlpha.alpha=.42f*(1-t);
            if(t>=1) ripple.gameObject.SetActive(false);
        }

        internal void CancelPress()
        {
            pending=null;
            if(pressed) pressed.localScale=Vector3.one;
            pressed=null;
            if(ripple) ripple.gameObject.SetActive(false);
            if(speaker) speaker.Stop();
        }

        void PlayTick(float volume)
        {
            if(!speaker)
            {
                speaker=canvas.gameObject.AddComponent<AudioSource>();
                speaker.playOnAwake=false;
                speaker.spatialBlend=0;
                const int hz=24000;
                var data=new float[1200];
                for(int i=0;i<data.Length;i++)
                {
                    float t=i/(float)hz;
                    float phase=2*Mathf.PI*780*t;
                    data[i]=(.6f*Mathf.Sin(phase)+.18f*Mathf.Sin(phase*1.54f))*
                        Mathf.Min(1,t*1000)*Mathf.Exp(-115*t);
                }
                tick=AudioClip.Create("Phone tap",data.Length,1,hz,false);
                tick.SetData(data,0);
                speaker.clip=tick;
            }
            speaker.volume=volume;
            speaker.Play();
        }

        internal void Dispose()
        {
            profile.Close();
            CancelPress();
            if(tick) UnityEngine.Object.Destroy(tick);
        }
    }

    public sealed class PhoneAction : MonoBehaviour
    {
        public Action Activate;
    }
}
