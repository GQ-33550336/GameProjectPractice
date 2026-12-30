#if UNITY_EDITOR || !UNITY_5_3_OR_NEWER || RAINPOST_TESTS
using System;
using System.Linq;

namespace RainPost
{
    /// <summary>Deterministic v0.3 checks. No scene, player input or files required.</summary>
    public static class CombatTests
    {
        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("Combat: " + label);
        }

        static void Play(Combat c, int card, int target = -1)
        {
            Check(c.Play(c.Hand.IndexOf(card), target), Combat.Name(card) + ": " + c.Message);
        }

        static void Tutorial()
        {
            var original = Combat.StarterDeck;
            var c = new Combat(0, 214, original, tickets: 1);
            Check(c.Turn == 1 && c.Attack == 8 && c.Hp == 50 && c.EnemyHp == 32, "opening state");
            Check(c.Hand.SequenceEqual(new[] {1,1,2,3,5}) && c.DrawCount == 5, "opening cards");
            Check(c.Marks[0] == "医院邮戳" && c.Known.All(i => i == 0), "opening clue");
            Check(!c.EndTurn() && c.Message == "还差一份签收", "unsigned turn");
            Check(!c.Play(3) && !c.UseTicket(-1) && !c.Sign(3, false), "cancel before targeting");
            Check(c.Hand.Count == 5 && c.Tickets == 1 && c.Ap == 3 && c.DiscardCount == 0, "cancel cost");
            Check(c.Sign(1, false) && c.EnemyHp == 24 && c.SignedIndex == 1, "forwarding black");
            Check(!c.Sign(2, false) && !c.Play(3, 2) && !c.UseTicket(0), "signed locks");
            Play(c, 1); Play(c, 1); Play(c, 2);
            Check(c.EnemyHp == 12 && c.Shield == 5 && c.Ap == 0, "teaching actions");
            Check(c.EndTurn() && c.Hp == 47 && c.EnemyHp == 12 && c.Turn == 2, "47 / 12");
            Check(c.Ap == 3 && c.Shield == 0 && !c.Signed && !c.Inspected, "next turn reset");
            Play(c, 1); Play(c, 1);
            Check(c.Won && !c.Signed && !c.EndTurn() && c.Hp == 47, "win before signing");
            Check(original.SequenceEqual(Combat.StarterDeck), "permanent deck untouched");
        }

        static void Clues()
        {
            // Count all public-manifest orderings and check the truth and
            // usefulness of each stamp independently of the generator.
            int layouts = 0, clues = 0;
            foreach (Combat.Arrangement[] rows in Combat.Catalog)
            {
                Check(rows.Select(r => string.Join("", r.Items)).Distinct().Count() == rows.Length, "duplicates");
                foreach (Combat.Arrangement row in rows)
                {
                    layouts++;
                    Check(row.Stamps.Count > 0, "missing clue");
                    for (int stamp = 0; stamp < 8; stamp++)
                    {
                        Func<Combat.Arrangement, bool> valid = x =>
                            stamp < 3 ? x.Items[stamp] != Combat.Black :
                            stamp < 6 ? x.Items[stamp - 3] != Combat.Postcard :
                            x.Items.Skip(stamp - 6).Take(2).Count(p => p == Combat.Black) == 1;
                        bool include = valid(row) && rows.Any(x => !valid(x));
                        Check(row.Stamps.Contains(stamp) == include, "false, missing or vacuous stamp");
                        if (include) clues++;
                    }
                }
            }
            Check(layouts == 27 && clues == 111, "v0.3 catalogue");
            // Reference vector from 验证/推演.mjs for seed 214, station.
            var c = new Combat(1, 214, tickets: 3);
            Check(string.Join("", c.Hand) == "13522" && c.Marks[1] == "车站联单" &&
                  c.Marks[2] == "车站联单", "seeded opening");
            for (int i = 0; i < 3; i++) Check(c.UseTicket(i), "all tickets");
            Check(c.Known.SequenceEqual(new[] {4,1,3}) && !c.Play(1, 0) && c.Ap == 3, "known target");
            Check(c.Sign(0, true) && c.Ap == 4 && c.EndTurn(), "self star");
            Check(string.Join("", c.Hand) == "14211" && c.Marks[1] == "车站联单", "seeded second");
            Check(c.Sign(2, false) && c.Attack == 18 && c.EndTurn(), "forwarded star");
            Check(c.Attack == 10 && string.Join("", c.Hand) == "21413", "reshuffle and star reset");
        }

