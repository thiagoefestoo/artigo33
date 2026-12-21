using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static Artigo33.Tests.InventoryEquipment.PhoneWidgets;

namespace Artigo33.Tests.InventoryEquipment
{
    internal sealed class PhoneInventoryApp
    {
        enum Section { Available, Equipped, Stored, Equipment }
        static readonly string[] Titles={"Dispon\u00edveis","Equipados","Guardados","Equip."};
        readonly InventoryController inventory;
        readonly EquipmentController equipment;
        readonly List<InventoryEntry> entries=new();
        readonly Stack<Section> history=new();
        Section section;
        Transform page;
        RectTransform content;
        int first;
        string notice;
        ItemDefinition noticeItem;

        internal PhoneInventoryApp(InventoryController inventory,EquipmentController equipment)
        {
            this.inventory=inventory;
            this.equipment=equipment;
            if (inventory.Online) inventory.Online.Changed += Reconcile;
        }

        void Reconcile()
        {
            if (page && page.gameObject.activeInHierarchy) Refresh();
        }

        async System.Threading.Tasks.Task Change(string action,ItemDefinition item,Section next)
        {
            var before=section;
            var current=page;
            bool accepted=await inventory.Online.Change(action,item);
            if (!current || current!=page || !current.gameObject.activeInHierarchy || section!=before) return;
            noticeItem=item;
            notice=accepted ? ActionMessage(action,item) : "O servidor não confirmou a alteração.";
            if(accepted && section!=next) Select(next); else Refresh();
        }

        internal void Build(Transform parent)
        {
            page=parent;
            Icon(page,Glyph.Bag,Hex(0x6854fd),-155,108,64);
            Label(page,"Inventário",34,107,288,38,null,TextAlignmentOptions.Left,true);
            history.Clear();
            section=Section.Available;
            first=0;
            Refresh();
        }

        internal bool Back()
        {
            if(history.Count==0) return false;
            section=history.Pop();
            first=0;
            Refresh();
            return true;
        }

        void Select(Section next)
        {
            if(section==next) return;
            history.Push(section);
            section=next;
            first=0;
            Refresh();
        }

        void Refresh()
        {
            if(content)
            {
                content.gameObject.SetActive(false);
                Object.Destroy(content.gameObject);
            }
            content=Rect(page,"Conteúdo",0,425,420,850);
            var tabs=Panel(content,"Abas",0,197,394,62,23,Hex(0x0b1029,.82f));
            for(int i=0;i<Titles.Length;i++)
            {
                var tab=(Section)i;
                const float tabWidth=98;
                var tile=Panel(tabs,(string)Titles[i],(i-1.5f)*tabWidth,31,tabWidth,52,16,tab==section?Hex(0x6956ed):Color.clear);
                Label(tile,Titles[i],0,26,tabWidth-4,16,tab==section?Color.white:Hex(0xc0c7e5));
                Bind(tile,()=>Select(tab));
            }
            if(!string.IsNullOrWhiteSpace(notice))
            {
                var toast=Panel(content,"Resultado da operação",0,278,372,48,15,Hex(0x303655));
                if(noticeItem) ItemIcon(toast,noticeItem,-157,24,34);
                Label(toast,notice,noticeItem?-20:0,24,noticeItem?300:340,16,
                    notice.StartsWith("O servidor",System.StringComparison.Ordinal)?Hex(0xff9b91):Hex(0x91dfaa),
                    TextAlignmentOptions.Left,true);
            }
            inventory.GetEntries(entries);
            if(section==Section.Equipment)
            {
                EquipmentSlot(content);
                return;
            }
            entries.RemoveAll(e=>(e.Equipped?Section.Equipped:e.Stored?Section.Stored:Section.Available)!=section);
            const int capacity=3;
            if(first>=entries.Count) first=0;
            Label(content,entries.Count==1?"1 ITEM":entries.Count+" ITENS",0,269,366,16,Hex(0xb0b6d4),TextAlignmentOptions.Left,true);
            for(int i=first;i<Mathf.Min(first+capacity,entries.Count);i++)
                Card(entries[i],368+(i-first)*146);
            if(entries.Count==0) Label(content,"Nenhum item",0,419,390,23,Hex(0xc3c9df));
            if(first>0) Button(content,"Anterior",-93,759,175,Hex(0x323956),()=>{first-=capacity;Refresh();});
            if(first+capacity<entries.Count)
                Button(content,"Próxima",93,759,175,Hex(0x323956),()=>{first+=capacity;Refresh();});
        }

