using System;
using System.Collections.Generic;
using System.Linq;

partial class Game {
    const int LineSlot=6, ReelSlot=7, StockKinds=30, RodFamilies=6;
    const int LineProfileTag=721403, LineBaseFields=332+GearKinds*2;
    const int MaxLineStock=99999;
    const int LineProfileFields=1+StockKinds+RodFamilies*StockKinds*2;
    readonly int[] looseLine=new int[StockKinds];
    readonly int[,] fittedLine=new int[RodFamilies,StockKinds], fittedMetres=new int[RodFamilies,StockKinds];
    static readonly int[] rodLineLength={80,55,90,65,30,125};
    bool lineSupplyReady;
    int LinePackMeters(int id){
        if(id<0||id>=ShopLimit(LineSlot))return 0;
        return id<10?150:((id%3)==0?150:(id%3)==1?200:300);
    }
    int LineMetersForRod(int rodSlotId){return rodSlotId>=0&&rodSlotId<RodFamilies?rodLineLength[rodSlotId]:0;}
    bool KnownRod(int family,int id){return family>=0&&family<RodFamilies&&id>=0&&id<ShopLimit(family)&&Owns(family,id);}
    void LegacyFit(int family,int id,int line,int length){
        if(KnownRod(family,id)&&line>=0&&line<ShopLimit(LineSlot)&&Owns(LineSlot,line)&&
           (fittedMetres[family,id]==0||id==0&&fittedLine[family,id]==0)){
            fittedLine[family,id]=line;fittedMetres[family,id]=length;
        }
    }
    void InitializeLineSupply(bool legacy){
        Array.Clear(looseLine,0,looseLine.Length);
        Array.Clear(fittedLine,0,fittedLine.Length);
        Array.Clear(fittedMetres,0,fittedMetres.Length);
        looseLine[0]=LinePackMeters(0);
        for(int family=0;family<RodFamilies;family++){
            LegacyFit(family,0,0,LineMetersForRod(family));
            if(legacy)LegacyFit(family,equipped[family],equipped[LineSlot],LineMetersForRod(family));
        }
        if(legacy){
            for(int id=1;id<ShopLimit(LineSlot);id++)if(Owns(LineSlot,id))looseLine[id]=LinePackMeters(id);
            for(int m=0;m<savedKits.Length;m++)if(savedKits[m]!=null){
                int family=rodSlot[m],rod=savedKits[m][family];
                if(rod>0)LegacyFit(family,rod,savedKits[m][LineSlot],LineMetersForRod(family));
            }
            for(int i=0;i<quickKits.Length;i++)if(quickKits[i]!=null){
                int family=rodSlot[quickMethod[i]],rod=quickKits[i][family];
                if(rod>0)LegacyFit(family,rod,quickKits[i][LineSlot],LineMetersForRod(family));
            }
        }
        lineSupplyReady=true;
    }
    void EnsureLineSupply(){if(!lineSupplyReady)InitializeLineSupply(false);}
    int LineStock(int line){
        EnsureLineSupply();return line>=0&&line<ShopLimit(LineSlot)?looseLine[line]:0;
    }
    int FittedLineId(int family,int rod){
        EnsureLineSupply();
        if(!KnownRod(family,rod)||fittedMetres[family,rod]<=0)return -1;
        int line=fittedLine[family,rod];
        return line>=0&&line<ShopLimit(LineSlot)&&Owns(LineSlot,line)?line:-1;
    }
    int FittedLineMeters(int family,int rod){return FittedLineId(family,rod)<0?0:fittedMetres[family,rod];}
    bool CanAddLinePacks(int line,int qty){
        int metres=LinePackMeters(line);
        return qty>0&&metres>0&&(long)qty*metres<=MaxLineStock-LineStock(line);
    }
    void AddLinePacks(int line,int qty){
        if(!CanAddLinePacks(line,qty))throw new ArgumentOutOfRangeException("qty","Invalid spool or stock limit.");
        looseLine[line]+=qty*LinePackMeters(line);
        owned[LineSlot]|=1<<line;
    }
    int MetresToFit(int family,int rod,int line){
        return FittedLineId(family,rod)==line?0:LineMetersForRod(family);
    }
    bool MountLine(int family,int rod,int line){
        if(!KnownRod(family,rod)||line<0||line>=ShopLimit(LineSlot)||!Owns(LineSlot,line))return false;
        int use=MetresToFit(family,rod,line);
        if(looseLine[line]<use)return false;
        if(use>0){
            looseLine[line]-=use;
            fittedLine[family,rod]=line;fittedMetres[family,rod]=use;
        }
        return true;
    }
    string BagLineNote(){
        int family=rodSlot[bagMethod],rod=bagDraft[family],id=bagDraft[LineSlot];
        int mounted=FittedLineId(family,rod);
        if(id<0)return "Выберите леску из запаса";
        if(mounted==id)return "На удочке "+FittedLineMeters(family,rod)+" м • в запасе "+LineStock(id)+" м";
        return "На намотку "+LineMetersForRod(family)+" м • в запасе "+LineStock(id)+" м";
    }
    IEnumerable<int> LineProfile(){
        EnsureLineSupply();
        yield return LineProfileTag;
        foreach(int length in looseLine)yield return length;
        for(int family=0;family<RodFamilies;family++)
            for(int rod=0;rod<StockKinds;rod++){
                yield return fittedLine[family,rod];
                yield return fittedMetres[family,rod];
            }
    }
    void ReadLineSupply(string[] raw){
        if(raw.Length!=LineBaseFields+LineProfileFields){
            InitializeLineSupply(true);return;
        }
        int[] values=new int[LineProfileFields];
        for(int j=0;j<values.Length;j++){
            if(!int.TryParse(raw[LineBaseFields+j],out values[j])){
                InitializeLineSupply(true);return;
            }
        }
        if(values[0]!=LineProfileTag||values.Skip(1).Take(StockKinds).Any(n=>n<0||n>MaxLineStock)){
            InitializeLineSupply(true);return;
        }
        Array.Copy(values,1,looseLine,0,StockKinds);
        for(int id=0;id<StockKinds;id++)
            if(id>=ShopLimit(LineSlot)||!Owns(LineSlot,id))looseLine[id]=0;
        int p=1+StockKinds;
        for(int family=0;family<RodFamilies;family++)
            for(int rod=0;rod<StockKinds;rod++){
                int line=values[p++],amount=values[p++];
                bool valid=amount==LineMetersForRod(family)&&KnownRod(family,rod)&&line>=0&&line<ShopLimit(LineSlot)&&Owns(LineSlot,line);
                fittedLine[family,rod]=valid?line:0;
                fittedMetres[family,rod]=valid?amount:0;
            }
        lineSupplyReady=true;
    }
}
