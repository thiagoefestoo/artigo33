using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using static Artigo33.Tests.InventoryEquipment.PhoneWidgets;
using static Artigo33.BankApiClient;

namespace Artigo33.Tests.InventoryEquipment
{
    internal sealed class PhoneBankApp
    {
        static readonly Color Blue=Hex(0x0758f9), Ink=Hex(0x10264a), Gray=Hex(0x526785),
            Card=Hex(0xf1f5fb), Pale=Hex(0xe4eeff), White=Color.white;
        readonly BankApiClient api;
        Transform page;
        Account account;
        Recipient recipient;
        Action back;
        int generation;
        bool hidden, sending;
        string query="", digits="", screen;
        TextMeshProUGUI field, balance, hint;
        RectTransform[] dots;
        Keyboard keyboard;
        int caret, anchor;
        string Value => screen=="Pix" ? query : digits;
        int Left => Math.Min(anchor,caret);
        int Right => Math.Max(anchor,caret);
        readonly Stack<string> pages=new();
        string cursor;
        internal PhoneBankApp(BankApiClient apiClient) { api=apiClient; }

        internal static void Logo(Transform root,float x,float y,float size)
        {
            var tile=Panel(root,"BB",x,y,size,size,size*.28f,Hex(0x277aff),Hex(0x003beb));
            var logo=Label(tile,"BB",-size*.02f,size*.49f,size,size*.52f,White,TextAlignmentOptions.Center,true);
            logo.characterSpacing=-5;
            logo.fontStyle|=FontStyles.Italic;
            Panel(tile,"Accent",size*.17f,size*.78f,size*.25f,size*.046f,2,Hex(0x76e5ff));
        }

        internal void Build(Transform root)
        {
            page=root;
            if(api) api.Updated+=Refresh;
            Load();
        }
        internal void Close()
        {
            if(api) api.Updated-=Refresh;
            Unfocus();
            generation++;
            page=null;
            account=null;
            recipient=null;
            digits=query="";
            back=null;
            pages.Clear();
            dots=null;
        }
        internal bool Back()
        {
            if(sending) return true;
            if(back==null) return false;
            back();
            return true;
        }
        void Unfocus()
        {
            if(field) GameplayInput.EndEditing(field.gameObject);
            if(keyboard!=null) keyboard.onTextInput-=Type;
            keyboard=null;
        }

