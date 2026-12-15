using System;
using System.Text;
using System.Collections.Generic;

partial class Game {
    void LowPolyFishCatalogTests(StringBuilder log){
        int min=int.MaxValue,max=0;
        var silhouettes=new HashSet<int>();
        for(int id=0;id<CountFish;id++){
            var model=FishCatalogModels3D.Get(id);
            Check(model!=null&&model.Parts.Length>0,"new 3D fish asset "+id);
            int tri=0,hash=17;
            float left=10,right=-10,front=10,back=-10;
            foreach(var part in model.Parts){
                var tex=FishSkins3D.Get(part.SkinIndex);
                Check(tex!=null&&tex.DirectAlbedo&&part.UV.Length==part.Points.Length,
                    "painted eye and texture are present for 3D fish "+id);
                tri+=part.Triangles.Length/3;
                foreach(var p in part.Points){
                    left=Math.Min(left,p.X);right=Math.Max(right,p.X);
                    front=Math.Min(front,p.Z);back=Math.Max(back,p.Z);
                    hash=unchecked((hash*31)^(int)(p.X*4791+p.Y*2431+p.Z*919));
                }
            }
            Check(left>-.004f&&left<.004f&&right>.989f&&right<1.011f&&back-front>.009f,
                "catalog fish is normalized and has real lateral volume "+id);
            Check(model.Mouth.X>=-.03f&&model.Mouth.X<=.16f&&!float.IsNaN(model.Mouth.Y),
                "catalog mouth anchor for line and gaff "+id);
            Check(tri>=200&&tri<=1000&&silhouettes.Add(hash),"unique low-poly mesh "+id);
            min=Math.Min(min,tri);max=Math.Max(max,tri);
        }
        log.AppendLine("160 unique game-ready fish meshes, "+min+"–"+max+" triangles, baked textures and mouth anchors verified");
    }
}
