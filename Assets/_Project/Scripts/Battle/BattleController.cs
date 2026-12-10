using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using RewriteRules.BattleUI;
using RewriteRules.Workshop;

namespace RewriteRules.Battle
{
    public enum IntentAccessSource { Item, Rule, Advertisement }
    [Serializable] public sealed class BattleResolvedEvent:UnityEvent<CombatOutcome>{}
    public sealed class BattleController:MonoBehaviour
    {
        public BattleHud hud;
        [Tooltip("Temporary test balance, authorized for the 1F loop. Replace with approved values here.")]
        public CombatConfig configuration=new CombatConfig();
        [Min(0)] public float effectInterval=.18f;
        // TODO: transition and settlement remain intentionally unconnected.
        public BattleResolvedEvent onBattleResolved=new BattleResolvedEvent();
        public CombatSession Session { get; private set; }
        public CombatBatch LastBatch { get; private set; }
        readonly HashSet<IntentAccessSource> intentAccess=new HashSet<IntentAccessSource>();
        bool presenting, notified;
        Coroutine playback;

        void Start()
        {
            hud.onSkillRequested.AddListener(Submit);
            BeginBattle(BattleHandoff.Take());
        }
        void OnDestroy() { if(hud) hud.onSkillRequested.RemoveListener(Submit); }
        public void BeginBattle(Recipe? recipe=null)
        {
            if(playback!=null) StopCoroutine(playback);
            playback=null; presenting=false; notified=false; intentAccess.Clear();
            hud.BeginBattle();
            // Clone mutable skill availability/bindings so a new battle starts cleanly.
            var config=JsonUtility.FromJson<CombatConfig>(JsonUtility.ToJson(configuration));
            var rules=new List<RuleSpec>();
            if(recipe.HasValue)
            {
                var r=recipe.Value; var numbers=new TrialConfig();
                rules.Add(new RuleSpec {
                    triggerObject=r.actor==Actor.Player?"player":"enemy",
                    condition=r.trigger==Trigger.Prepare?"skill.used":"attack.used",
                    skillId=r.trigger==Trigger.Prepare?"prepare":null,
                    effect=new EffectSpec(r.effect==Effect.LoseLife?"life.lose":"life.restore",
                        RecipeTarget(r.target),r.effect==Effect.LoseLife?numbers.ruleDamage:numbers.ruleHeal)
                });
            }
            Session=new CombatSession(config,rules);
            hud.SetHP(Session.Player.HP,Session.Player.MaxHP,Session.Enemy.HP,Session.Enemy.MaxHP,false);
            LastBatch=Session.Begin();
            PresentImmediately(LastBatch);
            RefreshActions();
            NotifyResult();
        }
        static string RecipeTarget(Recipient target)
        {
            switch(target) {
                case Recipient.Player:return "player";
                case Recipient.Enemy:return "enemy";
                case Recipient.TriggerSelf:return "trigger";
                default:return "opponent";
            }
        }
        public void BindAction(int slot,string skillId)
        {
            Session.BindSlot(slot,skillId);
            RefreshActions();
        }
        public void SetSkillAvailable(string skillId,bool available)
        {
            var skill=Session.Skill(skillId);
            if(skill==null) throw new ArgumentException("Unknown skill ID");
            skill.available=available; RefreshActions();
        }
        void RefreshActions()
        {
            for(int i=0;i<hud.actions.Length;i++)
            {
                var id=Session.SlotId(i); var skill=Session.Skill(id);
                hud.BindAction(i,id,skill.title,Session.CanUse(id));
            }
            hud.SetBusy(presenting||Session.Outcome!=CombatOutcome.Playing);
        }
        public void Submit(string skillId)
        {
            if(presenting||Session==null) return;
            CombatBatch result;
            if(!Session.TryAct(skillId,Session.ChoiceToken,out result)) return;
            LastBatch=result;
            presenting=true; hud.SetBusy(true);
            NotifyResult(); // Outcome already committed by the core, independently of playback.
            playback=StartCoroutine(Play(result));
        }
        IEnumerator Play(CombatBatch result)
        {
            // Always hold through at least one frame, including an empty/zero-HP-change batch.
            yield return null;
            foreach(var frame in result.Frames)
            {
                ApplyFrame(frame,true);
                if(frame.Event.Type=="life.lost"||frame.Event.Type=="life.restored")
                    yield return new WaitForSecondsRealtime(effectInterval);
            }
            CompletePresentation();
        }
        void ApplyFrame(CombatFrame frame,bool showFloat)
        {
            hud.SetHP(frame.PlayerHP,Session.Player.MaxHP,frame.EnemyHP,Session.Enemy.MaxHP,false);
            var e=frame.Event;
            if(showFloat&&(e.Type=="life.lost"||e.Type=="life.restored"))
                hud.ShowLifeChange(e.Affected==UnitId.Player,e.Type=="life.lost"?-e.Amount:e.Amount);
        }
        void PresentImmediately(CombatBatch result)
        {
            foreach(var frame in result.Frames) ApplyFrame(frame,true);
            CompletePresentation();
        }
        public void SkipPresentation()
        {
            if(!presenting) return;
            if(playback!=null) StopCoroutine(playback);
            CompletePresentation();
        }
        void CompletePresentation()
        {
            playback=null; presenting=false;
            hud.SetHP(Session.Player.HP,Session.Player.MaxHP,Session.Enemy.HP,Session.Enemy.MaxHP,false);
            hud.SetStatuses(Statuses(Session.Player),Statuses(Session.Enemy));
            hud.SetRound("1F · 铸字间",Session.Turn);
            UpdateIntent(); RefreshActions();
        }
        static UnitStatus[] Statuses(CombatUnit unit)
        {
            return unit.Statuses.ConvertAll(s=>new UnitStatus{statusId=s.id,sourceId=s.source,stacks=s.stacks,remainingTurns=s.remainingTurns}).ToArray();
        }
        public void SetIntentAccess(IntentAccessSource source,bool granted)
        {
            if(granted) intentAccess.Add(source); else intentAccess.Remove(source);
            UpdateIntent();
        }
        void UpdateIntent()
        {
            hud.SetIntent(Session!=null&&Session.Outcome==CombatOutcome.Playing&&intentAccess.Count>0,
                Session==null||Session.ScheduledEnemy==null?"":Session.ScheduledEnemy.title);
        }
        void NotifyResult()
        {
            if(notified||Session.Outcome==CombatOutcome.Playing) return;
            notified=true; hud.SetBusy(true); UpdateIntent();
            onBattleResolved.Invoke(Session.Outcome);
        }
    }
    public static class BattleHandoff
    {
        static Recipe? recipe;
        public static void Set(Recipe value) { recipe=value; }
        public static Recipe? Take() { var result=recipe; recipe=null; return result; }
    }
}
