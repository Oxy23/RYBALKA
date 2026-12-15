using System;
using System.Text;

partial class Game {
    // IDs 0–77 and their option symbols are permanent; saved rigs and
    // legacy fish diet IDs must retain their original meaning.
    const int BaitLegacyCount=12,BaitSavedSymbolCount=78,BaitExtendedSymbolStart=0xe000,BaitExtendedSymbolEnd=0xf8ff;
    const string BaitAlphabet="0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz!#$%&()*+,-./@^_~";
    const int BaitFloat=1<<0,BaitFeeder=1<<1,BaitSpin=1<<2,BaitJig=1<<3,BaitFly=1<<4,
        BaitLiveRig=1<<5,BaitMorm=1<<6,BaitTipUp=1<<8,BaitMarineBottom=1<<10;
    const int BaitBank=BaitFloat|BaitFeeder|BaitMarineBottom,BaitSoftMethods=BaitSpin|BaitJig;
    sealed class BaitSpec {
        public readonly string Name,Kind;
        public readonly int Base,Land,Sea,Portions,PackPrice;
        public readonly double Grams;
        public readonly bool Artificial;
        public BaitSpec(string name,string kind,int baseId,double grams,bool artificial,int land=0,int sea=0,int portions=0,int packPrice=0){
            Name=name;Kind=kind;Base=baseId;Grams=grams;Artificial=artificial;Land=land;Sea=sea;
            Portions=portions;PackPrice=packPrice;
        }
    }

