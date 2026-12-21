using System.Collections;
using RewriteRules.Battle;
using UnityEngine;

namespace RewriteRules.Workshop
{
    // 盖章与跳过共用一个跨场景出口，避免重复加载或重复扣除库存。
    public sealed class WorkshopBattleEntry : MonoBehaviour
    {
        public WorkshopScene workshop;
        private FourTypeAssembler _assembler;
        private bool _entering;

        private void Awake()
        {
            _assembler = workshop.view.GetComponent<FourTypeAssembler>();
            workshop.onRecipeAccepted.AddListener(EnterBattle);
            if (_assembler.skip)
                _assembler.skip.onClick.AddListener(Skip);
        }

        private void OnDestroy()
        {
            if (workshop)
                workshop.onRecipeAccepted.RemoveListener(EnterBattle);
            if (_assembler && _assembler.skip)
                _assembler.skip.onClick.RemoveListener(Skip);
        }

        public void EnterBattle(Recipe recipe)
        {
            if (_entering)
                return;

            _entering = true;
            LoadBattle(recipe);
        }

        private void Skip()
        {
            if (_entering || _assembler.Stamping)
                return;

            _entering = true;
            StartCoroutine(SkipAfterPress());
        }

        private IEnumerator SkipAfterPress()
        {
            _assembler.skip.interactable = false;
            _assembler.confirm.interactable = false;
            _assembler.skip.image.overrideSprite = _assembler.pressedFace;
            yield return new WaitForSecondsRealtime(.10f);
            LoadBattle(null);
        }

        private void LoadBattle(Recipe? recipe)
        {
            RunFlow.EnterBattle(recipe, _assembler.Stock);
        }
    }
}
