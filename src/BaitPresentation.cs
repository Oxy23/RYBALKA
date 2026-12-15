using System;
partial class Game {
    static string BaitWeightText(int id){
        double g=BaitWeight(id);
        return g.ToString(g<1?"0.###":"0.#",System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))+" г";
    }
    string BaitLabelWithWeight(int id){
        if(id<0||id>=foods.Length)return "Нет приманки";
        if(IsNaturalPack(id))return foods[id]+"  •  "+BaitStockText(id);
        return foods[id]+(BaitIsArtificial(id)&&BaitWeight(id)>0?"  •  "+BaitWeightText(id):"");
    }
    string BaitDetail(int id){
        if(id<0||id>=foods.Length)return "";
        return BaitClass(id)+(BaitWeight(id)>0?"  •  "+BaitWeightText(id):"");
    }
    string WinterLureTitle(){
        int legacy=Balance?8:7;
        return bait!=legacy?BaitLabelWithWeight(bait):ItemName(Balance?9:10,LureGrade)+"   "+N(LureMass)+" г";
    }
    bool SurfacePlug {get{return method==2&&BaitClass(bait)=="Попперы";}}
    double BaitSinkModifier(int id){
        if(id<12||!BaitIsArtificial(id))return 1;
        double weight=BaitWeight(id);
        switch(BaitClass(id)){
            case "Воблеры":return Clamp(.30+weight*.048,.35,1.23);
            case "Вибы":return Clamp(.86+weight*.035,.95,1.92);
            case "Попперы":return .12;
            case "Спиннербейты":return Clamp(.55+weight*.048,.65,1.72);
            case "Пилькеры":return Clamp(.83+weight*.008,.96,2.4);
            case "Колебалки":return Clamp(.63+weight*.045,.68,2.1);
            case "Вертушки":return Clamp(.51+weight*.065,.56,1.55);
            case "Силикон":return Clamp(.46+weight*.06,.56,1.84);
            default:return Clamp(.54+weight*.051,.58,1.78);
        }
    }
    double BaitWorkModifier(int id){
        if(id<12||!BaitIsArtificial(id))return 1;
        switch(BaitClass(id)){
            case "Вертушки":return held?1.19:actionAge<1.6?.66:.24;
            case "Колебалки":return held?.83:actionAge<2.8?1.20:.46;
            case "Воблеры":return (held?1.05:actionAge<3.0?1.13:.64)*(lureDepth>3.1?.81:1);
            case "Вибы":return held?1.16:actionAge<2.8?1.24:.54;
            case "Попперы":return actionAge<1.6?(held?1.18:1.28):.21;
            case "Спиннербейты":return held?1.25:actionAge<1.8?.73:.32;
            case "Пилькеры":return actionAge<2.0?1.22:.52;
            case "Силикон":return lureDepth>=LakeDepth(px,py)-.48?1.28:.67;
            default:return 1;
        }
    }
}