    static readonly BaitSpec[] savedBaitCatalog={
        new BaitSpec("Червь","Черви",0,.45,false),
        new BaitSpec("Кукуруза","Растительные",1,.32,false),
        new BaitSpec("Опарыш","Личинки",2,.08,false),
        new BaitSpec("Тесто","Растительные",3,.55,false),
        new BaitSpec("Мушка","Мушки",4,.07,true),
        new BaitSpec("Живец","Живцы",5,15,false),
        new BaitSpec("Виброхвост","Силикон",6,7,true),
        new BaitSpec("Блесна","Блёсны",7,8,true),
        new BaitSpec("Балансир","Балансиры",8,14,true),
        new BaitSpec("Мотыль","Личинки",9,.03,false),
        new BaitSpec("Креветка","Морские наживки",10,2.4,false),
        new BaitSpec("Пилькер","Пилькеры",11,120,true),

        // Natural baits are hook portions, not pack weights.
        new BaitSpec("Навозный червь","Черви",0,.24,false,BaitBank|BaitMorm),
        new BaitSpec("Дождевой червь","Черви",0,.71,false,BaitBank),
        new BaitSpec("Выползок","Черви",0,2.4,false,BaitBank),
        new BaitSpec("Червь-подлистник","Черви",0,.39,false,BaitBank),
        new BaitSpec("Дендробена","Черви",0,1.15,false,BaitBank),
        new BaitSpec("Красный опарыш","Личинки",2,.09,false,BaitBank|BaitMorm),
        new BaitSpec("Белый опарыш","Личинки",2,.12,false,BaitBank|BaitMorm),
        new BaitSpec("Крупный мотыль","Личинки",9,.046,false,BaitBank|BaitMorm),
        new BaitSpec("Пучок мотыля","Личинки",9,.16,false,BaitBank|BaitMorm),
        new BaitSpec("Личинка ручейника","Личинки",2,.14,false,BaitBank|BaitMorm),
        new BaitSpec("Личинка восковой моли","Личинки",2,.19,false,BaitBank|BaitMorm),
        new BaitSpec("Луговой кузнечик","Насекомые",4,.37,false,BaitFloat|BaitFly),
        new BaitSpec("Майский жук","Насекомые",4,.82,false,BaitFloat|BaitFly),
        new BaitSpec("Речная стрекоза","Насекомые",4,.28,false,BaitFloat|BaitFly),
        new BaitSpec("Подёнка","Насекомые",4,.06,false,BaitFloat|BaitFly),
        new BaitSpec("Пареная перловка","Растительные",1,.095,false,BaitBank),
        new BaitSpec("Запаренный горох","Растительные",1,.48,false,BaitBank),
        new BaitSpec("Хлебный мякиш","Растительные",3,.30,false,BaitBank),
        new BaitSpec("Манная болтушка","Растительные",3,.17,false,BaitBank),
        new BaitSpec("Малёк плотвы","Живцы",5,7.8,false,BaitLiveRig|BaitTipUp),
        new BaitSpec("Полоска кальмара","Морские наживки",10,2.7,false,0,BaitFloat|BaitMarineBottom),
        new BaitSpec("Кусочек сельди","Морские наживки",10,6.6,false,0,BaitMarineBottom),

        new BaitSpec("Серебряная оса","Вертушки",7,2.4,true,BaitSpin),
        new BaitSpec("Медный лепесток","Вертушки",7,3.8,true,BaitSpin),
        new BaitSpec("Майский шмель","Вертушки",7,4.6,true,BaitSpin),
        new BaitSpec("Ржавая крылатка","Вертушки",7,5.5,true,BaitSpin,BaitSpin),
        new BaitSpec("Горная искра","Вертушки",7,6.7,true,BaitSpin,BaitSpin),
        new BaitSpec("Тёмный завиток","Вертушки",7,8.2,true,BaitSpin,BaitSpin),
        new BaitSpec("Белая веретёнка","Вертушки",7,10,true,BaitSpin,BaitSpin),
        new BaitSpec("Янтарное крыло","Вертушки",7,12.6,true,BaitSpin,BaitSpin),
        new BaitSpec("Ловчая турбина","Вертушки",7,15.2,true,BaitSpin,BaitSpin),
        new BaitSpec("Речная центрифуга","Вертушки",7,19,true,BaitSpin,BaitSpin),

        new BaitSpec("Оловянная чешуйка","Колебалки",7,2.8,true,BaitSpin),
        new BaitSpec("Латунная капелька","Колебалки",7,4.7,true,BaitSpin),
        new BaitSpec("Береговой листок","Колебалки",7,6.3,true,BaitSpin,BaitSpin),
        new BaitSpec("Волнистый ромб","Колебалки",7,8.5,true,BaitSpin,BaitSpin),
        new BaitSpec("Рябиновая ложка","Колебалки",7,10.8,true,BaitSpin,BaitSpin),
        new BaitSpec("Морская дужка","Колебалки",7,13.4,true,BaitSpin,BaitSpin),
        new BaitSpec("Чёрная уклейка","Колебалки",7,16.5,true,BaitSpin,BaitSpin),
        new BaitSpec("Длинный лист","Колебалки",7,20.2,true,BaitSpin,BaitSpin),
        new BaitSpec("Край свала","Колебалки",7,26,true,BaitSpin,BaitSpin),
        new BaitSpec("Фьордовая сабля","Колебалки",7,33.8,true,BaitSpin,BaitSpin),

        new BaitSpec("Воблер «Мелководье»","Воблеры",7,2.2,true,BaitSpin),
        new BaitSpec("Воблер «Лунный сверчок»","Воблеры",7,3.4,true,BaitSpin),
        new BaitSpec("Воблер «Камышовый малёк»","Воблеры",7,4.9,true,BaitSpin),
        new BaitSpec("Воблер «Синий гольян»","Воблеры",7,6.2,true,BaitSpin,BaitSpin),
        new BaitSpec("Воблер «Полосатый брод»","Воблеры",7,7.8,true,BaitSpin,BaitSpin),
        new BaitSpec("Воблер «Глубокая бровка»","Воблеры",6,10.3,true,BaitSpin,BaitSpin),
        new BaitSpec("Воблер «Сомовья яма»","Воблеры",6,13.1,true,BaitSpin,BaitSpin),
        new BaitSpec("Воблер «Зеркальный бурун»","Воблеры",7,17.4,true,BaitSpin,BaitSpin),
        new BaitSpec("Воблер «Край прибоя»","Воблеры",6,23.5,true,BaitSpin,BaitSpin),
        new BaitSpec("Воблер «Северный пловец»","Воблеры",6,32.7,true,BaitSpin,BaitSpin),

        // Silicone entries include the matching jig head in listed weight.
        new BaitSpec("Мягкая личинка","Силикон",6,1.7,true,BaitSoftMethods),
        new BaitSpec("Твистер «Малина»","Силикон",6,2.6,true,BaitSoftMethods),
        new BaitSpec("Твистер «Хвост кометы»","Силикон",6,3.9,true,BaitSoftMethods),
        new BaitSpec("Слаг «Глубинный червь»","Силикон",6,5.4,true,BaitSoftMethods),
        new BaitSpec("Рак «Медная клешня»","Силикон",6,7.1,true,BaitSoftMethods,BaitSpin),
        new BaitSpec("Виброхвост «Лаймовый ёрш»","Силикон",6,9.3,true,BaitSoftMethods,BaitSpin),
        new BaitSpec("Виброхвост «Голубая нерка»","Силикон",6,12.8,true,BaitSoftMethods,BaitSpin),
        new BaitSpec("Твистер «Омут»","Силикон",6,16.6,true,BaitSoftMethods,BaitSpin),
        new BaitSpec("Слаг «Северная корюшка»","Силикон",6,21.5,true,BaitSoftMethods,BaitSpin),
        new BaitSpec("Виброхвост «Шельф»","Силикон",6,30.5,true,BaitSoftMethods,BaitSpin),
        // Append natural specimens after the artificial groups: existing IDs remain stable.
        new BaitSpec("Ночной мотылёк","Насекомые",4,.082,false,BaitFloat|BaitFly),
        new BaitSpec("Жук-плавунец","Насекомые",4,.64,false,BaitFloat|BaitFly),
        new BaitSpec("Казарка стрекозы","Личинки",2,.27,false,BaitBank|BaitMorm),
        new BaitSpec("Личинка короеда","Личинки",2,.15,false,BaitBank)
    };

