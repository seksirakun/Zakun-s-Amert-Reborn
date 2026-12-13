using System.Collections.Generic;
using LabApi.Features.Wrappers;
using UnityEngine;
using ZamertNext.Library;

namespace ZamertNext
{
    public sealed class RoundTimeEvent : ZEventSource
    {
        private sealed class Mark
        {
            public bool Done;
        }

        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Round.TimeReached", Category = ZCategories.Round,
            Title = new ZText("When the round has run for a while", "Raunt bir süre sürünce"),
            Sentence = new ZText("When the round has run for {Seconds} seconds", "Raunt {Seconds} saniye sürünce"),
            Help = new ZText("Fires once in every round. A script that starts after the time has passed does not fire it any more.", "Her rauntta bir kez çalışır. Süre geçtikten sonra başlayan script için çalışmaz."),
            Keywords = "round time timer clock raunt süre zaman",
            Params = { new ZParamDef { Name = "Seconds", Type = "number", Default = "60", Min = 0, Label = new ZText("Seconds", "Saniye") } },
            Values = { new ZValueDef { Name = "elapsed", Type = "number", Help = new ZText("Seconds since the round started.", "Rauntun başlamasından beri geçen saniye.") } },
        };

        protected override void Activate() => StaticUnityMethods.OnUpdate += Tick;

        protected override void Deactivate() => StaticUnityMethods.OnUpdate -= Tick;

        protected override void Added(ZTriggerInstance trigger)
        {
            trigger.State = new Mark { Done = RoundActions.RoundTime() >= trigger.ArgNumber("Seconds") && Round.IsRoundStarted };
        }

        private void Tick()
        {
            if (Triggers.Count == 0)
                return;

            bool started = Round.IsRoundStarted;
            float elapsed = RoundActions.RoundTime();
            foreach (ZTriggerInstance trigger in new List<ZTriggerInstance>(Triggers))
            {
                Mark mark = (Mark)trigger.State;
                if (!started)
                    mark.Done = false;
                if (mark.Done || !started || elapsed < trigger.ArgNumber("Seconds"))
                    continue;

                mark.Done = true;
                Dispatch(new ZEventInstance(Definition, null, new Dictionary<string, object>(ZNames.Comparer) { ["elapsed"] = (double)elapsed }), x => x == trigger);
            }
        }
    }

    public sealed class RoundPlayersEvent : ZEventSource
    {
        private sealed class Last
        {
            public int Count;
            public float Next;
        }

        public override ZEventDef Definition { get; } = new ZEventDef
        {
            Id = "Round.PlayersReached", Category = ZCategories.Round,
            Title = new ZText("When the number of players reaches a number", "Oyuncu sayısı bir sayıya ulaşınca"),
            Sentence = new ZText("When the number of players {Direction} {Count}", "Oyuncu sayısı {Count} sayısına {Direction}"),
            Help = new ZText("Counts everyone who has joined, in the lobby and in the round. 'Goes up to' fires when the number becomes this or more, 'goes down to' when it becomes this or less.", "Lobideki ve raunttaki herkesi sayar. 'Çıkınca' sayı bu kadar ya da fazla olunca, 'Düşünce' bu kadar ya da az olunca çalışır."),
            Keywords = "players count join leave number oyuncu sayı gir çık",
            Params =
            {
                new ZParamDef { Name = "Count", Type = "number", Default = "2", Min = 0, Label = new ZText("Players", "Oyuncu") },
                new ZParamDef
                {
                    Name = "Direction", Type = "text", Default = "up", Label = new ZText("Direction", "Yön"),
                    Choices = new List<ZChoice> { new ZChoice("up", "goes up to", "çıkınca"), new ZChoice("down", "goes down to", "düşünce") },
                },
            },
            Values = { new ZValueDef { Name = "count", Type = "number", Help = new ZText("How many players there are now.", "Şu an kaç oyuncu var.") } },
        };

        protected override void Activate() => StaticUnityMethods.OnUpdate += Tick;

        protected override void Deactivate() => StaticUnityMethods.OnUpdate -= Tick;

        protected override void Added(ZTriggerInstance trigger)
        {
            trigger.State = new Last { Count = FacilityTools.PlayerCount(), Next = Time.time + 0.2f };
        }

        private void Tick()
        {
            if (Triggers.Count == 0)
                return;

            int now = -1;
            foreach (ZTriggerInstance trigger in new List<ZTriggerInstance>(Triggers))
            {
                Last last = (Last)trigger.State;
                if (Time.time < last.Next)
                    continue;

                last.Next = Time.time + 0.2f;
                if (now < 0)
                    now = FacilityTools.PlayerCount();

                int before = last.Count;
                last.Count = now;
                int wanted = Mathf.RoundToInt(trigger.ArgNumber("Count"));
                bool up = before < wanted && now >= wanted;
                bool down = before > wanted && now <= wanted;
                bool wantsUp = !ZNames.Same(trigger.ArgText("Direction"), "down");
                if (wantsUp ? up : down)
                    Dispatch(new ZEventInstance(Definition, null, new Dictionary<string, object>(ZNames.Comparer) { ["count"] = (double)now }), x => x == trigger);
            }
        }
    }
}
