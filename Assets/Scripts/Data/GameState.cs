using System;

namespace RainPost
{
    public sealed class GameState
    {
        public Run Current { get; private set; }
        public event Action Changed;

        // Publish an entire snapshot. Failed storage operations never reach this point.
        internal void Publish(Run value)
        {
            if (ReferenceEquals(value, Current)) return;
            Current = value;
            Changed?.Invoke();
        }
    }
}