    static readonly BaitSpec[] baitCatalog=BuildFullBaitCatalog(savedBaitCatalog);
    static readonly string[] foods=Array.ConvertAll(baitCatalog,b=>b.Name);
    static readonly string[] legacyLandBaits={"0123","0123","76","6","4","5","92","8","5","B","021395","7"};
    static readonly string[] legacySeaBaits={"A","A5","76","A5","A5","A5","A5","A5","A5","B","A5","A5"};
    static readonly string[] landBaits=BuildBaitOptions(false),seaBaits=BuildBaitOptions(true);

    static bool ValidBait(int id){return id>=0&&id<baitCatalog.Length;}
    // The existing alphabet remains untouched. Private Use Area code
    // points are internal selectors only; profile files still store IDs.
    static char BaitSymbol(int id){
        if(!ValidBait(id))return '\0';
        return id<BaitSavedSymbolCount?BaitAlphabet[id]:(char)(BaitExtendedSymbolStart+id-BaitSavedSymbolCount);
    }
    static int BaitId(char symbol){
        if(symbol>=BaitExtendedSymbolStart&&symbol<=BaitExtendedSymbolEnd){
            int id=BaitSavedSymbolCount+symbol-BaitExtendedSymbolStart;
            return ValidBait(id)?id:-1;
        }
        int legacy=BaitAlphabet.IndexOf(symbol);
        return legacy>=0&&legacy<BaitSavedSymbolCount?legacy:-1;
    }
    static int BaitBase(int id){return ValidBait(id)?baitCatalog[id].Base:-1;}
    static double BaitWeight(int id){return ValidBait(id)?baitCatalog[id].Grams:0;}
    static string BaitClass(int id){return ValidBait(id)?baitCatalog[id].Kind:"";}
    static bool BaitIsArtificial(int id){return ValidBait(id)&&baitCatalog[id].Artificial;}
    static string BaitLegacyOptions(int method,bool sea){
        return method>=0&&method<legacyLandBaits.Length?(sea?legacySeaBaits:legacyLandBaits)[method]:"";
    }
    static string[] BuildBaitOptions(bool sea){
        if(baitCatalog.Length>BaitSavedSymbolCount+BaitExtendedSymbolEnd-BaitExtendedSymbolStart+1)
            throw new InvalidOperationException("Bait catalog outgrew its single-character symbol range.");
        var result=new string[legacyLandBaits.Length];
        for(int m=0;m<result.Length;m++){
            var ids=new StringBuilder(BaitLegacyOptions(m,sea));
            for(int i=BaitLegacyCount;i<baitCatalog.Length;i++){
                BaitSpec spec=baitCatalog[i];
                if(((sea?spec.Sea:spec.Land)&(1<<m))!=0)ids.Append(BaitSymbol(i));
            }
            result[m]=ids.ToString();
        }
        return result;
    }
    static string BaitCatalogueOptions(int method,bool sea){
        return method>=0&&method<landBaits.Length?(sea?seaBaits:landBaits)[method]:"";
    }
}
