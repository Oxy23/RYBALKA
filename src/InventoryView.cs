using System;
using System.Linq;

partial class Game {
    void Inventory(){
        DialogFrame("Рюкзак");
        Txt(places[place]+"   /   "+seasons[season],302,94,17,Ice,false,1,351);
        Txt("Вещи   "+Enumerable.Range(0,GearKinds).Sum(s=>Enumerable.Range(0,10).Count(i=>Owns(s,i))).ToString()
            +(Owns(12,0)?" + эхолот":""),789,94,16,Aqua,true,1,227);
        Btn(934,74,187,42,"B   Магазин",()=>PanelMode(3),false,17);
        BagMethodsView();
        BagAssemblyView();
        BagItemsView();
        BagControls();
    }

    void BagMethodsView(){
        Txt("1   СПОСОБ ЛОВЛИ",100,157,15,Ice);
        for(int j=0;j<gear.Length;j++){
            int m=j,y=178+j*30;
            bool available=BagAvailable(m),on=bagMethod==m;
            Tile(96,y,220,27,on?Gold:Over(96,y,220,27)?0x355d72:Ink,255,4);
            Oval(110,y+13,8,8,on?Ink:available?Aqua:0x507088,255,available);
            Txt(gear[m],123,y+13,16,on?Ink:available?Light:0x8ba7b9,false,1,153);
            if(m==method&&!menu)Txt("руки",293,y+13,12,on?Ink:Aqua,true,1,38);
            Hit(96,y,220,27,()=>{if(bagMethod!=m)BagMethod(m);});
        }
        Oval(104,551,8,8,Aqua,255,true);
        Txt("можно взять здесь",116,551,14,Ice);
    }

    void BagAssemblyView(){
        Txt("2   СБОРКА",339,157,15,Ice);
        string name=gear[bagMethod];
        Txt(name,595,157,16,Gold,true,1,218);
        int[] slots=BagSlots(bagMethod);
        for(int j=0;j<slots.Length;j++){
            int s=slots[j],id=bagDraft[s],y=178+46*j;
            bool on=s==bagSlot,present=BagValid(bagMethod,s,id);
            Tile(334,y,372,42,on?0x315e76:Over(334,y,372,42)?0x2d536a:Ink,255,4);
            if(on)Box(335,y+4,4,34,Aqua);
            Txt(BagLabel(s),347,y+19,15,Ice,false,1,111);
            Txt(present?BagName(s,id):s==12?"Не куплен • необязательно":"Выберите предмет",
                466,y+19,16,present?Light:s==12?Ice:Red,false,1,214);
            Txt("›",692,y+18,24,on?Aqua:Ice,true);
            Hit(334,y,372,42,()=>{bagSlot=s;bagNote="";});
        }
        int rod=rodSlot[bagMethod];
        int missing=BagMissing(bagMethod,bagDraft);
        Tile(334,505,372,54,Ink);
        if(missing<0){
            int weak=rod;
            foreach(int s in new[]{6,8})if(Rating(s,bagDraft[s])<Rating(weak,bagDraft[weak]))weak=s;
            Txt("Нагрузка: "+N(Rating(weak,bagDraft[weak]))+" кг",348,521,16,Aqua);
            Txt("Ограничивает: "+BagLabel(weak).ToLowerInvariant(),348,542,14,Ice);
            Txt("Фрикцион до "+N(maxBrake[bagDraft[7]])+" кгс",607,532,14,Ice,true,1,171);
        }else{
            Txt("Сборка не завершена",519,521,16,Red,true);
            Txt("Нужно: "+BagLabel(missing).ToLowerInvariant(),519,542,14,Ice,true);
        }
    }

    void BagItemsView(){
        int slot=bagSlot;
        int[] ids=slot==BagFood?BagFoods(bagMethod).Select(FoodId).ToArray():
            Enumerable.Range(0,slot==12?1:10).Where(i=>Owns(slot,i)).ToArray();
        Txt("3   ИЗ РЮКЗАКА",728,157,15,Ice);
        Txt((slot==BagFood?BagLabel(slot):category[slot])+"   /   "+ids.Length,1058,157,16,Aqua,true,1,233);
        for(int j=0;j<ids.Length;j++){
            int id=ids[j],y=178+j*32;
            bool chosen=bagDraft[slot]==id;
            Tile(724,y,458,29,chosen?0x285e63:Over(724,y,458,29)?0x2d536a:j%2==0?Ink:0x193b51,255,4);
            Box(727,y+4,4,21,chosen?Aqua:slot==BagFood?Ice:tierColor[id]);
            Txt(BagName(slot,id),739,y+14,16,chosen?Light:Ice,false,1,181);
            Txt(slot==BagFood?"В запасе":Stat(slot,id),926,y+14,15,Ice,false,0,168);
            if(chosen)Txt(slot==12?"Есть":"Выбрано",1135,y+14,14,Aqua,true,1,84);
            Hit(724,y,458,29,()=>BagPick(slot,id));
        }
        if(ids.Length<=6){
            int centerY=419;
            if(slot!=BagFood&&ids.Length>0){
                int previousTab=tab,previousItem=item;
                try{
                    tab=slot;item=bagDraft[slot]>=0?bagDraft[slot]:ids[0];
                    GearPicture(950,centerY);
                }finally{tab=previousTab;item=previousItem;}
            }else if(slot==12){
                Txt("Эхолота пока нет в рюкзаке",952,316,19,Light,true);
                Txt("Для ловли он не обязателен.",952,350,16,Ice,true);
            }else{
                Txt("Наживки и приманки из стартового запаса.",952,centerY,16,Ice,true,1,417);
            }
        }
        if(slot==12){
            Txt("Эхолот работает в лунке автоматически",952,490,15,Ice,true);
        }
        if(slot!=12&&!BagLocked&&bagDraft[slot]>=0)
            Btn(725,511,164,43,"Снять",()=>BagRemove(slot),false,17);
        if(slot!=BagFood)
            Btn(900,511,281,43,"Магазин: "+category[slot],()=>{PanelMode(3);ShopSelect(slot);},false,16);
        else Txt("Наживки не расходуются",1035,532,15,Ice,true,1,266);
    }

    void BagControls(){
        Tile(96,572,1086,74,Ink);
        Txt("ЗАКРЕПИТЬ СБОРКУ   /   НА ВОДЕ: 1–3",109,588,13,Ice);
        for(int j=0;j<3;j++){
            int i=j,x=108+149*j;
            string label=(i+1)+"   "+(quickKits[i]==null?"пусто":gear[quickMethod[i]]);
            Btn(x,601,142,34,label,()=>BagPin(i),false,15);
        }
        string why=BagReason(false);
        string message=why!=""?why:bagNote!=""?bagNote:"Выберите предмет, затем возьмите снасть";
        Txt(message,728,597,15,why!=""?Gold:Aqua,true,1,324);
        Txt("Esc   Закрыть без замены",728,622,14,Ice,true,1,324);
        string action=menu?"Взять на выезд":"Взять в руки";
        if(why=="")Btn(904,584,267,49,action+"   [Enter]",()=>BagTake(),true,18);
        else{Tile(904,584,267,49,Blue);Txt(action,1037,608,18,0x93afc1,true);}
    }
}
