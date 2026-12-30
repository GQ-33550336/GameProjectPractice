using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
    // Local coordinates use a 96-unit square. The same emblems work in a small bag slot.
    static class StockArt {
        static readonly Color Brass=Hex("ddaa63"),Pearl=Hex("fff0c9"),Shadow=Hex("11182c"),Blue=Hex("5899ba"),Wine=Hex("bd4959");
        public const int FlowerCharm=15,Newspaper=16,WarehouseKey=17;
        public static void Draw(int id,float x,float y){
            void B(float a,float b,float w,float h,Color c,float r=4)=>Box(x+a,y+b,w,h,c,r);
            void L(float a,float b,float c,float d,float w,Color tint)=>Line(x+a,y+b,x+c,y+d,w,tint);
            void D(float a,float b,float r,Color c)=>B(a-r,b-r,r*2,r*2,c,r);
            void S(float a,float b,float r,Color c)=>Star(x+a,y+b,r,c);
            void I(string name,int a,int b,int size,Color c)=>Icon(name,x+a,y+b,size,c);
            D(48,48,46,Fade(Brass,.08f));D(48,48,40,Fade(Blue,.15f));
            S(8,39,4,Pearl);S(87,69,5,Gold);S(78,16,3,Paper);
            B(19,83,58,6,Fade(Shadow,.84f));
            switch(id){
                case 0:case 2:
                    var tint=id==0?Wine:Blue;
                    B(25,13,46,72,Brass,10);B(27,15,42,66,tint,9);
                    B(24,12,48,6,Pearl);B(24,78,48,6,Pearl);
                    L(32,21,32,70,4,Fade(Paper,.38f));
                    D(48,48,18,Pearl);I(id==0?"moon":"bolt",35,35,26,tint);
                    break;
                case 1:
                    I("coat",10,11,76,Gold);I("umbrella",30,33,36,Paper);break;
                case 3:
                    L(56,55,80,81,14,Brass);L(56,55,80,81,8,Wine);
                    D(40,38,31,Brass);D(40,38,27,Pearl);D(40,38,24,Blue);
                    S(43,42,15,Jade);D(30,29,6,Paper);break;
                case 4:
                    B(19,13,58,70,Pearl);B(24,18,48,60,Wine);
                    for(int i=0;i<6;i++){D(19,18+i*12,3,Night);D(77,18+i*12,3,Night);}
                    I("mail",29,27,38,Pearl);L(32,68,64,68,3,Gold);break;
                case 5:case 6:
                    B(37,13,22,32,Pearl);B(34,9,28,12,Brass);
                    D(48,58,29,Pearl);D(48,58,25,id==5?Blue:Jade);D(37,45,6,Paper);
                    S(51,61,15,Paper);break;
                case 7:
                    B(31,16,34,22,Brass);B(36,21,24,15,Shadow);
                    B(9,29,78,49,Pearl,9);B(11,33,74,42,Wine,7);
                    B(43,39,10,31,Paper);B(33,49,30,10,Paper);break;
                case 8:
                    D(48,12,10,Brass);D(48,12,6,Night);D(48,53,34,Brass);
                    D(48,53,30,Pearl);D(48,53,26,Night);
                    L(48,53,48,33,3,Gold);L(48,53,64,59,4,Gold);D(48,53,4,Paper);break;
                case 9:
                    D(48,26,19,Brass);D(48,23,15,Wine);B(36,35,24,24,Brass);
                    B(15,54,66,18,Brass,8);B(15,69,66,8,Pearl);S(48,23,10,Gold);break;
                case 10:
                    B(19,29,60,54,Blue,12);B(15,22,66,36,Brass,10);
                    B(17,22,62,30,Blue,8);I("mail",32,21,32,Pearl);B(42,49,12,17,Gold);break;
                case 11:
                    L(32,39,69,6,3,Pearl);B(9,29,78,50,Brass,8);B(14,34,68,40,Shadow);
                    D(35,54,17,Blue);D(35,54,10,Night);D(66,44,6,Gold);D(66,63,6,Wine);break;
                case 12:
                    L(15,11,48,53,3,Brass);L(81,11,48,53,3,Brass);S(48,59,30,Gold);S(48,59,19,Jade);break;
                case 13:
                    D(48,14,10,Brass);D(48,14,6,Night);
                    L(25,49,21,22,13,Brass);L(70,49,75,22,13,Brass);
                    D(48,52,32,Brass);D(48,52,29,Shadow);D(36,49,5,Gold);D(60,49,5,Gold);S(48,60,5,Paper);break;
                case WarehouseKey:
                    L(58,37,23,72,10,Brass);L(32,62,42,72,7,Gold);
                    L(24,70,34,80,7,Gold);D(62,33,20,Gold);D(62,33,12,Shadow);
                    S(62,33,7,Pearl);break;
                case FlowerCharm:
                    L(34,80,48,54,7,Wine);L(62,80,48,54,7,Wine);
                    D(48,18,11,Brass);D(48,18,7,Night);
                    B(23,21,50,51,Brass,11);B(26,24,44,45,Shadow,9);
                    D(48,34,8,Jade);D(59,42,8,Jade);D(55,55,8,Jade);
                    D(41,55,8,Jade);D(37,42,8,Jade);D(48,46,7,Gold);S(48,46,5,Pearl);break;
                case Newspaper:
                    B(12,25,73,54,Brass,6);B(17,18,66,58,Pearl,4);
                    B(23,24,54,8,Shadow,1);B(23,37,25,21,Blue,2);S(35,47,7,Pearl);
                    for(int i=0;i<4;i++)B(52,37+i*6,25,3,Brass,1);
                    B(23,62,54,3,Shadow,1);B(23,68,42,3,Brass,1);break;
                case 14:
                    B(8,25,80,46,Pearl);B(12,29,72,38,Blue);
                    D(9,48,7,Night);D(87,48,7,Night);I("train",24,33,30,Pearl);
                    for(int i=0;i<4;i++)B(62,31+i*9,3,5,Gold);break;
            }
        }
    }
}
