#if UNITY_EDITOR || RAINPOST_TESTS
using System;
using System.Linq;
using UnityEngine;
namespace RainPost {
    static class NightTests {
        static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
        static void EnemySkills(){
            Combat Fight(int id)=>new Combat(id,17,hp:150,trip:new Journey{max=150,mode=RunMode.Challenge});
            void Next(Combat f){Check(f.Sign(0,true)&&f.EndTurn(),"skill turn "+f.Enemy);}
            var names=new System.Collections.Generic.HashSet<string>();
            for(int i=0;i<Catalog.Enemies.Count;i++){
                var f=Fight(i);
                Check(names.Add(f.SkillName)&&f.SkillEffect.Length>0,"skill data "+i);
                int attack=f.Attack,guard=f.EnemyShield;
                string tooltip=f.SkillMail+f.SkillStatus;
                Check(attack==f.Attack&&guard==f.EnemyShield&&tooltip.Length>0,"skill read");
                switch(i){
                    case 0:Next(f);Check(f.Attack==8,"XiaMi reply");break;
                    case 1:Next(f);Check(f.EnemyShield==3,"inspector guard");break;
                    case 2:case 8:
                        for(int k=0;k<(i==2?2:4);k++){
                            f.Trip.items.Add(6);Check(f.UseItem(0),"phase damage");
                        }
                        Next(f);
                        Check(f.Phase&&f.EnemyShield==10+f.SealLeft&&f.GuardSkill==(i==2),"phase start "+i);
                        Next(f);
                        Check(f.EnemyShield==(i==2?0:3)+f.SealLeft&&f.GuardSkill==(i==8),"phase repeat "+i);
                        int before=f.EnemyShield,attackBefore=f.Attack;
                        Check(f.Sign(0,!f.GuardSkill)&&f.Countered&&f.SealLeft==0,"counter phase "+i);
                        Check(i==8?f.EnemyShield<=before-Combat.SealGuard:f.Attack==attackBefore-Combat.PursuitAttack,"remove only phase bonus "+i);
                        break;
                    case 3:Next(f);Next(f);Check(f.Injected==18&&f.EnemyShield==2,"recycle");break;
                    case 4:Check(attack==10,"dive");Next(f);Check(f.Attack==8,"dive expires");break;
                    case 5:f.Trip.items.Add(6);f.UseItem(0);Next(f);Check(f.EnemyHp==21&&f.Attack==7,"heal");break;
                    case 6:Next(f);Next(f);Check(f.Hand.Contains(20)&&f.EnemyShield==4,"seal");break;
                    case 7:Next(f);Next(f);Check(f.Attack==21,"charge");break;
                    case 9:Next(f);Check(f.EnemyShield==3,"silent echo");break;
                }
            }
            Debug.Log("ENEMY_SKILLS_OK "+names.Count);
        }
        public static void Run(){
            EnemySkills();
            var a=new Combat(StoryRoute.Mirror,20,new[]{1,2});
            Check(a.EnemyHp==48&&a.Attack==6,"base mirror");
            a.Play(a.Hand.IndexOf(1));a.Play(0);a.Sign(0,true);a.EndTurn();
            Check(a.EnemyShield==5&&a.Attack==6,"last defense");
            a.Play(a.Hand.IndexOf(1));a.Sign(0,true);a.EndTurn();
            Check(a.Attack==12,"attack echo");
            var b=new Combat(StoryRoute.Mirror,10,new[]{3});
            b.Play(0,0);b.Sign(0,true);b.EndTurn();
            Check(b.Marks.All(s=>s=="模糊邮戳"),"hidden stamp");
            b.Sign(0,true);b.EndTurn();
            Check(!b.Marks.Contains("模糊邮戳"),"clear echo");
            var c=new Combat(2,1,new[]{1,1},trip:new Journey{upgraded={0}});
            c.Play(Enumerable.Range(0,c.Hand.Count).First(i=>c.Enhanced(i)));c.Play(0);
            Check(c.EnemyHp==51,"one enhanced copy");
            c.Sign(0,true);c.EndTurn();
            Check(Enumerable.Range(0,c.Hand.Count).First(i=>c.Enhanced(i))>=0,"persist upgrade");
            var d=new Combat(2,3,new[]{3},trip:new Journey{upgraded={0}});
            d.Play(0,1);
            Check(d.Known.Count(k=>k>0)==2,"double inspection");
            var e=new Combat(2,3,relic:Combat.Glass,trip:new Journey{newspaper=true});
            Check(e.Known.Count(k=>k>0)==2,"newspaper");
            var legacy=new Run{phase="Inside",step=4,route="Van"};
            legacy.Validate(legacy.id,0);
            Check(BattleManager.Start(legacy).Enemy==2&&legacy.Total==5,"legacy boss");
            Debug.Log("NIGHT_OK");
        }
    }
}
#endif
