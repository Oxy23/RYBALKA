using System;
using System.IO;
using System.Globalization;
partial class Game {
    static readonly int[] waterLevel={1,1,3,2,4,3,5,7,9,12};
    static readonly int[] rodLicense={1,1,1,2,3,4,5,7,9,12};
    static readonly int[] reelLicense={1,1,1,2,3,4,5,6,8,10};
    int legacyWaterMask;

    static int RequiredGearLevel(int slot,int id){
        if(!ShopValid(slot,id))return 1;
        if(slot>=0&&slot<6)return rodLicense[GearTier(slot,id)];
        return slot==ReelSlot?reelLicense[GearTier(slot,id)]:1;
    }
    bool WaterOpen(int i){
        return i>=0&&i<waterLevel.Length&&(AnglerLevel>=waterLevel[i]||(legacyWaterMask&(1<<i))!=0);
    }
    bool TrySelectWater(int i){
        if(i<0||i>=waterLevel.Length)return false;
        if(!WaterOpen(i)){Tell(places[i]+" откроется на уровне "+waterLevel[i]);return false;}
        SelectWater(i);waterSector=rememberedSectors[i];notice=0;return true;
    }
    void CycleOpenWater(int direction){
        for(int i=1;i<=waterLevel.Length;i++){
            int next=(place+direction*i+waterLevel.Length*2)%waterLevel.Length;
            if(WaterOpen(next)){TrySelectWater(next);return;}
        }
    }
    void TryStartTrip(){
        if(WaterOpen(place))StartTrip();
        else {Tell("Для этого водоёма нужен уровень "+waterLevel[place]);PanelMode(4);}
    }
    void ReadWaterAccess(){
        legacyWaterMask=0;
        try{
            string path=savePath+".waters";
            if(File.Exists(path)){
                int raw;
                if(int.TryParse(File.ReadAllText(path),NumberStyles.Integer,CultureInfo.InvariantCulture,out raw)&&raw>=0&&raw<1<<waterLevel.Length)
                    legacyWaterMask=raw;
                return;
            }
            // In old saves there was no gate. Preserve the last water already
            // visited without giving all newly locked places to a fresh player.
            if(!WaterOpen(place))legacyWaterMask=1<<place;
        }catch(IOException){if(!WaterOpen(place))legacyWaterMask=1<<place;}
        catch(UnauthorizedAccessException){if(!WaterOpen(place))legacyWaterMask=1<<place;}
    }
    void WriteWaterAccess(){
        try{
            string path=savePath+".waters";
            // Only a migration marker is needed. Normal unlocks follow XP.
            if(!File.Exists(path))File.WriteAllText(path,legacyWaterMask.ToString(CultureInfo.InvariantCulture));
        }catch(IOException){Tell("Не удалось сохранить доступ к водоёмам");}
        catch(UnauthorizedAccessException){Tell("Нет доступа к настройкам водоёмов");}
    }
    string NextWaterHint(){
        int next=-1;
        for(int i=0;i<waterLevel.Length;i++)
            if(!WaterOpen(i)&&(next<0||waterLevel[i]<waterLevel[next]))next=i;
        return next<0?"Все водоёмы открыты":"Ур. "+waterLevel[next]+"   •   "+places[next];
    }
    int CatchExperience(int fishId,int weight,bool goodHook){
        double kg=Math.Max(.001,weight*.001),relative=Clamp(kg/high[fishId],0,1.05);
        double rarity=Clamp(scarcity[fishId],.65,4.0);
        // Same weight does not mean the same effort: deep-water species,
        // predator behavior and encounter rarity each contribute separately.
        double baseXp=3.3+6.6*Math.Sqrt(kg)+5.0*relative+2.35*rarity+
              (Predator(fishId)?2.7:0)+1.55*Math.Sqrt(pref[fishId])+
              (group[fishId]-'a')*.115+(fishId%13)*.11;
        CatchRank rank=Rank(fishId,weight);
        double factor=rank==CatchRank.Blue?1.95:rank==CatchRank.Trophy?1.38:1;
        return Math.Max(3,(int)Math.Round(baseXp*factor)+(goodHook?3:0));
    }
    static int ReleaseExperience(int xpForCatch){return xpForCatch+Math.Max(1,(xpForCatch+3)/4);}
}