        static void Parcels()
        {
            // Seed 1 starts at the station with umbrella, black, black.
            var c = new Combat(1, 1, hp: 4, tickets: 1);
            Check(c.UseTicket(0) && c.Known[0] == Combat.Umbrella, "umbrella inspected");
            Check(c.Sign(0, true) && c.Shield == 7 && c.EndTurn() && c.Hp == 3, "umbrella saves life");
            c = new Combat(1, 1, hp: 4);
            Check(c.Sign(1, false) && c.EndTurn() && c.Done && !c.Won && c.Turn == 1, "enemy lethal");
            c = new Combat(1, 1, hp: 4);
            Check(c.Sign(1, true) && c.Done && !c.EndTurn() && c.Hp == 0, "self lethal");
            c = new Combat(1, 1, new[] {4,4});
            Play(c, 4);
            Check(c.Protected && c.Sign(2, true) && c.Shield == 3 && c.Hp == 50 && !c.Play(0), "refusal");
            Check(c.EndTurn() && c.Hp == 45 && !c.Protected, "refusal expires");
            c = new Combat(1, 1);
            Check(c.Sign(0, false) && c.NextShield == 7 && c.EnemyShield == 6, "delayed guard");
            Check(c.EndTurn() && c.EnemyShield == 7 && c.NextShield == 0, "guard applied once");
            Check(c.Sign(0, true) && c.EndTurn() && c.EnemyShield == 4, "guard cleared");
            c = new Combat(0, 8, hp: 48);
            Check(c.Sign(0, true) && c.Hp == 50 && !c.Inspected && c.Message.Contains("恢复 2 点"), "healing cap");
            c = new Combat(0, 8);
            Play(c, 1);
            Check(c.Sign(0, false) && c.EnemyHp == 32, "healing opponent");
        }

        static void CardsAndRelics()
        {
            var c = new Combat(1, 1, new[] {3,11,14}, tickets: 2);
            Play(c, 3, 0);
            Check(c.Inspected && c.Shield == 2 && c.Ap == 2, "inspection shield");
            Check(!c.UseTicket(0) && c.Tickets == 2 && !c.Play(c.Hand.IndexOf(14), 0), "duplicate inspection");
            Play(c, 11);
            Check(c.EnemyHp == 42 && c.EnemyShield == 0 && !c.Play(0, 2) && c.Ap == 1, "receipt and cost");
            Check(c.UseTicket(1) && c.Tickets == 1 && c.Ap == 1, "free inspection");
            c = new Combat(2, 1, new[] {11,14}, relic: Combat.Glass);
            Check(c.Inspected && c.Known.Count(x => x > 0) == 1, "magnifier");
            Play(c, 11); Play(c, 14, c.Known.IndexOf(0));
            Check(c.EnemyHp == 56 && c.Shield == 8 && c.Ap == 0, "free receipt and transparent bag");
            c = new Combat(2, 1, new[] {11,8}, relic: Combat.Coat);
            Play(c, 11); Play(c, 8);
            Check(c.EnemyHp == 61 && c.Shield == 15, "ordinary receipt and shelter");
            Check(c.Sign(1, false) && c.EndTurn() && c.Shield == 2, "coat refresh");
            c = new Combat(2, 1, relic: Combat.Pass);
            Check(c.Ap == 4 && c.Sign(1, false) && c.EndTurn() && c.Ap == 4, "pass first two turns");
            Check(c.Sign(2, false) && c.EndTurn() && c.Ap == 3, "pass expires");
            c = new Combat(1, 1, bonusShield: 5, bonusDraw: 1, bonusAp: 1);
            Check(c.Ap == 4 && c.Hand.Count == 6 && c.Shield == 5, "station bonus");
            Check(c.Sign(1, false) && c.EndTurn() && c.Ap == 3 && c.Hand.Count == 5 && c.Shield == 0,
                "station bonus once");

            c = new Combat(1, 1, new[] {5,9,10}, hp: 46);
            Play(c, 5); Play(c, 9); Play(c, 10);
            Check(c.Hp == 50 && c.ExileCount == 2 && c.Hand.Count == 0 && c.DiscardCount == 1,
                "exhausted piles and active draw card");
            Check(c.Sign(0, true) && c.EndTurn() && c.Hand.SequenceEqual(new[] {10}), "no exhausted returns");
            c = new Combat(1, 1, new[] {13,12,12});
            Check(!c.Play(c.Hand.IndexOf(13)), "night must wait");
            Play(c, 12);
            Check(c.Sign(0, true), "self with seal");
            Play(c, 12);
            Check(c.Shield == 20 && !c.Play(0), "seal timings and night lock");
            c = new Combat(1, 1, new[] {7,13});
            Play(c, 7);
            Check(c.EnemyHp == 34 && c.EnemyShield == 0, "double hit across guard");
            Check(c.Sign(1, false), "forward for night");
            Play(c, 13);
            Check(c.EnemyHp == 22 && c.Ap == 1, "night damage and price");
            c = new Combat(2, 1, new[] {7});
            Play(c, 7);
            Check(c.EnemyHp == 52, "unguarded hit");
            c = new Combat(2, 1, new[] {15}, hp: 16);
            Play(c, 15);
            Check(c.EnemyHp == 48, "ordinary finisher");
            c = new Combat(2, 1, new[] {15,15,7}, hp: 15, bonusAp: 5);
            Play(c, 15); Play(c, 15);
            Check(c.Sign(1, false) && c.EnemyHp == 6, "finisher at exactly 15 HP");
            Play(c, 7);
            Check(c.Won && c.EnemyHp == 0 && !c.EndTurn() && !c.PhasePending, "first hit lethal");
        }

