using System;
using System.Text;

partial class Game {
    const int WaterSpeciesPageSize=20;
    int guideWater,guidePage;
    int WaterGuidePages {get{return Math.Max(1,(local[guideWater].Length+WaterSpeciesPageSize-1)/WaterSpeciesPageSize);}}
    void OpenWaterSpecies(int water){
        guideWater=water;guidePage=0;PanelMode(8);
    }
    void TurnWaterGuide(int direction){
        guidePage=Math.Max(0,Math.Min(guidePage+direction,WaterGuidePages-1));
        cachedPanel=0;
    }
    void PaintWaterSpecies(bool backgroundArt){
        int[] roster=local[guideWater];
        int offset=guidePage*WaterSpeciesPageSize;
        for(int j=0;j<WaterSpeciesPageSize&&j+offset<roster.Length;j++){
            int id=roster[j+offset],x=97+(j%5)*219,y=146+(j/5)*107;
            if(backgroundArt){
                FieldPanel(x,y,208,97,FieldSlate,232,11);
                FishArt(id,x+104,y+37,111);
            }else{
                Txt(fish[id],x+104,y+78,15,ReferenceText,true,1,196);
            }
        }
    }
    void WaterSpeciesBackdrop(){PaintWaterSpecies(true);}
    void WaterSpeciesView(){
        DialogFrame("Рыбы водоёма");
        Txt(places[guideWater]+"  ·  "+local[guideWater].Length+" видов",648,94,18,ReferenceAccent,true,0,500);
        PaintWaterSpecies(false);
        FieldAction(97,599,180,35,"К водоёмам",Back,false,14);
        if(guidePage>0)FieldIconButton(477,596,39,FieldGlyph.Back,()=>TurnWaterGuide(-1));
        if(guidePage+1<WaterGuidePages)FieldIconButton(762,596,39,FieldGlyph.Next,()=>TurnWaterGuide(1));
        Txt("Страница "+(guidePage+1)+" / "+WaterGuidePages,640,618,15,ReferenceMuted,true);
        Txt("Список видов, не прогноз клёва",1022,618,13,ReferenceMuted,true,0,290);
    }
    void WaterSpeciesGuideTests(StringBuilder log){
        int originalPlace=place,originalMethod=method,originalSeason=season,originalXp=xp;
        PanelMode(4);
        Shot("waters-species-buttons");
        mx=150;my=342;ClickGame();
        Check(overlay==8&&guideWater==0&&local[guideWater].Length>0,"Pine Lake roster button wins over card");
        Shot("waters-species-pine");
        Back();
        Check(overlay==4,"fish roster Escape returns to water chooser");
        Shot("waters-species-buttons");
        mx=1020;my=342;ClickGame();
        Check(overlay==8&&guideWater==4,"other water roster opened before travel");
        OpenWaterSpecies(9);
        Check(WaterGuidePages>1,"large rosters are paginated");
        TurnWaterGuide(1);
        Check(guidePage==1,"water roster next page");
        Shot("waters-species-sea-page-two");
        Back();
        Check(place==originalPlace&&method==originalMethod&&season==originalSeason&&xp==originalXp,
            "browsing waters never selects a trip, switches tackle or alters progress");
        log.AppendLine("Pre-trip species controls, Pine Lake, pagination, and unchanged location verified");
    }
}
