using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 单张能力牌视图：支持拖拽到执行区释放，也保留点击释放作为备用操作。
/// 由 RiskDuelController 在每次手牌变化后重新创建并绑定。
/// </summary>
public class RiskCardView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private Image glow;
    [SerializeField] private Text nameText;
    [SerializeField] private Text costText;
    [SerializeField] private Text descriptionText;
    [SerializeField] private CanvasGroup canvasGroup;

    private const float CardWidth = 200f;
    private const float CardHeight = 300f;
    private const float CardGap = 20f;
    private const float ContainerWidth = 1500f;

    private RectTransform rectTransform;
    private RiskDuelController owner;
    private int cardIndex;
    private bool canPlay;
    private bool dragging;
    private float idleAlpha = 1f;
    private float baseScale = 1f;
    private float lastDragEndTime = -10f;

    public int CardIndex
    {
        get { return cardIndex; }
    }

    public bool CanPlay
    {
        get { return canPlay; }
    }

    public void Setup(RiskCardDefinition definition, int index, int total, bool interactable, RiskDuelController duelOwner)
    {
        if (definition == null)
        {
            return;
        }

        owner = duelOwner;
        cardIndex = index;
        canPlay = interactable;
        idleAlpha = interactable ? 1f : 0.42f;

        if (rectTransform == null)
        {
            rectTransform = (RectTransform)transform;
        }

        if (icon != null)
        {
            icon.sprite = definition.icon;
            icon.enabled = definition.icon != null;
        }

        if (nameText != null)
        {
            nameText.text = definition.displayName;
        }

        if (costText != null)
        {
            costText.text = definition.cost.ToString();
        }

        if (descriptionText != null)
        {
            descriptionText.text = definition.description;
            descriptionText.color = definition.accentColor;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = idleAlpha;
            canvasGroup.blocksRaycasts = true;
            canvasGroup.interactable = true;
        }

        if (glow != null)
        {
            glow.enabled = false;
        }

        // 手牌容器为左上锚点；按总数居中，卡牌中心对齐容器内同一水平线。
        rectTransform.anchorMin = new Vector2(0f, 1f);
        rectTransform.anchorMax = new Vector2(0f, 1f);
        rectTransform.pivot = new Vector2(0.5f, 0.5f);
        rectTransform.sizeDelta = new Vector2(CardWidth, CardHeight);
        float rawTotalWidth = total * CardWidth + Mathf.Max(0, total - 1) * CardGap;
        baseScale = rawTotalWidth > ContainerWidth ? ContainerWidth / rawTotalWidth : 1f;
        float scaledTotalWidth = rawTotalWidth * baseScale;
        float startX = (ContainerWidth - scaledTotalWidth) * 0.5f;
        rectTransform.anchoredPosition = new Vector2(
            startX + index * (CardWidth + CardGap) * baseScale + CardWidth * baseScale * 0.5f,
            -CardHeight * baseScale * 0.5f);
        rectTransform.localScale = Vector3.one * baseScale;
        rectTransform.localRotation = Quaternion.identity;
    }

    public void SetCanvasAlpha(float alpha)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = alpha;
        }
    }

    public void RevealAfterDraw()
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = idleAlpha;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (owner == null || !canPlay || !owner.CanInteractWithCards)
        {
            return;
        }

        dragging = true;
        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = false;
            canvasGroup.alpha = 1f;
        }
        if (glow != null)
        {
            glow.enabled = true;
        }
        if (rectTransform == null)
        {
            rectTransform = (RectTransform)transform;
        }
        rectTransform.SetAsLastSibling();
        rectTransform.localScale = Vector3.one * (baseScale * 1.05f);
        owner.NotifyCardDragStarted(cardIndex);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!dragging || rectTransform == null)
        {
            return;
        }

        RectTransform parent = rectTransform.parent as RectTransform;
        if (parent == null)
        {
            return;
        }

        if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, eventData.position, eventData.pressEventCamera, out Vector3 world))
        {
            rectTransform.position = world;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!dragging)
        {
            return;
        }

        dragging = false;
        lastDragEndTime = Time.unscaledTime;

        bool droppedOnZone = owner != null && owner.IsPointerOverDropZone(eventData.position, eventData.pressEventCamera);

        if (canvasGroup != null)
        {
            canvasGroup.blocksRaycasts = true;
        }
        if (glow != null)
        {
            glow.enabled = false;
        }
        if (rectTransform != null)
        {
            rectTransform.localScale = Vector3.one * baseScale;
        }

        if (owner != null)
        {
            owner.NotifyCardDragEnded();
            if (droppedOnZone && canPlay)
            {
                owner.RequestCardUse(cardIndex);
            }
            else
            {
                owner.RefreshHand();
            }
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        // 拖拽结束后短时间内不把松手当成点击，避免同一张牌被重复释放。
        if (Time.unscaledTime - lastDragEndTime < 0.15f)
        {
            return;
        }

        if (owner != null && canPlay && owner.CanInteractWithCards)
        {
            owner.RequestCardUse(cardIndex);
        }
    }
}
