using System;

namespace RainPost
{
    public readonly struct EventOutcome
    {
        public readonly EventOption Option;
        public readonly int Hp, Tickets;
        public readonly bool Allowed;

        public EventOutcome(Run run, EventOption option)
        {
            Option = option;
            Hp = Math.Min((run.trip?.max??50) - run.hp, option.hp);
            Tickets = Math.Min(3 - run.tickets, option.tickets);
            Allowed = run.hp + Hp > 0 &&
                (Hp > 0 || Tickets > 0 || option.shield > 0 || option.draw > 0 || option.ap > 0);
        }
    }

    public static class EventManager
    {
        public static EventOutcome Preview(Run run, bool left)
        {
            var entry = Catalog.Events[run.ev];
            return new EventOutcome(run, left ? entry.left : entry.right);
        }

        public static Run Resolve(Run current, bool? selection)
        {
            var next = current.Copy();
            if (selection.HasValue)
            {
                var result = Preview(current, selection.Value);
                if (!result.Allowed) throw new InvalidOperationException("该选项不可用");
                next.hp += result.Hp;
                next.tickets += result.Tickets;
                next.ap += result.Option.ap;
                next.shield += result.Option.shield;
                next.draw += result.Option.draw;
            }
            else if (Preview(current,true).Allowed || Preview(current,false).Allowed)
                throw new InvalidOperationException("请先选择事件");
            if(next.expanded) next.stamps+=2;
            next.step++;
            return next;
        }
    }
}
