using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static Artigo33.Tests.InventoryEquipment.PhoneWidgets;

namespace Artigo33.Tests.InventoryEquipment
{
    internal sealed class PhoneInventoryApp
    {
        enum Section { Available, Equipped, Stored }
        static readonly string[] Titles={"Disponíveis","Equipados","Guardados"};
        readonly InventoryController inventory;
        readonly EquipmentController equipment;
        readonly List<InventoryEntry> entries=new();
        readonly Stack<Section> history=new();
        Section section;
        Transform page;
        RectTransform content;
        int first;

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
            if (await inventory.Online.Change(action,item) && current && current==page &&
                current.gameObject.activeInHierarchy && section==before) Select(next);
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
                var tile=Panel(tabs,Titles[i],(i-1)*128,31,128,52,18,tab==section?Hex(0x6956ed):Color.clear);
                Label(tile,Titles[i],0,26,126,19,tab==section?Color.white:Hex(0xc0c7e5));
                Bind(tile,()=>Select(tab));
            }
            inventory.GetEntries(entries);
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
            var card=Panel(content,selected.DisplayName,0,y,380,134,23,Hex(0x303655),Hex(0x242a45));
            Label(card,selected.DisplayName,-28,36,286,23,null,TextAlignmentOptions.Left,true);
            Panel(card,"Quantidade",145,36,57,34,12,Hex(0x484f77));
            Label(card,"×"+entry.Owned,145,36,54,18);
            bool canEquip=entry.Equipped || (!entry.Stored && selected.Kind==Category.Weapon);
            if(canEquip)
                Button(card,entry.Equipped?"Devolver":"Equipar",entry.Equipped?0:-89,92,
                    entry.Equipped?346:168,Hex(0x6956ed),()=>
                    {
                        if(inventory.Online)
                        {
                            _ = entry.Equipped ? Change("unequip",selected,Section.Available)
                                : Change("equip",selected,Section.Equipped);
                        }
                        else if(equipment.Equipped==selected)
                        {
                            if(equipment.Unequip()) Select(Section.Available);
                        }
                        else if(equipment.Equip(selected)) Select(Section.Equipped);
                    });
            if(!entry.Equipped)
                Button(card,entry.Stored?"Retirar":"Guardar",canEquip?89:0,92,canEquip?168:346,
                    Hex(0x444d74),()=>
                    {
                        if(inventory.Online)
                            _ = entry.Stored ? Change("retrieve",selected,Section.Available)
                                : Change("store",selected,Section.Stored);
                        else if(inventory.SetStored(selected,!entry.Stored))
                            Select(entry.Stored?Section.Available:Section.Stored);
                    });
        }
    }
}