        void Card(InventoryEntry entry,float y)
        {
            var selected=entry.Item;
            var card=Panel(content,selected.DisplayName,0,y,380,140,23,Hex(0x303655),Hex(0x242a45));
            ItemIcon(card,selected,-148,39,52);
            Label(card,selected.DisplayName,-63,27,225,23,null,TextAlignmentOptions.Left,true);
            Label(card,selected.Description,-63,55,225,17,Hex(0xc3c9df),TextAlignmentOptions.Left);
            Label(card,(selected.Kind==Category.Weapon?"Arma":"Item")+"  •  Quantidade "+entry.Owned,
                -63,79,225,15,Hex(0xb0b6d4),TextAlignmentOptions.Left);
            bool canEquip=entry.Equipped || (!entry.Stored && selected.Kind==Category.Weapon);
            if(canEquip)
                Button(card,entry.Equipped?"Desequipar":"Equipar",entry.Equipped?0:-89,110,
                    entry.Equipped?346:168,Hex(0x6956ed),()=>
                    {
                        if(inventory.Online)
                        {
                            _ = entry.Equipped ? Change("unequip",selected,Section.Available)
                                : Change("equip",selected,Section.Equipped);
                        }
                        else if(equipment.Equipped==selected)
                        {
                            if(equipment.Unequip()) { SetNotice(selected,"Equipamento desequipado."); Select(Section.Available); }
                        }
                        else if(equipment.Equip(selected)) { SetNotice(selected,"Item equipado."); Select(Section.Equipped); }
                    });
            if(!entry.Equipped)
                Button(card,entry.Stored?"Retirar":"Guardar",canEquip?89:0,110,canEquip?168:346,
                    Hex(0x444d74),()=>
                    {
                        if(inventory.Online)
                            _ = entry.Stored ? Change("retrieve",selected,Section.Available)
                                : Change("store",selected,Section.Stored);
                        else if(inventory.SetStored(selected,!entry.Stored))
                        {
                            SetNotice(selected,entry.Stored?"Item retirado.":"Item guardado.");
                            Select(entry.Stored?Section.Available:Section.Stored);
                        }
                    });
        }

        void EquipmentSlot(Transform root)
        {
            var slot=equipment ? equipment.Equipped : null;
            var card=Panel(root,"Slot arma",0,424,370,212,25,Hex(0x303655),Hex(0x242a45));
            Label(card,"MÃO DIREITA  •  ARMA",0,30,330,17,Hex(0xb0b6d4),TextAlignmentOptions.Left,true);
            if(slot)
            {
                ItemIcon(card,slot,-132,94,72);
                Label(card,slot.DisplayName,-22,70,185,22,null,TextAlignmentOptions.Left,true);
                Label(card,slot.Description,-22,101,185,17,Hex(0xc3c9df),TextAlignmentOptions.Left);
                Label(card,"Equipamento ativo",-22,129,185,16,Hex(0x85d6a5),TextAlignmentOptions.Left);
                Button(card,"Desequipar",0,177,326,Hex(0x6956ed),()=>
                {
                    if(inventory.Online) _=Change("unequip",slot,Section.Equipment);
                    else if(equipment.Unequip()) Refresh();
                });
                return;
            }

            var candidate=entries.Find(e=>!e.Stored && e.Available>0 && e.Item &&
                e.Item.Kind==Category.Weapon && e.Item.Prefab);
            if(candidate.Item)
            {
                ItemIcon(card,candidate.Item,-132,94,72);
                Label(card,candidate.Item.DisplayName,-22,70,185,22,null,TextAlignmentOptions.Left,true);
                Label(card,candidate.Item.Description,-22,101,185,17,Hex(0xc3c9df),TextAlignmentOptions.Left);
                Button(card,"Equipar",0,177,326,Hex(0x6956ed),()=>
                {
                    if(inventory.Online) _=Change("equip",candidate.Item,Section.Equipment);
                    else if(equipment.Equip(candidate.Item)) Refresh();
                });
            }
            else Label(card,"Nenhuma arma disponível para equipar",0,112,320,18,Hex(0xc3c9df));
            Label(root,"Slots apresentados conforme os tipos de item implementados.",0,620,370,16,
                Hex(0xb0b6d4),TextAlignmentOptions.Center);
        }

        static void ItemIcon(Transform parent,ItemDefinition item,float x,float y,float size)
        {
            var tile=Panel(parent,"Ícone do item",x,y,size,size,14,Hex(0x444d74));
            var image=Rect(tile,"Imagem individual",0,size*.5f,size*.72f,size*.72f).gameObject.AddComponent<Image>();
            image.sprite=item ? item.Icon : null;
            image.preserveAspect=true;
            image.color=Color.white;
            image.raycastTarget=false;
            if(!image.sprite) Symbol(tile,Glyph.Bag,0,size*.5f,size*.48f,Hex(0xc0c7e5));
        }
        void SetNotice(ItemDefinition item,string text)
        {
            noticeItem=item;
            notice=text;
        }

        static string ActionMessage(string action,ItemDefinition item)
        {
            string name=item ? item.DisplayName : "item";
            return action switch
            {
                "equip" => name+" equipado.",
                "unequip" => name+" desequipado.",
                "store" => name+" guardado.",
                "retrieve" => name+" retirado.",
                _ => name+" atualizado."
            };
        }
}
}
