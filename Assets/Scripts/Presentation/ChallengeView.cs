using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
    public sealed partial class FightView {
        void WarehouseParcels(Combat f,Rect rect){
            float x=rect.center.x,y=rect.y+rect.height*.201f;
            for(int i=0;i<4;i++){
                float side=i<2?-1:1;
                float a=game.now*1.6f+i;
                float px=x+side*(184+18*Mathf.Sin(a)),py=y+54+(i%2)*121+11*Mathf.Cos(a);
                if(f.Handled(i))continue;
                Obj(i==3?"postbox":"box",px-36,py-36,72);
                Star(px+29,py-29,6,Gold);
            }
        }
        void ChallengeInfo(Combat f){
            if(f.Warehouse){
                Txt(414,533,772,38,f.Signed?"本轮两件已处理":f.FirstParcel>=0?"还需处理一件包裹":"请选择两件 · 第四件为特殊件",21,Gold,Center,true);
                return;
            }
            Box(507,491,586,83,Fade(Night,.93f),10);
            for(int i=0;i<6;i++){
                float x=545+i*33;
                Icon("clock",x,504,24,i<f.Bells?Gold:Muted);
            }
            string label=f.Bells>=6?"午夜已过":f.Bells==5?"第六响  ·  攻击 +18":f.Bells>=3?"强化  ·  攻击 +3":"距离午夜还有 "+(6-f.Bells)+" 响";
            Txt(750,494,319,44,label,20,f.Bells==5?Red:Gold,Center,true);
            string tip=f.Delayed?"钟声已延缓，本轮不计时":f.SlowParcel>=0&&!f.Signed?"自己签收 "+(f.SlowParcel+1)+" 号包裹，暂停一次钟响":"第三响后强化，第六响额外攻击 18 点";
            Txt(515,532,570,36,tip,18,Jade);
        }
    }
}