        static void Boss()
        {
            var c = new Combat(2, 214, new[] {6,13,1,1});
            Check(c.Sign(0, false), "setup black");
            Play(c, 6); Play(c, 13);
            Check(c.EndTurn() && c.EnemyHp == 39 && c.EnemyShield == 6 && c.Attack == 9, "boss turn two");
            Play(c, 1); Play(c, 1);
            Check(c.EnemyHp == 33 && c.PhasePending && !c.Phase && c.Attack == 9, "threshold");
            Check(c.Sign(0, false) && c.EnemyHp == 39 && c.PhasePending, "postcard cannot undo threshold");
            Check(c.EndTurn() && c.Phase && !c.PhasePending && c.Attack == 18 &&
                  c.Contents.SequenceEqual(new[] {1,3,4}), "phase one umbrella");
            Check(c.Sign(0, true) && c.EndTurn() && c.Attack == 13 + Combat.PursuitAttack &&
                  c.Contents.SequenceEqual(new[] {1,1,4}), "phase two black");
            Check(c.Sign(0,true) && c.Countered && c.Attack==13,"self cancels pursuit");
            var night = new Combat(8,214);
            night.HitEnemy(60);
            night.DealNextTurn();
            Check(!night.GuardSkill && night.Attack==8+5+Combat.PursuitAttack,"night pursuit first");
            Check(night.Sign(0,true) && night.Attack==13 && night.EndTurn(),"night pursuit cancel");
            Check(night.GuardSkill && night.EnemyShield==Combat.SealGuard,"night seal");
            night.HitEnemy(2);
            Check(night.SealLeft==2 && night.EnemyShield==2,"partial seal");
            Check(night.Sign(0,false) && night.Countered && night.EnemyShield==0,"seal cancel");
            var seal = new Combat(2,214);
            seal.HitEnemy(33);
            seal.DealNextTurn();
            Check(seal.EnemyShield==6+Combat.SealGuard,"seal stacks with normal guard");
            seal.HitEnemy(Combat.SealGuard);
            Check(seal.SealLeft==0 && seal.EnemyShield==6,"seal absorbs first");
            Check(seal.Sign(0,false) && seal.EnemyShield==6,"broken seal preserves guard");
        }

        // Blind, repeatable stress inputs. Re-entering the same battle with
        // its original state must reproduce every hand, clue and reveal.
        static void Replay(int seed, int enemy)
        {
            int relic = enemy == 2 ? seed % 3 + 1 : 0;
            int[] deck = Combat.StarterDeck.Concat(new[] {6 + seed % 10, 6 + seed / 10 % 10}).ToArray();
            var a = new Combat(enemy, seed, deck, 50, 3, relic);
            var b = new Combat(enemy, seed, deck, 50, 3, relic);
            int actions = 0;
            while (!a.Done)
            {
                Check(++actions < 300, "non-terminating replay");
                Check(a.Hand.Count + a.ExileCount + a.DrawCount + a.DiscardCount == deck.Length, "lost card");
                Check(a.Turn == b.Turn && a.Hand.SequenceEqual(b.Hand) && a.Clue == b.Clue &&
                      a.Known.SequenceEqual(b.Known) && a.Manifest == b.Manifest && a.Attack == b.Attack &&
                      a.Hp == b.Hp && a.EnemyHp == b.EnemyHp && a.Ap == b.Ap && a.Ap >= 0, "divergent replay");
                int slot = (seed + a.Turn) % 3;
                bool self = (seed + a.Turn) % 4 == 0;
                int card = -1;
                for (int i = 0; i < a.Hand.Count; i++)
                    if (a.CardBlock(i) == "") { card = i; break; }
                int target = a.Known.IndexOf(0);
                if (card >= 0) Check(a.Play(card, target) && b.Play(card, target), "legal card rejected");
                else if (!a.Signed) Check(a.Sign(slot, self) && b.Sign(slot, self), "legal sign rejected");
                else Check(a.EndTurn() && b.EndTurn(), "legal end rejected");
            }
            Check(b.Done && a.Won == b.Won && a.Hp == b.Hp && a.EnemyHp == b.EnemyHp, "final state");
        }

