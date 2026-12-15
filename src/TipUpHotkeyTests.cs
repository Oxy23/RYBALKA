using System.Text;
using System.Windows.Forms;

partial class Game {
    void TipUpHotkeyTests(StringBuilder log){
        season=3;SelectWater(4);StartTrip();SetGear(7);
        ax=feetX=760;ay=feetY=426;
        Key(Keys.D4);
        Check(method==8&&state==Play.Ready&&TrapCount==0&&holes.Count==0,"4 selects tip-up without starting a drill");
        var first=new Hole(ax,ay);holes.Add(first);
        Key(Keys.D4);
        Check(first.flag==1&&TrapCount==1&&state==Play.Ready,"4 places nearby winter tip-up");
        Key(Keys.NumPad4);
        Check(first.flag==1&&TrapCount==1,"4 cannot remove or replace an armed tip-up");
        var second=new Hole(850,426);holes.Add(second);ax=second.x;ay=second.y;
        Key(Keys.D4);
        Check(TrapCount==1&&second.flag<0&&state==Play.Ready,"4 does not walk to the hole or place remotely");
        feetX=second.x;feetY=second.y;
        Key(Keys.NumPad4);
        Check(TrapCount==2&&second.flag==1,"NumPad4 places tip-up through same path");
        SetGear(7);state=Play.Wait;
        Key(Keys.D4);
        Check(method==7&&state==Play.Wait&&TrapCount==2,"4 leaves an active rod alone");
        season=1;SelectWater(4);StartTrip();SetGear(2);
        Key(Keys.D4);
        Check(method==2&&state==Play.Ready,"4 does not change summer tackle");
        log.AppendLine("D4/NumPad4: winter tip-up only, no overwrite or remote placement");
    }
}
