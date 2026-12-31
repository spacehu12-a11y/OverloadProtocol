using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 只负责把鼠标进入/离开原核按钮的事件转交给对局控制器，
/// 由控制器决定是否显示金色描边（能力读牌或原核选取阶段）。
/// </summary>
public class RiskCoreHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private RiskDuelController owner;
    [SerializeField] private int slotIndex;

    public void Configure(RiskDuelController controller, int index)
    {
        owner = controller;
        slotIndex = index;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (owner != null) owner.SetCoreHover(slotIndex, true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (owner != null) owner.SetCoreHover(slotIndex, false);
    }

    private void OnDisable()
    {
        if (owner != null) owner.SetCoreHover(slotIndex, false);
    }
}
