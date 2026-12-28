using System;using System.Linq;using System.Collections.Generic;using RainPost;
class Sim{
static void Setup(){Catalog.Install(new[]{new CardData{id=1,title="加急投递",cost=1,reward=false,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Damage",amount=6}}},
new CardData{id=2,title="防水包装",cost=1,reward=false,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Shield",amount=5}}},
new CardData{id=3,title="透视邮戳",cost=1,reward=false,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Inspect",amount=0},new EffectData{kind="Shield",amount=2}}},
new CardData{id=4,title="拒绝签收",cost=1,reward=false,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Protect",amount=3}}},
new CardData{id=5,title="补寄",cost=0,reward=false,requiresForward=false,exhaust=true,effects=new[]{new EffectData{kind="Draw",amount=1}}},
new CardData{id=6,title="超重包裹",cost=2,reward=true,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Damage",amount=15}}},
new CardData{id=7,title="双份快件",cost=2,reward=true,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Double",amount=7}}},
new CardData{id=8,title="雨棚",cost=2,reward=true,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Shield",amount=13}}},
new CardData{id=9,title="沿途补给",cost=1,reward=true,requiresForward=false,exhaust=true,effects=new[]{new EffectData{kind="Heal",amount=4}}},
new CardData{id=10,title="分拣加班",cost=1,reward=true,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Draw",amount=2}}},
new CardData{id=11,title="已读回执",cost=1,reward=true,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Read",amount=5}}},
new CardData{id=12,title="防拆封条",cost=1,reward=true,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Seal",amount=4}}},
new CardData{id=13,title="夜间派送",cost=0,reward=true,requiresForward=true,exhaust=false,effects=new[]{new EffectData{kind="Damage",amount=4}}},
new CardData{id=14,title="透明信袋",cost=2,reward=true,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Inspect",amount=0},new EffectData{kind="Shield",amount=8}}},
new CardData{id=15,title="雨停之前",cost=3,reward=true,requiresForward=false,exhaust=false,effects=new[]{new EffectData{kind="Last",amount=18}}}}.Concat(ExtraCards.Build()).Concat(NightData.Mail()).ToArray(),new[]{new EnemyData{title="夏弥",hp=32,threshold=0,extraAttack=0,turns=new[]{new Intent{attack=8,guard=0},new Intent{attack=6,guard=0},new Intent{attack=10,guard=0}},manifests=new int[]{0,1},secondPhase=new int[]{}},
new EnemyData{title="失控验票机",hp=46,threshold=0,extraAttack=0,turns=new[]{new Intent{attack=8,guard=6},new Intent{attack=14,guard=0},new Intent{attack=10,guard=4}},manifests=new int[]{2,3},secondPhase=new int[]{}},
new EnemyData{title="弥生",hp=66,threshold=33,extraAttack=2,turns=new[]{new Intent{attack=11,guard=0},new Intent{attack=9,guard=6},new Intent{attack=16,guard=0}},manifests=new int[]{4},secondPhase=new int[]{2,5}}}.Concat(NightData.Monsters()).ToArray(),new[]{new RelicData(),new RelicData(),new RelicData()},new[]{new EventData()});}
static bool Play(Combat f,int id,int target=-1){int i=f.Hand.IndexOf(id);return i>=0&&f.CardBlock(i)==""&&f.Play(i,target);}
static void Turn(Combat f,bool log=false){
if(log)Console.WriteLine($"T{f.Turn} hp{f.Hp} enemy{f.EnemyHp}+{f.EnemyShield} atk{f.Attack} {f.Manifest} {f.Clue} hand {string.Join(",",f.Hand.Select(Combat.Name))}");
Play(f,5);
int slot=0;
if(f.Clue.Contains("没有黑色信封")&&f.Contents.Count(x=>x==1)==2)slot=f.Marks[0]=="医院邮戳"?1:0;
else{
int scan=f.Marks[0]=="医院邮戳"?1:0;
if(!f.UseTicket(scan))Play(f,3,scan);
slot=scan;
if(f.Known[slot]==0&&f.Hand.Contains(4)&&!f.Hand.Contains(13))Play(f,4);
}
bool self=f.Known[slot]>1||f.Known[slot]==0&&f.Protected;
if(!f.Done)f.Sign(slot,self);
if(log)Console.WriteLine("  "+(slot+1)+" "+f.Message);
for(int k=0;k<16&&!f.Done;k++){
int risk=f.Attack-f.Shield;
if(Play(f,5)||Play(f,13)||Play(f,26)||Play(f,27)||f.Bleed>=3&&Play(f,28))continue;
if(f.EnemyHp+f.EnemyShield<=6&&Play(f,1))continue;
if(risk>0&&f.Ripostes==0&&Play(f,29))continue;
if(f.Thorns==0&&Play(f,30))continue;
if(risk>0&&f.Ripostes==0&&(Play(f,8)||Play(f,2)))continue;
if(Play(f,6)||Play(f,1)||Play(f,28))continue;
break;
}
if(log)Console.WriteLine($"  end hp{f.Hp}+{f.Shield} enemy{f.EnemyHp} ap{f.Ap} {f.Message}");
if(!f.Done)f.EndTurn();
}
static void Main(){Setup();
foreach(int enemy in new[]{3,0,1,9,2,8}){
foreach(int card in new[]{0,6,8,26,27,28,29,30,2728}){
int won=0,hp=0,turns=0;
for(int seed=0;seed<400;seed++){
var deck=Combat.StarterDeck.ToList();if(card==2728)deck.AddRange(new[]{27,28});else if(card!=0)deck.Add(card);
var f=new Combat(enemy,seed,deck,hp:35,trip:new Journey{mode=enemy==8?RunMode.Challenge:RunMode.Story,collection=new CollectionData()});
while(!f.Done&&f.Turn<=35)Turn(f,seed==17&&enemy==2&&card==28);
if(f.Won)won++;hp+=f.Hp;turns+=f.Turn;
}
Console.WriteLine($"{enemy} {card} win {won/4.0:F1}% hp {hp/400.0:F1} turns {turns/400.0:F1}");
}}}}
