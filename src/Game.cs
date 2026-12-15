using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Globalization;
using System.Diagnostics;
using System.Media;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;

partial class Game : Form {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [STAThread] static void Main(string[] args) {
        try{if(!SetProcessDpiAwarenessContext(new IntPtr(-4)))SetProcessDPIAware();}
        catch(EntryPointNotFoundException){SetProcessDPIAware();}
        Application.EnableVisualStyles();
        using (var game=new Game(args.Contains("--test")||args.Contains("--bench")||args.Contains("--loop"))) {
            if(args.Contains("--loop")) game.FrameTrial();else if(args.Contains("--bench")) game.Benchmark();else if(game.test) game.Tests();
            else Application.Run(game);
        }
    }
    readonly bool test;
    static readonly string[] seasons={"Весна","Лето","Осень","Зима"};
    static readonly string[] seasonTips={
        "Солнце прогревает отмели. Ищите плотву и карася у берега, ловите на червя.",
        "В жару рыба уходит на глубину. На рассвете и в сумерках обловите отмели.",
        "Щука и окунь гоняют малька. Ищите всплески и ведите блесну с паузами.",
        "Пробурите лёд. Играйте мормышкой у дна или расставьте жерлицы."};
    static readonly string[] gear={"Поплавок","Фидер","Спиннинг","Джиг","Нахлыст","Живцовая","Мормышка","Балансир","Жерлица","Пилькер","Донка","Зимняя блесна"};
    static readonly string[] tips={
        "Колесо меняет спуск. ЛКМ подтягивает оснастку.",
        "Кормушка ляжет на дно. Повторяйте заброс в одно место.",
        "Зажмите для проводки. Короткие паузы привлекают хищника.",
        "Подбросьте приманку ПКМ. Дайте ей опуститься на дно.",
        "Дайте мушке плыть. Короткими нажатиями выбирайте слабину.",
        "Живец лучше работает у границы глубин.",
        "Делайте частые короткие подъёмы с паузами у дна.",
        "ПКМ: взмах. Дайте паузу, затем плавно ведите мышь вверх.",
        "Поставьте до пяти жерлиц. Нажмите на поднятый флажок.",
        "Подбросьте пилькер кнопкой ПКМ. Дайте ему опуститься.",
        "Донка работает у дна. Выберите бровку и дождитесь поклёвки.",
        "Плавно поднимайте блесну. Давайте ей осыпаться вниз."};
    static readonly string[] tasks={"Поймайте 3 рыбы","Вытащите хищника","Отпустите 2 рыбы","Поймайте рыбу тяжелее 1 кг","Сделайте 2 улова со дна","Поймайте 1 рыбу на активную приманку"};
    static readonly int[] need={3,1,2,1,2,1};
    int coins=80, xp,quest,progress,season=1,method,bait,total,selected,overlay;
    int[] upgrades=new int[5],counts=new int[CountFish],best=new int[CountFish];
    bool muted,menu=true,full,paused,held,hasFocus=true;
    string savePath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"TihayaZavod","profile.txt");
    string note="";double notice;
    Random rand=new Random();
    readonly Stopwatch watch=Stopwatch.StartNew();
    double previous,clock;
    Rectangle window;
    static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    static string N(double n){return n.ToString("0.0",CultureInfo.GetCultureInfo("ru-RU"));}
    static string Weight(int grams){return grams<1000?grams+" г":(grams/1000.0).ToString("0.###",CultureInfo.GetCultureInfo("ru-RU"))+" кг";}
    bool Winter {get{return season==3&&!Sea;}}
    bool ActiveLure {get{return method==2||method==3||method==4||method==6||method==7||method==11||method==9;}}
    void Tell(string s){note=s;notice=3.1;}
    bool legacyLineBackup;
    bool Save(){
        bool committed=false;
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(savePath));
            if(legacyLineBackup){
                string backup=savePath+".pre-spools";
                if(File.Exists(savePath)&&!File.Exists(backup))File.Copy(savePath,backup);
                legacyLineBackup=false;
            }
            WriteDials();
            var a=new[]{coins,xp,quest,progress,season,muted?1:0,place}.Concat(upgrades).Concat(counts).Concat(best).Concat(owned).Concat(RodStationSaveGear()).Concat(LineProfile()).Concat(NaturalBaitProfile());
            File.WriteAllText(savePath+".tmp",string.Join(" ",a));
            if(!File.Exists(savePath)) File.Move(savePath+".tmp",savePath);
            else{
                for(int attempt=0;;attempt++){
                    try{File.Replace(savePath+".tmp",savePath,null,true);break;}
                    catch(IOException){
                        if(attempt==4){File.Copy(savePath+".tmp",savePath,true);File.Delete(savePath+".tmp");break;}
                        System.Threading.Thread.Sleep(20);
                    }
                }
            }
            committed=true;
            WriteKits();
            WriteAnglerStats();
            WriteWaterAccess();
            WriteBaitStock();
            WriteSectorPreferences();
        }catch(Exception ex){if(test)throw new IOException("save failed",ex);Tell("Не удалось записать прогресс");}
        return committed;
    }
    void LoadProfile(){
        ReadBaitStock();ReadSectorPreferences();
        if(!File.Exists(savePath))return;
        try{
            string[] raw=File.ReadAllText(savePath).Split((char[])null,StringSplitOptions.RemoveEmptyEntries);
            int[] a=raw.Take(LineBaseFields).Select(int.Parse).ToArray();
            if((a.Length!=332&&a.Length!=LineBaseFields)||a[6]>9||a.Any(x=>x<0)||a[4]>3||a.Skip(7).Take(5).Any(x=>x>3))throw new Exception();
            coins=a[0];xp=a[1];quest=a[2];progress=a[3];season=a[4];muted=a[5]==1;
            place=a[6];Array.Copy(a,7,upgrades,0,5);Array.Copy(a,12,counts,0,160);Array.Copy(a,172,best,0,160); total=counts.Sum();RestoreGear(a);raw=ReadNaturalBaitProfile(raw);ReadKits();ReadLineSupply(raw);ReadAnglerStats();ReadWaterAccess();
            legacyLineBackup=!test&&(raw.Length==332||raw.Length==LineBaseFields);
        }catch{Tell("Запись повреждена. Начата новая игра.");}
    }
    SoundPlayer[] sounds=new SoundPlayer[7];
    void Audio(){
        for(int k=0;k<sounds.Length;k++){
            var m=new MemoryStream();var w=new BinaryWriter(m);
            int size=new[]{1300,6300,10000,16000,6000,2700,705}[k];
            w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(size*2+36);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(22050);w.Write(44100);w.Write((short)2);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(size*2);
            double noise=0,phase=0;
            for(int j=0;j<size;j++){
                double t=(double)j/size;
                noise=noise*.8+(k==6?Math.Sin(j*84.21)*.4:(rand.NextDouble()-.5)*.8);
                double f=k==0?550-200*t:k==1?280+120*t:k==2?(t<.42?830:1108):k==3?new[]{523,659,784,1047}[(int)(t*4)]:k==4?380-t*220:180;
                phase+=f*Math.PI/11025;
                double v=(k==1||k==5?noise*1.6:Math.Sin(phase)+.22*Math.Sin(phase*2))*Math.Min(1,t*45)*(1-t);
                if(k==6)v=(Math.Sin(j*.74)+.58*Math.Sin(j*1.12)+.28*Math.Sin(j*1.86))*Math.Exp(-8*t);
                w.Write((short)(v*8700));
            }
            m.Position=0;sounds[k]=new SoundPlayer(m);
        }
    }
    void Sound(int id){if(!muted&&!test)try{sounds[id].Play();}catch{}}
    Game(bool testing){
        test=testing;if(test)rand=new Random(31415);
        Text="Тихая заводь  •  Рыбалка";BackColor=Color.FromArgb(11,28,40);
        StartBuffer();StartPosition=FormStartPosition.CenterScreen;
        var bounds=Screen.PrimaryScreen.WorkingArea;
        int w=Math.Min(1440,Math.Min(bounds.Width-60,(bounds.Height-94)*16/9));
        ClientSize=new Size(w,w*9/16);MinimumSize=new Size(800,490);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        if(test)savePath=Path.GetFullPath("tests/test-profile.txt");else LoadProfile();
        if(!test){
            ReadDials();
            FormClosing+=(s,e)=>WriteDials();
        }
        Catalog();Market();Art();Audio();SelectWater(place);waterSector=rememberedSectors[place];
        if(BagAvailable(preferredMethod))SetGear(preferredMethod);
        MouseMove+=(s,e)=>MovePoint(e);
        MouseDown+=(s,e)=>{
            MovePoint(e);
            if(e.Button==MouseButtons.Right){if(overlay!=5||!BagBackToOverview())Twitch();}
            else if(e.Button==MouseButtons.Left)ClickGame();
        };
        MouseUp+=(s,e)=>{if(e.Button==MouseButtons.Left)Release();};
        MouseWheel+=(s,e)=>{
            if(overlay==3){MovePoint(e);ShopBrowseWheel(e.Delta);Invalidate();return;}
            if(overlay==5){MovePoint(e);BagBrowseWheel(e.Delta);Invalidate();return;}
            if(overlay==6){MovePoint(e);ProfileBrowseWheel(e.Delta);Invalidate();return;}
            if(!paused&&!menu&&overlay==0&&state==Play.Fight)AdjustDrag(Math.Sign(e.Delta)*Math.Max(1,Math.Abs(e.Delta)/120));
            else ChangeDepth(Math.Sign(e.Delta));
        };
        KeyDown+=(s,e)=>{if(keys.Add(e.KeyCode))Key(e.KeyCode);};
        KeyUp+=(s,e)=>{keys.Remove(e.KeyCode);if(e.KeyCode==Keys.Space)Release();};
        KeyPress+=(s,e)=>{if(overlay==5&&BagSearchChar(e.KeyChar)||overlay==3&&ShopSearchChar(e.KeyChar))e.Handled=true;};
        Deactivate+=(s,e)=>{hasFocus=false;held=false;keys.Clear();if(!loopTest&&!menu&&state!=Play.Result&&overlay==0)paused=true;};
        Activated+=(s,e)=>{hasFocus=true;frames=0;fpsAt=previous=nextFrame=watch.Elapsed.TotalSeconds;};
        if(!test)StartLoop();
    }
    readonly HashSet<Keys> keys=new HashSet<Keys>();
    void FullScreen(){
        if(!full){WindowState=FormWindowState.Normal;window=Bounds;FormBorderStyle=FormBorderStyle.None;Bounds=Screen.FromControl(this).Bounds;}
        else{FormBorderStyle=FormBorderStyle.Sizable;Bounds=window;}
        full=!full;
    }
    void Key(Keys k){
        if(k==Keys.F3){showFPS=!showFPS;Invalidate();return;}
        if(k==Keys.F11){FullScreen();return;}
        if(LandingActive){
            if(k==Keys.Space||k==Keys.Escape){SkipLanding();Invalidate();}
            else if(k==Keys.G&&GaffAvailable&&!gaffRequested&&LandingProgress<=.56){
                gaffRequested=true;gaffSelectedProgress=LandingProgress;Invalidate();
            }
            return;
        }
        if(overlay==5&&BagSearchKey(k))return;
        if(overlay==5&&!bagOverview&&AssemblyKey(k))return;
        if(overlay==3&&ShopSearchKey(k))return;
        if(k==Keys.Escape){Back();return;}
        if(overlay==7&&SectorMapKey(k))return;
        if(k==Keys.N&&overlay==0){OpenSectorMap(place,false);return;}
        if(paused){if(k==Keys.Space||k==Keys.P)paused=false;return;}
        if(k==Keys.M){ToggleSound();return;}
        if(k==Keys.I){PanelMode(overlay==5?0:5);return;}
        if(k==Keys.K){if(overlay==6)Back();else PanelMode(6);return;}
        if(overlay==5&&!bagOverview&&k==Keys.Enter){BagTake();return;}
        if(k>=Keys.D1&&k<=Keys.D3){
            if(overlay==5&&!bagOverview){BagPin(k-Keys.D1);return;}
            if(overlay==0&&!menu){BagQuick(k-Keys.D1);return;}
        }
        if(k==Keys.J||k==Keys.H||k==Keys.B){int mode=k==Keys.J?1:k==Keys.H?2:3;PanelMode(overlay==mode?0:mode);return;}
        if(overlay!=0)return;
        if(menu){
            if(k==Keys.Right||k==Keys.Left)season=(season+(k==Keys.Left?3:1))%4;
            if(k>=Keys.D1&&k<=Keys.D4)season=k-Keys.D1;
            if(k==Keys.Enter||k==Keys.Space)TryStartTrip();
            return;
        }
        if(k==Keys.D4||k==Keys.NumPad4){QuickTipUp();return;}
        if(k>=Keys.F5&&k<=Keys.F7){SelectRodStation(k-Keys.F5);return;}
        if(k==Keys.P&&state!=Play.Result){paused=true;held=false;return;}
        if(k==Keys.Space){if(state==Play.Bite)Twitch();else Press();}
        if(k==Keys.X)Twitch();
        if(k==Keys.G)bathymetry=!bathymetry;
        if(k==Keys.Z)SwitchZoom();
        if(k==Keys.V)showStroke=!showStroke;
        if(k==Keys.R)ResetRod();
        if(k==Keys.F)Feed();
        if(k==Keys.Up||k==Keys.Down)ChangeDepth(k==Keys.Up?1:-1);
        if(k==Keys.Q||k==Keys.E)CycleGear(k==Keys.Q?-1:1);
        if((state==Play.Fight||!Winter&&state==Play.Ready||FishingNow)&&(k==Keys.A||k==Keys.D))AdjustDrag(k==Keys.A?-1:1);
        if(k==Keys.T)PassTime();
        if(k==Keys.C&&state==Play.Ready&&!Winter)lowCast=!lowCast;
        if(k==Keys.Tab)CycleFood();
        if(state==Play.Result){if(k==Keys.Enter)Claim(false);if(k==Keys.L)Claim(true);}
    }
    void ToggleSound(){muted=!muted;Sound(0);Save();}
    bool returnToBag;
    int profileReturnOverlay;
    void PanelMode(int n){
        if(n==6&&overlay!=6)profileReturnOverlay=overlay==5?5:0;
        bool resume=n==5&&overlay==3&&returnToBag;
        returnToBag=n==3&&(overlay==5||overlay==3&&returnToBag);
        cachedPanel=0;overlay=n;held=false;
        if(n==3)ShopSelect(menu?0:IceJig&&upgrades[4]==0?12:RodSlot);
        if(n==5&&!resume){BagStart();BagOpenOverview();}
        if(n==1){bookPage=0;BookChange(0);}
    }
    protected override bool IsInputKey(Keys keyData){return keyData==Keys.Tab||base.IsInputKey(keyData);}
    void Back(){
        held=false;
        if(paused)paused=false;
        else if(overlay==7)CloseSectorMap();
        else if(overlay==8)PanelMode(4);
        else if(overlay==5&&BagBackToOverview())return;
        else if(overlay==6&&profileReturnOverlay==5)PanelMode(5);
        else if(overlay!=0)PanelMode(0);
        else if(!menu){if(state==Play.Ready)paused=true;else ResetRod();}
    }
}
