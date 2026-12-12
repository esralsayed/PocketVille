using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Contract UI (ContractPanel prefab): the small level HUD (top right), the "today's fares" contract picker
/// (ContractBoard prefab) and the end-of-shift receipt (ShiftReceipt prefab).
/// </summary>
public class ContractPanelView : MonoBehaviour
{
    [Header("Shift timer under the money tin (Parts/ShiftTimer, shared with the chef)")]
    public TMP_Text shiftTimer;

    [Header("GOALS (G) button + shift goals card (Parts/ShiftGoals, shared with the chef)")]
    public ShiftGoalsView goals;

    [Header("OLD level HUD (top right, switched off, replaced by shiftTimer)")]
    public GameObject levelHud;
    public TMP_Text levelHudText;

    [Header("Contract picker + end screen")]
    public ContractBoardView board;
    public ShiftReceiptView receipt;

    [Header("Old full-screen panel (no longer used, kept switched off)")]
    public GameObject panel;
    public Text title;
    public Text body;
    public Button buttonPrefab;
}
