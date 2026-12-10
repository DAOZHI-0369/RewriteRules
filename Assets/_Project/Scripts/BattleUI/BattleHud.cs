using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
namespace RewriteRules.BattleUI {
[Serializable]public sealed class SkillRequest:UnityEvent<string>{}
[Serializable]public sealed class BattleActionBinding {public string skillId;public string title;public bool available=true;}
[Serializable]public sealed class UnitStatus {public string statusId,sourceId;public int stacks,remainingTurns;}
public sealed class BattleHud:MonoBehaviour {
 public BattleActionSlot[] actions;public BattleActionBinding[] initialBindings;
 public Text stageLabel,roundLabel,playerName,playerHP,enemyName,enemyHP,intent;
 public Image playerFill,enemyFill;public Button statusButton;
 public RectTransform playerFloatAnchor,enemyFloatAnchor;public BattleHpFloat floatingTemplate;
 public SkillRequest onSkillRequested=new SkillRequest();public UnityEvent onStatusRequested=new UnityEvent();
 public UnitStatus[] playerStatuses=new UnitStatus[0],enemyStatuses=new UnitStatus[0];
 int previousPlayer,previousEnemy;bool hasHP;bool busy;
 void Awake(){floatingTemplate.gameObject.SetActive(false);for(int i=0;i<actions.Length;i++){var b=initialBindings[i];BindAction(i,b.skillId,b.title,b.available);}statusButton.onClick.AddListener(()=>onStatusRequested.Invoke());BeginBattle();}
 public void BindAction(int slot,string id,string title,bool enabled){if(slot<0||slot>=actions.Length)throw new ArgumentOutOfRangeException("slot");actions[slot].Bind(id,title,enabled,skill=>onSkillRequested.Invoke(skill));actions[slot].SetBusy(busy);}
 public void SetBusy(bool value){busy=value;foreach(var slot in actions)slot.SetBusy(value);}
 public void BeginBattle(){hasHP=false;intent.text="";playerHP.text=enemyHP.text="— / —";playerFill.fillAmount=enemyFill.fillAmount=0;playerStatuses=new UnitStatus[0];enemyStatuses=new UnitStatus[0];foreach(var f in GetComponentsInChildren<BattleHpFloat>())if(f!=floatingTemplate)Destroy(f.gameObject);SetBusy(false);}
 public void SetRound(string stage,int round){stageLabel.text=stage;roundLabel.text="第 "+round+" 回合";}
 public void SetIntent(bool visible,string scheduledName){intent.text=visible?(scheduledName??""):"";}
 public void SetStatuses(UnitStatus[] player,UnitStatus[] enemy){playerStatuses=player??new UnitStatus[0];enemyStatuses=enemy??new UnitStatus[0];}
 public void ShowLifeChange(bool player,int delta){Float(player?playerFloatAnchor:enemyFloatAnchor,delta);}
 public void SetHP(int player,int playerMax,int enemy,int enemyMax,bool showFloat=true){player=Mathf.Clamp(player,0,Mathf.Max(0,playerMax));enemy=Mathf.Clamp(enemy,0,Mathf.Max(0,enemyMax));if(hasHP&&showFloat){Float(playerFloatAnchor,player-previousPlayer);Float(enemyFloatAnchor,enemy-previousEnemy);}previousPlayer=player;previousEnemy=enemy;hasHP=true;playerHP.text=player+" / "+playerMax;enemyHP.text=enemy+" / "+enemyMax;playerFill.fillAmount=playerMax>0?(float)player/playerMax:0;enemyFill.fillAmount=enemyMax>0?(float)enemy/enemyMax:0;}
 void Float(RectTransform anchor,int delta){if(delta==0)return;var item=Instantiate(floatingTemplate,anchor);item.gameObject.SetActive(true);item.Show(delta);}
}}
