namespace RainPost
{
    public sealed class TimeManager
    {
        public float Now { get; private set; }
        public float Elapsed { get; private set; }
        public float ToastEnd { get; private set; } = -1;
        float? resultAt;
        public bool Finishing => resultAt.HasValue;
        public bool ResultDue => Now >= resultAt;
        public void DelayResult(float extra=0) => resultAt = Now + .85f + extra;
        public void ClearResult() => resultAt = null;
        public void ShowToast(float duration) => ToastEnd = Now + duration;
        public void HideToast() => ToastEnd = -1;
        public void Restore(float seconds)
        {
            Elapsed = seconds;
            ClearResult();
        }

        public bool Advance(float dt, bool paused, bool running)
        {
            if (paused) return false;
            Now += dt;
            if (running) Elapsed += dt;
            return true;
        }
    }
}
