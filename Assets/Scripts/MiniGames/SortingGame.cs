using System;
namespace RainPost
{
    public sealed class SortingGame : SideGame
    {
        public SortingGame(int seed) : base(seed, 220, 155, 80, 5, 10) => NewParcel(0);
        public override string Stats => $"正确 {Correct}　错件 {Wrong}　超时 {Timeout}　最高连对 {BestCombo}";
        internal const double FeedbackLength = .35;
        internal bool waiting, returned, firstReturn, returnSeen;
        internal int stageTwo, stageThree, parcel, receiver, sender, lastWindow;
        internal string receiverId, senderId;
        internal double parcelAt, parcelLimit, feedbackUntil;
        internal int Target => returned ? sender : receiver;

        void NewParcel(double at)
        {
            parcel++;
            parcelAt = at;
            waiting = false;
            if (at + Epsilon < 10)
            {
                returned = false;
                parcelLimit = 3;
            }
            else if (at + Epsilon < 20)
            {
                returned = ++stageTwo % 3 == 0;
                parcelLimit = 2.5;
            }
            else
            {
                returned = ++stageThree % 2 == 1;
                parcelLimit = 2;
            }
            receiver = rng.Next(3);
            sender = returned ? (receiver + 1 + rng.Next(2)) % 3 : rng.Next(3);
            firstReturn = returned && !returnSeen;
            returnSeen |= returned;
            receiverId = "ABC"[receiver] + "-" + rng.Next(1000).ToString("000");
            senderId = "ABC"[sender] + "-" + rng.Next(1000).ToString("000");
        }

        internal void Submit(int index, double at)
        {
            if (Finished || waiting || at < 0 || at + Epsilon >= Duration) return;
            waiting = true;
            lastWindow = index;
            feedbackUntil = at + FeedbackLength;
            if (index == Target)
            {
                if (!returned) Normal++;
                ScoreAt(returned ? 15 : 10, true, at);
            }
            else
            {
                if (index < 0) Timeout++;
                else Wrong++;
                ScoreAt(index < 0 ? 0 : -5, false, at);
            }
        }

        protected override void Process(bool accepting, int move, int button)
        {
            // An expired parcel never accepts the same key as the one that follows it.
            int seenParcel = parcel;
            while (true)
            {
                double due = waiting ? feedbackUntil : parcelAt + parcelLimit;
                if (due + Epsilon >= Duration || due > clock + Epsilon) break;
                if (waiting) NewParcel(due);
                else Submit(-1, due);
            }
            if (accepting && seenParcel == parcel && button >= 0 && button < 3)
                Submit(button, clock);
        }
    }
}
