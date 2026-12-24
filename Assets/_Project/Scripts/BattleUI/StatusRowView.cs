using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;

namespace RewriteRules.BattleUI
{
    
    public sealed class StatusRowView : MonoBehaviour
    {
        [SerializeField] private Text nameText; //状态名称
        [SerializeField] private Text durationText; //剩余时间
        [SerializeField] private Text descriptionText; //效果描述

        public void Bind(UnitStatus status)
        {
            nameText.text = status.displayName;
            descriptionText.text = status.description;
            durationText.text = status.isPermanent
            ? "永久" 
            : $"{status.remainingTurns}回合";

        }
        
    }
}
