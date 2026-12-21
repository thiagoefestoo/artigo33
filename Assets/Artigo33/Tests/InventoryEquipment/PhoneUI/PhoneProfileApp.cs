using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using static Artigo33.Tests.InventoryEquipment.PhoneWidgets;

namespace Artigo33.Tests.InventoryEquipment
{
    [Serializable]
    internal sealed class UrbanProfile
    {
        public string id, name, career, profession, assetCents, bankCents;
        public int level, currentXp, totalXp, xpToNextLevel, careerLevel, careerXp, respect, reputation, records, money;
        public long citySeconds;
        public int health, energy, hunger, thirst, breath, stress, hygiene;
        public int driving, piloting, fitness, mechanics, technology, medicine, negotiation, cooking, fishing, marksmanship;
    }

    internal sealed class PhoneProfileApp
    {
        static readonly CultureInfo Brazil = CultureInfo.GetCultureInfo("pt-BR");
        static readonly Color Mint = Hex(0x57ebcb), Muted = Hex(0xb4c8de), Card = Hex(0x182b43);
        static readonly string[] Tabs = { "Perfil", "Status", "Habilidades", "Carreira", "Estatísticas" };
        static readonly Glyph[] Icons = { Glyph.Profile, Glyph.Pulse, Glyph.Bars, Glyph.Career, Glyph.Statement };
        static readonly string[] Paths = { "UNEMPLOYED", "CRIMINAL", "POLICE", "BUSINESS" };
        static readonly string[] Careers = { "Desempregado", "Bandido", "Polícia", "Empresário" };

        Transform page;
        RectTransform body, viewport, list, thumb;
        UrbanProfile data;
        int tab, generation;
        string character;
        bool pending, dragging;
        float refreshAt, offset, lastY;

        internal void Build(Transform parent)
        {
            page = parent;
            GameplayInput.BeginEditing(page.gameObject);
            tab = 0;
            offset = 0;
            character = Selected();
            Refresh();
        }

        static string Selected() => GameManager.Instance ? GameManager.Instance.Characters.Selected?.id : null;

        internal void Close()
        {
            if (page) GameplayInput.EndEditing(page.gameObject);
            generation++;
            page = null;
            data = null;
            character = null;
            pending = dragging = false;
        }

        async void Refresh()
        {
            if (pending || !page) return;
            pending = true;
            int ticket = ++generation;
            if (data == null) Draw();
            UrbanProfile result = null;
            try
            {
                if (character != null)
                    result = await GameManager.Instance.Api.Send<UrbanProfile>("GET", "/characters/" + character + "/profile");
            }
            catch (Exception) { /* Keep transport details out of the phone. */ }
            if (ticket != generation || !page) return;
            pending = false;
            data = result != null && result.id == character && Selected() == character &&
                result.xpToNextLevel > 0 && Array.IndexOf(Paths,result.career) >= 0 ? result : null;
            refreshAt = Time.unscaledTime + 10;
            Draw();
        }

