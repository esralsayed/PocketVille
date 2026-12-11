using TMPro;
using UnityEngine;

/// <summary>
/// Sits on the KosharyHUD prefab (Assets/Prefabs/UI/Koshary/KosharyHUD.prefab). Like the Ride view
/// scripts, it only holds references to the UI objects; KosharyStandSystem fills in the texts and
/// turns the parts on and off. Every object here is built in the editor, not in code.
/// </summary>
public class KosharyHudView : MonoBehaviour
{
    [Header("Hover (bottom)")]
    [Tooltip("Shows the name of the stand item under the mouse.")]
    public TMP_Text hoverLabel;

    [Header("Order ticket (top left)")]
    public GameObject orderTicket;
    public TMP_Text riceLine;
    public TMP_Text macaronaLine;
    public TMP_Text adasLine;
    public TMP_Text hummusLine;
    public TMP_Text salsaLine;
    public TMP_Text da2aLine;
    public TMP_Text onionsLine;
    public TMP_Text priceLine;

    [Header("Empty pot button: appears above the pot while the mouse is on it")]
    public UnityEngine.UI.Button emptyPotButton;

    [Header("In hand (bottom right): what the chef is holding, e.g. 'In hand: Tomato'")]
    public GameObject inHandTag;
    public TMP_Text inHandLabel;

    [Header("Hint (top centre), e.g. 'Add rice first'")]
    public GameObject hintBox;
    public TMP_Text hintLabel;

    [Header("Result (centre), e.g. 'Happy customer! +25'")]
    public GameObject resultBox;
    public TMP_Text resultLabel;

    [Header("Tutorial (bottom centre) and the replay button (bottom left)")]
    public GameObject tutorialPanel;
    public TMP_Text tutorialStepLabel;
    public TMP_Text tutorialText;
    public UnityEngine.UI.Button skipTutorialButton;
    public UnityEngine.UI.Button replayTutorialButton;

    [Header("Shift info (left, under the order ticket): shown while a shift runs")]
    public GameObject shiftInfo;
    [Tooltip("Parts/ShiftTimer instance under the money tin (shared with the driver).")]
    public TMP_Text shiftTimerText;
    [Tooltip("Parts/ShiftGoals instance: GOALS (G) button + goals card (shared with the driver). Replaces ShiftInfo.")]
    public ShiftGoalsView shiftGoals;
    public TMP_Text shiftTitleLabel;
    public TMP_Text shiftTimerLabel;
    public TMP_Text shiftProgressLabel;
    public TMP_Text shiftRankLabel;

    [Header("Shared shift screens: copies of the driver's ContractBoard / ShiftReceipt prefabs (Assets/Prefabs/UI/Ride), chef wording")]
    [Tooltip("Shift picker: the 3 tickets are Standard, Rush Hour, Perfect Service (KosharyLevels.GenerateOffers order).")]
    public ContractBoardView shiftBoard;
    public ShiftReceiptView shiftReceipt;

    [Header("OLD shift picker (switched off, replaced by shiftBoard)")]
    public GameObject shiftPicker;
    public TMP_Text pickerRankLabel;
    public UnityEngine.UI.Button[] offerButtons;
    public TMP_Text[] offerTitles;
    public TMP_Text[] offerRules;

    [Header("OLD shift result (switched off, replaced by shiftReceipt)")]
    public GameObject shiftResult;
    public TMP_Text shiftResultTitle;
    public TMP_Text shiftResultBody;
    public UnityEngine.UI.Button shiftResultNextButton;
    public UnityEngine.UI.Button shiftResultMenuButton;

    [Header("Shared with the driver (Assets/Prefabs/UI/Ride): MENU button, day clock, pause menu")]
    [Tooltip("Parts/MenuButton_Esc instance (top left): opens the pause menu, same as Esc.")]
    public UnityEngine.UI.Button menuButton;
    [Tooltip("Label of the Parts/DayClock instance (DAY 1  8:07 AM), filled from the shared DayNightSystem.")]
    public TMP_Text dayClockText;
    [Tooltip("PauseMenu instance. Its ITEM SHOP button is relabelled LEAVE SHIFT for the chef.")]
    public PauseMenuView pauseMenu;

    [Header("OLD pause menu (switched off, replaced by pauseMenu)")]
    public GameObject pausePanel;
    public UnityEngine.UI.Button resumeButton;
    public UnityEngine.UI.Button leaveShiftButton;
    public UnityEngine.UI.Button pauseMenuButton;
}
