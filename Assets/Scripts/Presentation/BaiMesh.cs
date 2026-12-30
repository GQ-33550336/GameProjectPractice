using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Mathf;

namespace RainPost {
    // Bind-space coordinates use the source drawing's downward Y axis.
    sealed class BaiSkeleton {
        internal enum Bone { Root,Chest,Neck,Strand,Hair,Tip,Hem,Shoulder,Elbow,Wrist,Paper,Reach,Parcel }
        static float Weight(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
        internal struct Joint {
            public Vector3 position;
            public Vector2 uv;
            public Bone a,b;
            public float mix;
            public Joint(float x,float y,float u,float v,Bone part,BaiSuit suit){
                position=new Vector3(x,y);uv=new Vector2(u,1-v);
                a=b=part;mix=0;
                if(suit!=null){
                    // Adjacent sleeve pieces share the same weights at the seam.
                    if(part==Bone.Shoulder||part==Bone.Elbow||part==Bone.Wrist){
                        if(suit.Sorting){
                            if(y<448&&part==Bone.Shoulder){a=Bone.Chest;b=Bone.Shoulder;mix=Weight(410,448,y);}
                            else if(x<259){a=Bone.Shoulder;b=Bone.Elbow;mix=Weight(219,259,x);}
                            else {a=Bone.Elbow;b=Bone.Wrist;mix=Weight(259,304,x);}
                        }else{
                            float e=suit.elbow.y,w=suit.wrist.y;
                            if(y<e-16){a=Bone.Chest;b=Bone.Shoulder;mix=Weight(suit.shoulder.y+6,e-16,y);}
                            else if(y<(e+w)/2){a=Bone.Shoulder;b=Bone.Elbow;mix=Weight(e-16,(e+w)/2,y);}
                            else {a=Bone.Elbow;b=Bone.Wrist;mix=Weight((e+w)/2,w+12,y);}
                        }
                        return;
                    }
                    if(part==Bone.Reach){
                        a=Bone.Chest;b=Bone.Reach;mix=Weight(608,661,x);
                        if(x>661){a=Bone.Reach;b=Bone.Parcel;mix=Weight(661,717,x);}
                        return;
                    }
                    if(part==Bone.Strand){
                        float end=suit.name=="rain"||suit.name=="xmas"?332:291;
                        a=Bone.Neck;mix=Weight(end-58,end,y);return;
                    }
                    if(part==Bone.Hair){
                        a=Bone.Chest;b=Bone.Root;mix=Weight(458,595,y);
                        if(y>=595){a=Bone.Root;b=Bone.Hem;mix=Weight(598,795,y)*Weight(1020,840,y);}
                        if(y<458){
                            float free=Weight(458,383,y);
                            a=Bone.Chest;b=Bone.Hair;mix=Weight(750,960,x)*free;
                        }
                        return;
                    }
                }
                // The original tail cutout includes a sliver of the coat below the
                // curls. Keep that corner on the same weights as the adjacent hem.
                if(part==Bone.Hair&&y>=636&&x<=806)part=Bone.Hem;
                switch(part){
                    case Bone.Chest:
                    case Bone.Hem:
                        a=Bone.Chest;b=Bone.Root;mix=Weight(458,595,y);
                        if(y>=595){a=Bone.Root;b=Bone.Hem;mix=Weight(598,795,y)*Weight(1020,840,y);}
                        break;
                    case Bone.Hair:
                        a=Bone.Chest;b=Bone.Hair;mix=Weight(746,860,x);
                        if(x>860){a=Bone.Hair;b=Bone.Tip;mix=Weight(860,990,x);}
                        break;
                    case Bone.Strand:
                        a=Bone.Neck;mix=Weight(253,313,y);break;
                    case Bone.Shoulder:
                    case Bone.Elbow:
                    case Bone.Wrist:
                        if(y<442){a=Bone.Chest;b=Bone.Shoulder;mix=Weight(414,442,y);}
                        else if(y<480){a=Bone.Shoulder;b=Bone.Elbow;mix=Weight(442,479,y)*Weight(369,396,x);if(y>463)mix=Lerp(mix,1,Weight(463,479,y));}
                        else {a=Bone.Elbow;b=Bone.Wrist;mix=Weight(480,521,y);}
                        break;
                }
            }
        }
        internal sealed class Layer {
            public readonly Texture2D texture;
            public readonly string path;
            public readonly int columns,rows;
            public readonly Joint[] points;
            public Layer(BaiLayout layout,string name,Bone part,int step=12,BaiSuit suit=null){
                path="PostalRig/Bai/"+name;
                texture=Ink.Tex(path);
                var offset=layout.Read(name,texture);
                if(offset.width==0){texture=null;return;}
                int left=offset.x,top=offset.y;
                columns=CeilToInt(texture.width/(float)step);
                rows=CeilToInt(texture.height/(float)step);
                points=new Joint[(columns+1)*(rows+1)];
                for(int j=0,k=0;j<=rows;j++)for(int i=0;i<=columns;i++){
                    float u=(float)i/columns,v=(float)j/rows;
                    points[k++]=new Joint(left+texture.width*u,top+texture.height*v,u,v,part,suit);
                }
            }
        }
        readonly Layer[] layers;
        readonly Texture2D head;
        readonly string headPath;
        readonly Vector4 crop;
        public Texture2D Head=>head;
        readonly BaiSuit suit;
        public BaiSkeleton(BaiSuit profile=null){
            suit=profile;
            var dir=suit==null?"":suit.name+"/";
            headPath="PostalRig/Bai/"+dir+"Head";
            var file=Resources.Load<TextAsset>("PostalRig/Bai/"+dir+"Layout");
            if(!file)return;
            var layout=JsonUtility.FromJson<BaiLayout>(file.text);
            head=Ink.Tex(headPath);
            var origin=layout.Read(dir+"Head",head);
            if(origin.width==0){head=null;return;}
            crop=new Vector4(origin.x,origin.y,origin.width,origin.height);
            if(suit!=null){
                var parts=new System.Collections.Generic.List<Layer>{
                    new Layer(layout,dir+"Hair",Bone.Hair,12,suit),
                    new Layer(layout,dir+"Hem",Bone.Hem,24,suit),
                    new Layer(layout,dir+"Body",Bone.Chest,16,suit),
                    new Layer(layout,dir+"Lock",Bone.Strand,6,suit),
                    new Layer(layout,dir+"Upper",Bone.Shoulder,4,suit),
                    new Layer(layout,dir+"Cuff",Bone.Elbow,4,suit),
                    new Layer(layout,dir+"Palm",Bone.Wrist,4,suit),
                    new Layer(layout,dir+"Letter",Bone.Paper,400,suit),
                    new Layer(layout,dir+"Thumb",Bone.Wrist,4,suit)
                };
                if(suit.Sorting){
                    parts.Add(new Layer(layout,dir+"Reach",Bone.Reach,4,suit));
                    parts.Add(new Layer(layout,dir+"Parcel",Bone.Parcel,300,suit));
                }
                layers=parts.ToArray();
                return;
            }
            layers=new Layer[]{
            new Layer(layout,"Hair",Bone.Hair,16),
            new Layer(layout,"Hem",Bone.Hem,24),
            new Layer(layout,"Body",Bone.Chest,16),
            new Layer(layout,"Lock",Bone.Strand,6),
            new Layer(layout,"Upper",Bone.Shoulder,4),
            new Layer(layout,"Cuff",Bone.Elbow,4),
            new Layer(layout,"Palm",Bone.Wrist,4),
            new Layer(layout,"Letter",Bone.Paper,256),
            new Layer(layout,"Thumb",Bone.Wrist,64)
            };
        }
        readonly Matrix4x4[] world=new Matrix4x4[(int)Bone.Parcel+1];
        public bool Ready {
            get {
                if(!head)return false;
                foreach(var layer in layers)if(!layer.texture)return false;
                return true;
            }
        }
        float tilt;
        void Rotate(Bone part,Bone parent,float x,float y,float angle,float dy=0){
            var p=new Vector3(x,y);
            world[(int)part]=world[(int)parent]*Matrix4x4.TRS(p+Vector3.up*dy,Quaternion.Euler(0,0,angle),Vector3.one)*Matrix4x4.Translate(-p);
        }
        // Anticipation, presentation, wrist settle and return. Sample each chain
        // at a small offset so the envelope trails the shoulder.
        static readonly AnimationCurve delivery=new AnimationCurve(
            new Keyframe(0,0),new Keyframe(.12f,-.085f),
            new Keyframe(.38f,.62f,2.9f,2.9f),new Keyframe(.61f,1.08f),
            new Keyframe(.83f,.96f),new Keyframe(1.02f,1),
            new Keyframe(1.34f,.54f,-2.35f,-2.35f),new Keyframe(1.63f,-.035f),
            new Keyframe(1.8f,0));
        static float Lift(float t)=>t<=0||t>=1.8f?0:delivery.Evaluate(t);
        public void Pose(float t,float age,float breath,Vector4 neck){
            world[0]=Matrix4x4.identity;
            float offer=Lift(age);
            float glance=Sin(t*1.13f-.4f)*.92f+Sin(t*.61f)*.36f;
            float lean=.68f*Sin(t*.97f)+1.14f*offer;
            tilt=lean+glance+(suit?.head??3.35f)*Lift(age+.09f)-1.25f*Lift(age-.36f);
            Rotate(Bone.Chest,Bone.Root,495,558,lean,-6.5f*breath-4*offer);
            Rotate(Bone.Neck,Bone.Chest,neck.x,neck.y,tilt-lean);
            Rotate(Bone.Strand,Bone.Neck,411,246,2.6f*Sin(1.7f*t)-4*Lift(age-.13f));
            Rotate(Bone.Hair,Bone.Chest,720,368,2.1f*Sin(1.36f*t-.8f)+3*Lift(age-.1f));
            Rotate(Bone.Tip,Bone.Hair,852,406,3.1f*Sin(1.36f*t-1.5f)+3*Lift(age-.19f));
            Rotate(Bone.Hem,Bone.Root,496,605,.94f*Sin(1.28f*t-.9f)+.72f*Lift(age-.18f));
            if(suit!=null){
                Rotate(Bone.Strand,Bone.Neck,neck.x-74,neck.y-18,1.1f*Sin(1.74f*t)-1.6f*Lift(age-.12f));
                float time=age-(suit.name=="xmas"?.04f:0);
                Rotate(Bone.Shoulder,Bone.Chest,suit.shoulder.x,suit.shoulder.y,suit.lift*Lift(time)+.35f*breath);
                Rotate(Bone.Elbow,Bone.Shoulder,suit.elbow.x,suit.elbow.y,suit.bend*Lift(time-.04f));
                Rotate(Bone.Wrist,Bone.Elbow,suit.wrist.x,suit.wrist.y,suit.counter*Lift(time-.09f));
                Rotate(Bone.Paper,Bone.Wrist,suit.grip.x,suit.grip.y,
                    (suit.Sorting?1:-4)*Lift(time-.14f)+.28f*Sin(t*1.32f));
                if(suit.Sorting){
                    Rotate(Bone.Reach,Bone.Chest,609,502,-3*Lift(age-.08f));
                    Rotate(Bone.Parcel,Bone.Reach,734,452,2.4f*Lift(age-.14f));
                }
                return;
            }
            Rotate(Bone.Shoulder,Bone.Chest,440,408,13*offer+1.4f*breath);
            Rotate(Bone.Elbow,Bone.Shoulder,419,461,25*Lift(age-.06f)+1.6f*Sin(1.29f*t-.38f));
            Rotate(Bone.Wrist,Bone.Elbow,408,502,-20*Lift(age-.11f)-1.4f*breath);
            Rotate(Bone.Paper,Bone.Wrist,389,560,-7*Lift(age-.16f)+1.1f*Sin(1.3f*t-.65f));
        }
        public void Draw(Rect rect,float alpha,Vector4 neck,Vector4 left,Vector4 right,Vector4 mouth,Vector4 face){
            Ink.KeepArt(headPath);
            foreach(var layer in layers){
                Ink.KeepArt(layer.path);
                Ink.Node<BaiMesh>(rect,Ink.Fade(Color.white,alpha)).Bind(layer,world);
                if(layer==layers[2]){
                    float scale=rect.width/1024;
                    var r=new Rect(0,0,crop.z*scale,crop.w*scale);
                    var pivot=new Vector3(crop.x+crop.z*.5f,crop.y+crop.w*.5f);
                    r.center=rect.position+(Vector2)world[(int)Bone.Neck].MultiplyPoint3x4(pivot)*scale;
                    Ink.MenuBody(head,r,alpha,neck,left,right,mouth,new Vector4(suit?.name=="xmas"?2:1,0,0,0),face,crop,tilt);
                }
            }
        }
    }
    sealed class BaiMesh:MaskableGraphic {
        BaiSkeleton.Layer layer;
        Matrix4x4[] world;
        public override Texture mainTexture=>layer?.texture;
        public void Bind(BaiSkeleton.Layer data,Matrix4x4[] transforms){
            if(layer!=data){layer=data;SetMaterialDirty();}
            world=transforms;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper vh){
            vh.Clear();
            if(layer==null)return;
            float scale=rectTransform.rect.width/1024;
            Color32 tint=color;
            foreach(var p in layer.points){
                var a=world[(int)p.a].MultiplyPoint3x4(p.position);
                var b=world[(int)p.b].MultiplyPoint3x4(p.position);
                var v=Vector3.LerpUnclamped(a,b,p.mix);
                vh.AddVert(new Vector3((v.x-512)*scale,(768-v.y)*scale),tint,p.uv);
            }
            int stride=layer.columns+1;
            for(int j=0;j<layer.rows;j++)for(int i=0;i<layer.columns;i++){
                int n=j*stride+i;
                vh.AddTriangle(n,n+1,n+stride);
                vh.AddTriangle(n+1,n+stride+1,n+stride);
            }
        }
    }
}
