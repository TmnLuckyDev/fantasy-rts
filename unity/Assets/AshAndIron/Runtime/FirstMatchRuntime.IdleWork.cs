using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-304: ALL IDLE TO WORK and the SPLIT result toast. Both only send ordinary orders through the sink.
    public sealed partial class FirstMatchRuntime
    {
        void SendIdleToWork()
        {
            if(!SelectGate())return;
            int queuedGold=0,queuedWood=0;
            for(int i=0;i<MatchView.BuildingCount;i++){var b=MatchView.Building(i);if(b.Seat!=FirstMatchRaces.PlayerTeam)continue;queuedGold+=b.QueuedGold;queuedWood+=b.QueuedWood;}
            var plan=FirstMatchWorkers.PlanIdle(state,FirstMatchRaces.PlayerTeam,queuedGold,queuedWood,FirstMatchKnownDeposits.SeatOf(state));
            if(plan.Count==0){Reject(FirstMatchSelection.NoIdleNotice,0,0,false);toast.Show(FirstMatchSelection.NoIdleNotice,Time.unscaledTime);return;}
            var cmds=FirstMatchWorkers.IdleOrders(plan,out var groups);
            Sink.SubmitBatch(cmds,rs=>
            {
                var sent=new int[3];string rejection="";
                for(int i=0;i<rs.Length;i++)
                {
                    if(rs[i].Text.Length>0){if(rejection.Length==0)rejection=rs[i].Text;continue;}
                    sent[groups[i].resource]+=groups[i].ids.Length;
                    foreach(var id in groups[i].ids){var u=Find(id);if(u!=null)u.walking=FirstMatchSimulation.WillWalk(state,u);}
                }
                Debug.Log("AI304_IDLE_TO_WORK gold="+sent[0]+" wood="+sent[1]+" stone="+sent[2]+" reason="+(rejection.Length>0?rejection:"ok")+" tick="+state.tick);
                if(sent[0]+sent[1]+sent[2]==0){Reject(rejection,0,0,false);toast.Show(rejection,Time.unscaledTime);return;}
                notice=FirstMatchWorkers.SplitText(sent[0],sent[1],sent[2]);
                if(sent[0]==0&&FirstMatchKnownDeposits.Blind(state,0))notice+=". "+FirstMatchKnownDeposits.NoGold; // AI-446
                toast.Info(notice,Time.unscaledTime);
                orderSeq++;telemetry?.Intent("hud",true,"order=IdleToWork units="+plan.Count);Save();
            });
        }

        void SplitWorkers()
        {
            var ids=FirstMatchCommandCard.Ids(state,FirstMatchSelection.Current(selectedGroup,selected),FirstMatchCommandCard.TypeWorkers);
            var planned=FirstMatchWorkers.SplitCounts(state,ids);
            Order(FirstMatchWorkers.Split,ids,0,0,0,()=>
            {
                var sent=planned;
                if(session==null){sent=new int[3];foreach(var id in ids){var u=Find(id);if(u!=null&&u.order=="Gather")sent[u.resource]++;}} // the oracle has applied the order by now
                notice=FirstMatchWorkers.SplitText(sent[0],sent[1],sent[2]);toast.Info(notice,Time.unscaledTime);
            });
        }
    }
}