        static void Integration052(){
            for(int who=0;who<3;who++){
                var profile=new CollectionData{stamps=50000};
                var random=new Random(52+who);
                int weapons=0,skins=0;
                for(int i=0;i<50000;i++){
                    int item=CollectionRules.Draw(profile,random,who).item;
                    if(item==0){Check(profile.pity<10,"pity");continue;}
                    if(item<5){Check(item==2+who,"weapon pool");weapons++;}
                    else {Check((item-5)%3==who && item<15,"skin pool");skins++;}
                }
                Check(weapons>0&&skins>0&&profile.stamps==0,"pool coverage");
            }
            for(int i=26;i<=33;i++)
                Check(Catalog.Cards.ContainsKey(i)&&Catalog.Rewards.Contains(i)==(i<=30)&&Catalog.CanBoost(i),"extra "+i);
            var run=NightRoute.Start(52,RunMode.Challenge,true);
            Check(Market.Price(run,-26)==45&&Combat.Cost(26)==1&&Combat.Cost(28)==1&&Combat.Cost(29)==2&&Combat.Cost(30)==1,"shop costs");
            Check(Market.RemovalCost(run,30)==50&&Market.RemovalCost(run,21)==40,"removal");
            for(int seed=0;seed<64;seed++){
                run.seed=seed;
                Check(Market.Stock(run).All(code=>code>=-30),"shop legacy");
            }
            var actual=new Combat(1,52,new[]{26,27,28,29,30},bonusAp:5);
            Play(actual,27); Play(actual,26);
            Check(actual.Bleed==9&&actual.Ap==6,"played bleed cards");
            Play(actual,29);Play(actual,30);
            Check(actual.Ripostes==1&&actual.Thorns==2&&actual.Shield>=7,"played reaction cards");
            Play(actual,28);Check(actual.Bleed==0&&actual.Ap==2,"played burst");
            var b=new Combat(0,214);
            void Use(int id)=>CardEffects.Execute(Catalog.Cards[id],b,-1);
            Use(26);Use(27);
            Check(b.EnemyHp==26&&b.Bleed==9,"bleed stacks");
            Use(28);Check(b.EnemyHp==3&&b.Bleed==0,"burst");
            b=new Combat(0,214);Use(27);b.Sign(1,false);b.EndTurn();
            Check(b.Bleed==4&&b.EnemyHp==18,"bleed tick");
            b=new Combat(0,214);Use(29);Use(30);b.Sign(1,false);b.EndTurn();
            Check(b.Hp==50&&b.EnemyHp==18&&b.Ripostes==0&&b.Thorns==2,"riposte priority");
            b=new Combat(0,214);Use(30);b.Sign(1,false);b.EndTurn();
            Check(b.Hp==45&&b.EnemyHp==19&&b.Thorns==1,"thorns");
            b=new Combat(0,214,bonusShield:10);Use(29);Use(30);b.Sign(1,false);b.EndTurn();
            Check(b.Hp==50&&b.Ripostes==1&&b.Thorns==2,"shield preserves charges");
            b=new Combat(0,214);Use(28);
            Check(b.EnemyHp==27,"burst without bleed");
            b=new Combat(8,214,new[]{29,30,18,19,24},trip:new Journey());
            Play(b,29);Play(b,30);b.Sign(0,false);
            int hp=b.Hp,loss=b.EndTurnLoss;
            Check(loss==b.EndTurnLoss&&b.Hp==hp&&b.Shield==7&&b.Ripostes==1,"preview is pure");
            b.ResolveStrike();
            Check(b.Hp==hp-loss&&loss>=4&&b.Ripostes==0,"mail and retaliation forecast");
            b=new Combat(8,9,new[]{29},trip:new Journey());
            Play(b,29);b.Sign(0,false);b.Attack=18;
            Check(b.EndTurnLoss==7,"large strike exceeds riposte");
            b.ResolveStrike();Check(b.Hp==43,"riposte cap");
        }

        public static string Run()
        {

            Integration052();
            Tutorial();
            Clues();
            Parcels();
            CardsAndRelics();
            Boss();
            for (int seed = 0; seed < 128; seed++)
                for (int enemy = 0; enemy < 3; enemy++) Replay(seed, enemy);
            return "Combat OK: 47/12, 27 layouts, 111 clues, 15 cards, 3 relics, boss and 384 replay pairs.";
        }

#if RAINPOST_COMBAT_STANDALONE
        public static void Main() => Console.WriteLine(Run());
#endif
    }
}
#endif
