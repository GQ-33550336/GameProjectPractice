#if UNITY_EDITOR || RAINPOST_TESTS
using System;
using System.Linq;
using UnityEngine;
namespace RainPost {
    static class NightTests {
        static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
        public static void Run(){
            var a=new Combat(StoryRoute.ClassicMirror,20,new[]{1,2});
            Check(a.EnemyHp==48&&a.Attack==6,"base mirror");
            a.Play(a.Hand.IndexOf(1));a.Play(0);a.Sign(0,true);a.EndTurn();
            Check(a.EnemyShield==5&&a.Attack==6,"last defense");
            a.Play(a.Hand.IndexOf(1));a.Sign(0,true);a.EndTurn();
            Check(a.Attack==12,"attack echo");
            var b=new Combat(StoryRoute.ClassicMirror,10,new[]{3});
            b.Play(0,0);b.Sign(0,true);b.EndTurn();
            Check(b.Marks.All(s=>s=="模糊邮戳"),"hidden stamp");
            b.Sign(0,true);b.EndTurn();
            Check(!b.Marks.Contains("模糊邮戳"),"clear echo");
            var c=new Combat(2,1,new[]{1,1},upgrade:1);
            c.Play(Enumerable.Range(0,c.Hand.Count).First(i=>c.Enhanced(i)));c.Play(0);
            Check(c.EnemyHp==51,"one enhanced copy");
            c.Sign(0,true);c.EndTurn();
            Check(Enumerable.Range(0,c.Hand.Count).First(i=>c.Enhanced(i))>=0,"persist upgrade");
            var d=new Combat(2,3,new[]{3},upgrade:3);
            d.Play(0,1);
            Check(d.Known.Count(k=>k>0)==2,"double inspection");
            var e=new Combat(2,3,relic:Combat.Glass,newspaper:true);
            Check(e.Known.Count(k=>k>0)==2,"newspaper");
            Check(GameManager.Stock(88).Distinct().Count()==3&&GameManager.Stock(88).SequenceEqual(GameManager.Stock(88)),"stock");
            var legacy=new Run{phase="Inside",step=4,route="Van"};
            legacy.Validate(legacy.id,0);
            Check(BattleManager.Start(legacy).Enemy==2&&legacy.Total==5,"legacy boss");
            Debug.Log("NIGHT_OK");
        }
    }
}
#endif