        TextMeshProUGUI Text(string s,float y,float size=20,Color? color=null,bool bold=false,
            float x=0,float width=352,TextAlignmentOptions align=TextAlignmentOptions.Left)
            => Label(page,s,x,y,width,size,color??Ink,align,bold);
        void Center(string s,float y,float size=20,Color? color=null,bool bold=false)
            => Text(s,y,size,color,bold,0,378,TextAlignmentOptions.Center);
        RectTransform Box(string name,float y,float h,Color? color=null,float w=372,float x=0)
            => Panel(page,name,x,y,w,h,22,color??Card);
        void Btn(string title,float y,Action action,float w=352,float x=0,bool secondary=false)
        {
            var rect=Box(title,y,58,secondary?Pale:Blue,w,x);
            Label(rect,title,0,29,w-10,20,secondary?Blue:White,TextAlignmentOptions.Center,true);
            Bind(rect,action);
        }
        void Start(string title,Action onBack)
        {
            generation++;
            Unfocus();
            back=onBack;
            screen=title;
            dots=null;
            caret=anchor=0;
            balance=field=hint=null;
            foreach(Transform child in page)
            {
                child.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(child.gameObject);
            }
            Panel(page,"BB base",0,425,420,850,0,Blue,Hex(0x063bc6));
            Panel(page,"BB content",0,413,420,738,28,White);
            Logo(page,-150,99,54);
            Text("Bostil Bank",98,23,Blue,true,33,250);
            if(title!="") Text(title,174,31,Ink,true);
        }
        bool Live(int ticket) => page && ticket==generation;
        void Failure(string message,Action retry,Action goBack)
        {
            Start("",goBack);
            Center("Não foi possível concluir",300,26,Ink,true);
            Center(message,364,17,Gray);
            Btn("Tentar novamente",477,retry);
        }
        async void Run(Func<Task> work,Action retry,Action goBack)
        {
            int ticket=generation;
            try { await work(); }
            catch(Exception ex)
            {
                if(!Live(ticket)) return;
                string error=ex is ApiException e && e.Status>0 && e.Status<500 ? e.Message : "Confira a conexão e tente de novo.";
                Failure(error,retry,goBack);
            }
        }
        void Loading(string message,Action goBack)
        {
            Start("",goBack);
            Logo(page,0,301,108);
            Center("Bostil Bank",408,34,Blue,true);
            Center(message,474,21,Gray);
            dots=new RectTransform[3];
            for(int i=0;i<3;i++) dots[i]=Panel(page,"Loading",(i-1)*25,547,13,13,7,Blue);
        }
        void Load()
        {
            Loading("Acessando sua conta...",null);
            int ticket=generation;
            Run(async ()=>{
                if(!api || !api.Current) throw new ApiException(401,"Entre no mundo para acessar o BB.");
                var fetch=api.Load();
                await Task.WhenAll(fetch,Task.Delay(800));
                if(!Live(ticket)) return;
                account=await fetch;
                if(string.IsNullOrEmpty(account?.pixKey)||string.IsNullOrEmpty(account.balance)) throw new InvalidOperationException();
                Home();
            },Load,null);
        }
        void Refresh(Account updated)
        {
            if(!page || account==null || account.pixKey!=updated.pixKey) return;
            bool changed=account.balance!=updated.balance;
            account=updated;
            if(balance) balance.text=hidden?"R$ ••••••":Money(account.balance);
            if(changed && screen=="Extrato" && cursor==null) History();
        }
        void Home()
        {
            Start("",null);
            Text("Olá, "+account.name,183,28,Ink,true);
            Box("Conta",322,191);
            Text("Saldo disponível",264,19,Gray,false,-38,225);
            balance=Text(hidden?"R$ ••••••":Money(account.balance),327,39,Ink,true,0,302);
            balance.enableAutoSizing=true; balance.fontSizeMin=18; balance.fontSizeMax=39;
            var eye=Rect(page,"Mostrar ou ocultar saldo",145,265,58,56);
            Symbol(eye,Glyph.Eye,0,28,33,Blue);
            Bind(eye,()=>{hidden=!hidden;Refresh(account);});
            Text("Conta digital  •  BB",381,16,Blue,true,0,302);
            void Tile(float x,string title,Glyph glyph,Action action)
            {
                var tile=Box(title,519,143,Card,178,x);
                Panel(tile,"Selo",0,49,62,62,22,White);
                Symbol(tile,glyph,0,49,37,Blue);
                Label(tile,title,0,108,160,21,Ink,TextAlignmentOptions.Center,true);
                Bind(tile,action);
            }
            Tile(-97,"Pix",Glyph.Pix,()=>{query="";Search();});
            Tile(97,"Extrato",Glyph.Statement,()=>{ResetPages();History();});
            Box("Minha chave",682,128,Pale);
            Text("Minha chave Pix",655,18,Blue,true,0,306);
            Key(account.pixKey,704);
            var copy=Text("Copiar",655,16,Blue,true,132,76);
            Bind(Rect(page,"Copiar chave",135,655,85,45),()=>{GUIUtility.systemCopyBuffer=account.pixKey;copy.text="Copiada";});
        }
        void Key(string key,float y)
        {
            var label=Text(key,y,16,Ink,false,0,324,TextAlignmentOptions.Center);
            label.enableAutoSizing=true; label.fontSizeMin=11; label.fontSizeMax=16;
        }
        void ResetPages(){ pages.Clear(); cursor=null; }
        void Pager(string next,Action load)
        {
            if(pages.Count>0) Btn("Anterior",728,()=>{cursor=pages.Pop();load();},155,-94,true);
            if(!string.IsNullOrEmpty(next)) Btn("Próxima",728,()=>{pages.Push(cursor);cursor=next;load();},155,94);
        }
        void Search()
        {
            Start("Pix",Home);
            Text("Para quem você quer enviar?",230,21,Ink,true);
            Bind(Box("Pesquisa",300,70),Focus);
            field=Text("",300,19,Blue,false,0,316);
            UpdateField();
            Btn("Pesquisar",386,()=>{ResetPages();Results();});
            Center("Digite o nome ou a chave Pix.",474,18,Gray);
            Btn("Colar chave",548,()=>{anchor=0;caret=query.Length;ReplaceSelection(GUIUtility.systemCopyBuffer.Trim());},182,0,true);
            Focus();
        }
        void Results()
        {
            if(string.IsNullOrWhiteSpace(query)) return;
            Start("Destinatário",Search);
            Text("Buscando…",237,18,Gray);
            int ticket=generation;
            Run(async ()=>{
                var data=await api.Search(query.Trim(),cursor);
                if(!Live(ticket)) return;
                Start("Destinatário",Search);
                Text("Resultados para “"+query.Trim()+"”",228,18,Gray);
                if(data.items.Length==0) Center("Nenhum personagem encontrado.",391,19,Gray);
                int i=0;
                foreach(var r in data.items)
                {
                    float y=310+102*i++;
                    Bind(Box(r.name,y,90),()=>{recipient=r;digits="";Amount();});
                    Text(r.name,y-15,20,Blue,true,0,320);
                    Key(r.pixKey,y+17);
                }
                Pager(data.next,Results);
            },Results,Search);
        }
        void Focus()
        {
            Unfocus();
            GameplayInput.BeginEditing(field.gameObject);
            keyboard=Keyboard.current;
            if(keyboard!=null) keyboard.onTextInput+=Type;
            caret=anchor=Value.Length;
            UpdateField();
        }
        void Type(char c)
        {
            if(!field || !field.gameObject.activeInHierarchy || char.IsControl(c)) return;
            if(keyboard.ctrlKey.isPressed && !keyboard.rightAltKey.isPressed) return;
            ReplaceSelection(c.ToString());
        }
        void ReplaceSelection(string insert)
        {
            int next=Left+insert.Length;
            string value=Value.Remove(Left,Right-Left).Insert(Left,insert);
            if(screen=="Pix")
            {
                if(value.Length>36 || Array.Exists(value.ToCharArray(),char.IsControl)) return;
                query=value;
            }
            else
            {
                if(Array.Exists(value.ToCharArray(),c=>c<'0'||c>'9')) return;
                if(value.Length>0 && !long.TryParse(value,out _)) return;
                digits=value.TrimStart('0');
                next-=value.Length-digits.Length;
            }
            caret=anchor=Math.Max(0,next);
            UpdateField();
        }
        void UpdateField()
        {
            if(!field) return;
            string display=screen=="Pix" ? (query.Length==0?"Nome ou chave Pix":query)
                : Money(digits.Length==0?"0":digits);
            field.richText=Left!=Right && !display.Contains("<");
            if(field.richText)
            {
                int Offset(int index)
                {
                    if(screen=="Pix") return index;
                    int remaining=digits.Length-index;
                    if(remaining==0) return display.Length;
                    for(int i=display.Length-1;i>=0;i--)
                        if(char.IsDigit(display[i]) && --remaining==0) return i;
                    return 0;
                }
                display=display.Insert(Offset(Right),"</mark>").Insert(Offset(Left),"<mark=#4488FF55>");
            }
            field.text=display;
            if(hint) hint.text="";
        }
        void Erase()
        {
            if(anchor==caret && caret>0) anchor--;
            ReplaceSelection("");
        }
        void MoveCaret(int index)
        {
            caret=Math.Clamp(index,0,Value.Length);
            if(!keyboard.shiftKey.isPressed) anchor=caret;
            UpdateField();
        }
        internal void Tick()
        {
            if(dots!=null) for(int i=0;i<3;i++)
                dots[i].localScale=Vector3.one*(1+.35f*Mathf.Sin(Time.unscaledTime*7-i*1.3f));
            if(keyboard==null || !field || !field.gameObject.activeInHierarchy) return;
            if(keyboard.ctrlKey.isPressed)
            {
                if(keyboard.aKey.wasPressedThisFrame) { anchor=0;caret=Value.Length;UpdateField(); }
                if(keyboard.vKey.wasPressedThisFrame) ReplaceSelection(GUIUtility.systemCopyBuffer.Trim());
                if(Left!=Right && (keyboard.cKey.wasPressedThisFrame || keyboard.xKey.wasPressedThisFrame))
                {
                    GUIUtility.systemCopyBuffer=Value.Substring(Left,Right-Left);
                    if(keyboard.xKey.wasPressedThisFrame) ReplaceSelection("");
                }
            }
            if(keyboard.leftArrowKey.wasPressedThisFrame) MoveCaret(caret-1);
            if(keyboard.rightArrowKey.wasPressedThisFrame) MoveCaret(caret+1);
            if(keyboard.homeKey.wasPressedThisFrame) MoveCaret(0);
            if(keyboard.endKey.wasPressedThisFrame) MoveCaret(Value.Length);
            if(keyboard.deleteKey.wasPressedThisFrame)
            {
                if(anchor==caret && caret<Value.Length) anchor++;
                ReplaceSelection("");
            }
            if(keyboard.backspaceKey.wasPressedThisFrame) Erase();
            if(keyboard.enterKey.wasPressedThisFrame)
            {
                if(screen=="Pix"){ResetPages();Results();}
                else if(screen=="Valor") Confirm();
            }
        }
        void Amount()
        {
            Start("Valor",Results);
            Text("Para "+recipient.name,226,20,Gray);
            Bind(Box("Valor do Pix",303,91,Pale),Focus);
            field=Text("",303,36,Blue,true,0,316,TextAlignmentOptions.Center);
            field.enableAutoSizing=true;field.fontSizeMin=16;field.fontSizeMax=36;
            hint=Text("",371,16,Hex(0xbd2645),false,0,362,TextAlignmentOptions.Center);
            UpdateField();
            for(int i=0;i<12;i++)
            {
                string s=i==9?"Limpar":i==10?"0":i==11?"Apagar":(i+1).ToString();
                float x=(i%3-1)*122,y=423+i/3*67;
                var k=Box(s,y,57,Card,112,x);
                Label(k,s,0,28,108,s.Length==1?25:17,Blue,TextAlignmentOptions.Center,true);
                Bind(k,()=>{if(s=="Limpar"){digits="";anchor=caret=0;UpdateField();}else if(s=="Apagar")Erase();else ReplaceSelection(s);});
            }
            Btn("Continuar",712,Confirm);
            Focus();
        }
        void Confirm()
        {
            if(digits.Length==0){hint.text="O mínimo é R$ 0,01.";return;}
            if(long.Parse(digits)>long.Parse(account.balance)){hint.text="Saldo bancário insuficiente.";return;}
            Start("Confirmar Pix",Amount);
            Center("Você vai enviar",258,19,Gray);
            Center(Money(digits),313,33,Blue,true);
            Box("Destino",446,135);
            Text("Para",409,16,Gray,false,0,320);
            Text(recipient.name,447,22,Ink,true,0,320);
            Key(recipient.pixKey,486);
            Center("Pix gratuito • sem taxas",561,18,Gray);
            Btn("Confirmar envio",639,Send);
            Btn("Cancelar",714,Home,352,0,true);
        }
        void Send()
        {
            if(sending) return;
            sending=true;
            Loading("Enviando Pix...",null);
            int ticket=generation;
            Run(async ()=>{
                try
                {
                    var t=await api.SendPix(account.pixKey,recipient.pixKey,digits);
                    if(Live(ticket)) Receipt(t,true);
                }
                finally { sending=false; }
            },Send,Amount);
        }
        static string Date(Transfer t) => DateTimeOffset.Parse(t.createdAt,CultureInfo.InvariantCulture)
            .ToLocalTime().ToString("dd/MM/yyyy • HH:mm:ss",CultureInfo.InvariantCulture);
        void Receipt(Transfer t,bool fresh)
        {
            bool sent=t.senderKey==account.pixKey;
            Action done=fresh?(Action)Load:History;
            Start("Comprovante",done);
            Center(sent?"Pix enviado":"Pix recebido",245,23,Blue,true);
            Center(Money(t.cents),298,32,Ink,true);
            Box("Detalhes",471,266);
            Text("De: "+t.senderName,376,19,Ink,true,0,322);
            Key(t.senderKey,410);
            Text("Para: "+t.recipientName,462,19,Ink,true,0,322);
            Key(t.recipientKey,496);
            Center(Date(t),557,17,Gray);
            Center("ID da transação",636,16,Gray);
            Key(t.id,668);
            Btn("Concluir",733,done);
        }
        void History()
        {
            Start("Extrato",Home);
            int ticket=generation;
            Run(async ()=>{
                var data=await api.History(cursor);
                if(!Live(ticket)) return;
                if(data.items.Length==0) Center("Nenhuma movimentação.",381,20,Gray);
                int i=0;
                foreach(var t in data.items)
                {
                    bool sent=t.senderKey==account.pixKey;
                    float y=268+116*i++;
                    Bind(Box(t.id,y,106),()=>Receipt(t,false));
                    Text(sent?t.recipientName:t.senderName,y-27,18,Ink,true,-71,182);
                    var value=Text((sent?"- ":"+ ")+Money(t.cents),y-27,18,sent?Ink:Blue,true,92,149,TextAlignmentOptions.Right);
                    value.enableAutoSizing=true;value.fontSizeMin=11;value.fontSizeMax=18;
                    Text((sent?"Enviado":"Recebido")+" • "+Date(t),y,15,Gray,false,0,324);
                    Key(t.id,y+28);
                }
                Pager(data.next,History);
            },History,Home);
        }
    }
}
