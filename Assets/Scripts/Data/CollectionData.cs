using System;
namespace RainPost {
    [Serializable]
    public sealed class CollectionData {
        public int revision, stamps=10, pages, pity, weapons, skins, wearing;
        public int[] levels={1,1,1};
        public bool OwnsWeapon(int i)=>(weapons&(1<<i))!=0;
        public bool OwnsSkin(int i)=>(skins&(1<<i))!=0;
        public int Equipped(int who){
            for(int i=who;i<NightData.Outfits.Length;i+=3)
                if(OwnsSkin(i)&&(wearing&(1<<i))!=0)return i;
            return -1;
        }
        public bool Dressed(int i)=>Equipped(i)>=0;
        public CollectionData Copy(){
            var c=(CollectionData)MemberwiseClone();
            c.levels=(int[])levels.Clone();
            return c;
        }
    }
}