        internal void Tick(Canvas canvas)
        {
            if (!page) return;
            if (Selected() != character)
            {
                generation++;
                pending = false;
                data = null;
                character = Selected();
                Refresh();
            }
            if (data != null && Time.unscaledTime >= refreshAt && !dragging) Refresh();
            if (!viewport || !list) return;
            var mouse = Mouse.current;
            var touch = Touchscreen.current?.primaryTouch;
            bool finger = touch?.press.isPressed == true;
            if (!finger && mouse == null) return;
            var pos = finger ? touch.position.ReadValue() : mouse.position.ReadValue();
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport,pos,canvas.worldCamera,out var point)) return;
            bool inside = viewport.rect.Contains(point);
            if (finger ? touch.press.wasPressedThisFrame : mouse.leftButton.wasPressedThisFrame)
            {
                dragging = inside;
                lastY = point.y;
            }
            if (!finger && !mouse.leftButton.isPressed) dragging = false;
            if (dragging) offset += point.y - lastY;
            lastY = point.y;
            if (inside && !finger)
                offset -= Mathf.Clamp(mouse.scroll.ReadValue().y,-1,1)*78;
            Scroll();
        }

        void Scroll()
        {
            float range = list.rect.height - viewport.rect.height;
            offset = Mathf.Clamp(offset,0,range);
            list.anchoredPosition = new Vector2(0,-list.rect.height/2 + offset);
            thumb.anchoredPosition = new Vector2(193,-50 - offset/range*(viewport.rect.height-100));
        }

        static void Fit(TextMeshProUGUI text)
        {
            text.enableAutoSizing = true;
            text.fontSizeMin = 12;
            text.fontSizeMax = text.fontSize;
        }

        void Draw()
        {
            if (body)
            {
                body.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(body.gameObject);
            }
            viewport = list = null;
            dragging = false;
            body = Rect(page,"Meu Perfil",0,425,420,850);
            Label(body,"Meu Perfil",-68,77,242,32,null,TextAlignmentOptions.Left,true);
            Label(body,"ARTIGO 33",125,77,124,16,Mint,TextAlignmentOptions.Right,true);
            if (data == null)
            {
                Label(body,pending ? "Carregando perfil…" : "Não foi possível carregar o perfil.",0,362,390,20);
                if (!pending) Button(body,"Tentar novamente",0,440,230,Hex(0x16796d),Refresh);
                return;
            }
            var nav = Panel(body,"Abas",0,731,406,86,22,Hex(0x101e32));
            for (int i=0; i<Tabs.Length; i++)
            {
                int target = i;
                var button = Panel(nav,Tabs[i],(i-2)*80,43,80,76,16,i==tab ? Hex(0x16695f) : Hex(0x101e32));
                Symbol(button,Icons[i],0,25,30,Hex(0x16695f));
                Fit(Label(button,Tabs[i],0,56,79,14,i==tab ? Color.white : Muted));
                Bind(button,()=> { if (tab!=target) { tab=target; offset=0; Draw(); } });
            }
            switch (tab)
            {
                case 0: Overview(); break;
                case 1: Vitals(); break;
                case 2: Skills(); break;
                case 3: Career(); break;
                case 4: Statistics(); break;
            }
        }

        string PathName => Careers[Array.IndexOf(Paths,data.career)];
        string City => $"{data.citySeconds/3600}h {data.citySeconds/60%60:00}min {data.citySeconds%60:00}s";

        void Row(int index,string title,string value,float start=138,float spacing=42)
        {
            var row = Panel(body,title,0,start+spacing*index,382,spacing-3,10,index%2==0 ? Card : Hex(0x14253b));
            Fit(Label(row,title,-90,(spacing-3)/2,174,17,Muted,TextAlignmentOptions.Left));
            Fit(Label(row,value,87,(spacing-3)/2,180,18,null,TextAlignmentOptions.Right,true));
        }

        static void Bar(Transform parent,float x,float y,float width,float fill,Color tint)
        {
            var track = Panel(parent,"Progresso",x,y,width,8,4,Hex(0x374d64));
            float w = width*Mathf.Clamp01(fill);
            if (w>0) Panel(track,"Valor",(w-width)/2,4,w,8,4,tint);
        }

        void Overview()
        {
            var hero = Panel(body,"Identidade",0,220,382,208,24,Hex(0x195571),Hex(0x17344d));
            Icon(hero,Glyph.Profile,Mint,-133,53,62);
            Fit(Label(hero,data.name,43,53,246,26,null,TextAlignmentOptions.Left,true));
            Label(hero,"Level "+data.level,-110,125,112,20,Mint,TextAlignmentOptions.Left,true);
            Fit(Label(hero,$"{data.currentXp} / {data.xpToNextLevel} XP",57,125,218,18,null,TextAlignmentOptions.Right));
            Bar(hero,0,163,332,(float)data.currentXp/data.xpToNextLevel,Mint);
            Row(0,"Carreira",PathName,372,65);
            Row(1,"Profissão",data.profession,372,65);
            Row(2,"Reputação",data.reputation.ToString(),372,65);
            Row(3,"Respeito",data.respect.ToString(),372,65);
            Row(4,"Tempo de cidade",City,372,65);
        }

        static void Meter(Transform parent,float y,Glyph icon,string title,int value,bool skill=false,bool adverse=false)
        {
            var row = Panel(parent,title,0,y,376,71,18,Card);
            Color tint = skill ? Hex(0x62b2ff) : Color.Lerp(Hex(0xff796f),Mint,(adverse ? 100-value : value)/100f);
            Icon(row,icon,Color.Lerp(Card,tint,.52f),-150,35,46);
            Fit(Label(row,title,-20,24,198,18,null,TextAlignmentOptions.Left,true));
            Label(row,skill ? value+"/100" : value+"%",128,24,80,17,tint,TextAlignmentOptions.Right,true);
            Bar(row,24,51,286,value/100f,tint);
        }

        void Vitals()
        {
            Meter(body,153,Glyph.Cross,"Saúde",data.health);
            Meter(body,233,Glyph.Bolt,"Energia",data.energy);
            Meter(body,313,Glyph.Meal,"Fome",data.hunger,adverse:true);
            Meter(body,393,Glyph.Drop,"Sede",data.thirst,adverse:true);
            Meter(body,473,Glyph.Breath,"Fôlego",data.breath);
            Meter(body,553,Glyph.Pulse,"Estresse",data.stress,adverse:true);
            Meter(body,633,Glyph.Clean,"Higiene",data.hygiene);
        }

        void Skills()
        {
            viewport = Rect(body,"Habilidades urbanas",0,395,400,560);
            viewport.gameObject.AddComponent<RectMask2D>();
            list = Rect(viewport,"Lista",0,400,380,800);
            thumb = Panel(viewport,"Rolagem",193,50,4,100,2,Mint);
            Meter(list,40,Glyph.Car,"Direção",data.driving,true);
            Meter(list,120,Glyph.Plane,"Pilotagem",data.piloting,true);
            Meter(list,200,Glyph.Fitness,"Condicionamento físico",data.fitness,true);
            Meter(list,280,Glyph.Tools,"Mecânica",data.mechanics,true);
            Meter(list,360,Glyph.Chip,"Tecnologia",data.technology,true);
            Meter(list,440,Glyph.Cross,"Medicina",data.medicine,true);
            Meter(list,520,Glyph.Chat,"Negociação",data.negotiation,true);
            Meter(list,600,Glyph.Meal,"Culinária",data.cooking,true);
            Meter(list,680,Glyph.Fish,"Pesca",data.fishing,true);
            Meter(list,760,Glyph.Target,"Pontaria",data.marksmanship,true);
            Scroll();
        }

        void Career()
        {
            Row(0,"Situação atual",PathName);
            Row(1,"Nível de carreira",data.careerLevel.ToString());
            Row(2,"Experiência de carreira",data.careerXp+" XP");
            Label(body,data.career=="UNEMPLOYED" ? "Carreira ainda não definida." : "Carreira ativa: "+PathName,0,270,380,18,Mint);
            PathCard(1,Hex(0xff686d),"Carreira criminal no universo fictício do Artigo33.");
            PathCard(2,Hex(0x61adff),"Carreira de segurança pública e serviço policial.");
            PathCard(3,Hex(0x57de99),"Carreira comercial e empresarial.");
            Label(body,"Sua trajetória será definida pelas suas escolhas",0,627,390,17,Muted);
            Label(body,"e missões realizadas na cidade.",0,650,390,17,Muted);
        }

        void PathCard(int index,Color tint,string description)
        {
            bool active = data.career == Paths[index];
            var card = Panel(body,Paths[index],0,237+102*index,382,92,17,Color.Lerp(Card,tint,active ? .35f : .06f));
            Panel(card,"Faixa",-177,46,5,55,2,tint);
            Label(card,Careers[index].ToUpper(Brazil),-46,28,230,20,tint,TextAlignmentOptions.Left,true);
            if (active) Label(card,"ATIVA",130,28,80,15,null,TextAlignmentOptions.Right,true);
            Fit(Label(card,description,5,61,334,16,null,TextAlignmentOptions.Left));
        }

        static string Money(string cents) => decimal.TryParse(cents,NumberStyles.Integer,CultureInfo.InvariantCulture,out var value)
            ? (value/100m).ToString("C2",Brazil) : "Indisponível";

        void Statistics()
        {
            Row(0,"Level geral",data.level.ToString());
            Row(1,"Experiência total",data.totalXp+" XP");
            Row(2,"Carreira",PathName);
            Row(3,"Nível de carreira",data.careerLevel.ToString());
            Row(4,"Experiência de carreira",data.careerXp+" XP");
            Row(5,"Profissão",data.profession);
            Row(6,"Reputação",data.reputation.ToString());
            Row(7,"Respeito",data.respect.ToString());
            Row(8,"Antecedentes criminais",data.records==0 ? "Nenhum registro" : data.records.ToString());
            Row(9,"Carteira",data.money.ToString("C2",Brazil));
            Row(10,"Saldo bancário",Money(data.bankCents));
            Row(11,"Patrimônio",Money(data.assetCents));
            Row(12,"Tempo de cidade",City);
        }
    }
}
