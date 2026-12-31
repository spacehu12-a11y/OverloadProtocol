using System;

/// <summary>
/// 单个存档位的数据结构（version 4）。
/// 不再包含牌库/抽牌堆，也不保存敌方手牌；保存难度、风险度、护盾、玩家手牌与战绩。
/// </summary>
[Serializable]
public class RiskDuelSaveData
{
    public int version = 5;
    public int slotIndex = -1;

    public bool hasActiveRun;
    public int difficulty;
    public int playerAbilityReadyRound = 1;
    public int round = 1;
    public int playerRisk;
    public int opponentRisk;
    public int playerShield;
    public int opponentShield;
    public int playerNextBonus;
    public int opponentNextBonus;
    public int playerActionPoints = 1;
    public bool playerTurn = true;

    public string[] playerHandIds = new string[0];
    public string[] opponentHandIds = new string[0];

    public int wins;
    public int losses;
    public int bestRound;
    public string savedAtUtc = "";
}
