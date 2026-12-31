using UnityEngine;

public enum RiskCardEffect
{
    HealSelf,
    ShieldNext,
    DamageOpponent,
    HealAndDraw,
    BoostOpponentNext,
    DrawCards,
    InspectRisk,
    SkipRisk,
    TakeTwoRisks,
    TransferRisk
}

/// <summary>
/// 一张卡牌的数据定义。v5 中基础牌固定为「验牌」，高级风险额外给予规则型专属牌。
/// cost 字段保留用于兼容旧资源，v5 不再消耗算力。
/// </summary>
[CreateAssetMenu(fileName = "NewAbility", menuName = "Overload Protocol/Ability Definition")]
public class RiskCardDefinition : ScriptableObject
{
    public string id;
    public string displayName;

    [TextArea(2, 4)]
    public string description;

    [Min(0)] public int cost;
    public RiskCardEffect effect;
    public int value;
    [Min(0)] public int drawCount;

    public Sprite icon;
    public Color accentColor = Color.white;
}
