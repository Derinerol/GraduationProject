
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;
using System.Collections.Generic;

public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text npcNameText;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Dynamic Choice Buttons")]
    [SerializeField] private Transform choiceContainer;
    [SerializeField] private Button choiceButtonPrefab;

    [Header("Close Button")]
    [SerializeField] private Button closeButton;

    [Header("Object Interaction UI")]
    [SerializeField] private GameObject objectInteractionPanel;
    [SerializeField] private TMP_Text objectNameText;
    [SerializeField] private TMP_Text inspectionText;
    [SerializeField] private Transform actionContainer;
    [SerializeField] private Button objectCloseButton;

    [Header("Dynamic Panel Layout")]
    [SerializeField] private float minimumPanelHeight = 240f;
    [SerializeField] private float minimumDialogueHeight = 36f;
    [SerializeField] private float dialogueTopOffset = 76f;
    [SerializeField] private float choiceTopSpacing = 20f;
    [SerializeField] private float bottomPadding = 36f;

    [Header("Object Interaction Layout")]
    [SerializeField] private float minimumObjectPanelHeight = 240f;
    [SerializeField] private float minimumInspectionHeight = 36f;
    [SerializeField] private float inspectionTopOffset = 76f;
    [SerializeField] private float actionTopSpacing = 20f;
    [SerializeField] private float objectFooterHeight = 92f;

    [Header("Button Layout")]
    [SerializeField] private float minimumButtonHeight = 48f;
    [SerializeField] private float buttonVerticalPadding = 16f;

    private readonly List<Button> spawnedChoiceButtons =
        new List<Button>();

    private GameObject activePanel;
    private TMP_Text activeResponseText;
    private Transform activeChoiceContainer;

    private bool isObjectInteraction;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (objectInteractionPanel != null)
            objectInteractionPanel.SetActive(false);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseDialogue);

        if (objectCloseButton != null)
            objectCloseButton.onClick.AddListener(CloseDialogue);
    }

    public void ShowDialogue(
        string npcName,
        string openingLine,
        List<DialogueChoice> choices)
    {
        ShowInteraction(
            npcName,
            openingLine,
            choices,
            false
        );
    }

    public void ShowObjectInteraction(
        string objectName,
        string description,
        List<DialogueChoice> actions)
    {
        ShowInteraction(
            objectName,
            description,
            actions,
            true
        );
    }

    private void ShowInteraction(
        string title,
        string description,
        List<DialogueChoice> choices,
        bool objectMode)
    {
        GameObject targetPanel = objectMode
            ? objectInteractionPanel
            : dialoguePanel;

        TMP_Text targetTitle = objectMode
            ? objectNameText
            : npcNameText;

        TMP_Text targetResponse = objectMode
            ? inspectionText
            : dialogueText;

        Transform targetContainer = objectMode
            ? actionContainer
            : choiceContainer;

        Button targetCloseButton = objectMode
            ? objectCloseButton
            : closeButton;

        if (targetPanel == null ||
            targetTitle == null ||
            targetResponse == null ||
            targetContainer == null ||
            targetCloseButton == null ||
            choiceButtonPrefab == null)
        {
            Debug.LogError(
                "DialogueManager: Missing UI references for " +
                (objectMode ? "object interaction." : "NPC dialogue.")
            );

            return;
        }

        CloseDialogue();

        isObjectInteraction = objectMode;

        activePanel = targetPanel;
        activeResponseText = targetResponse;
        activeChoiceContainer = targetContainer;

        targetTitle.text = title;
        activeResponseText.text = description;

        targetCloseButton.gameObject.SetActive(true);
        activePanel.SetActive(true);

        if (choices != null)
        {
            foreach (DialogueChoice choice in choices)
            {
                Button button = Instantiate(
                    choiceButtonPrefab,
                    activeChoiceContainer
                );

                TMP_Text buttonText =
                    button.GetComponentInChildren<TMP_Text>(true);

                if (buttonText != null)
                {
                    buttonText.text = choice.Text;
                }
                else
                {
                    Debug.LogError(
                        "Dialogue choice prefab has no TMP text component."
                    );
                }

                button.onClick.AddListener(() =>
                {
                    GameObject previousPanel = activePanel;
                    TMP_Text previousText = activeResponseText;

                    choice.OnSelected?.Invoke();

                    if (activePanel == previousPanel &&
                        activeResponseText == previousText &&
                        spawnedChoiceButtons.Contains(button))
                    {
                        ShowResponse(choice.Response);
                    }
                });

                spawnedChoiceButtons.Add(button);
            }
        }

        RefreshPanelLayout();
    }

    // Preserves compatibility with older dialogue scripts.
    public void ShowDialogue(
        string npcName,
        string openingLine,
        string choice1,
        string response1,
        string choice2,
        string response2,
        bool showChoice2 = true,
        Action onChoice1Selected = null,
        Action onChoice2Selected = null,
        string choice3 = "",
        string response3 = "",
        bool showChoice3 = false,
        Action onChoice3Selected = null)
    {
        List<DialogueChoice> choices =
            new List<DialogueChoice>();

        choices.Add(new DialogueChoice(
            choice1,
            response1,
            onChoice1Selected
        ));

        if (showChoice2)
        {
            choices.Add(new DialogueChoice(
                choice2,
                response2,
                onChoice2Selected
            ));
        }

        if (showChoice3)
        {
            choices.Add(new DialogueChoice(
                choice3,
                response3,
                onChoice3Selected
            ));
        }

        ShowDialogue(npcName, openingLine, choices);
    }

    private void ShowResponse(string response)
    {
        if (activeResponseText == null)
            return;

        activeResponseText.text = response;

        RefreshPanelLayout();
    }

    private void RefreshButtonHeights()
    {
        if (activeChoiceContainer == null)
            return;

        RectTransform containerRect =
            activeChoiceContainer.GetComponent<RectTransform>();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            containerRect
        );

        Canvas.ForceUpdateCanvases();

        foreach (Button button in spawnedChoiceButtons)
        {
            if (button == null)
                continue;

            TMP_Text buttonText =
                button.GetComponentInChildren<TMP_Text>(true);

            if (buttonText == null)
                continue;

            LayoutElement layoutElement =
                button.GetComponent<LayoutElement>();

            if (layoutElement == null)
            {
                layoutElement =
                    button.gameObject.AddComponent<LayoutElement>();
            }

            buttonText.ForceMeshUpdate();

            float requiredHeight = Mathf.Max(
                minimumButtonHeight,
                buttonText.preferredHeight +
                buttonVerticalPadding
            );

            layoutElement.minHeight = requiredHeight;
            layoutElement.preferredHeight = requiredHeight;
            layoutElement.flexibleHeight = 0f;
        }

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            containerRect
        );
    }

    private void RefreshPanelLayout()
    {
        if (activePanel == null ||
            activeResponseText == null ||
            activeChoiceContainer == null)
            return;

        RectTransform panelRect =
            activePanel.GetComponent<RectTransform>();

        RectTransform responseRect =
            activeResponseText.rectTransform;

        RectTransform choicesRect =
            activeChoiceContainer.GetComponent<RectTransform>();

        Canvas.ForceUpdateCanvases();

        activeResponseText.ForceMeshUpdate();

        float minimumTextHeight = isObjectInteraction
            ? minimumInspectionHeight
            : minimumDialogueHeight;

        float textTopOffset = isObjectInteraction
            ? inspectionTopOffset
            : dialogueTopOffset;

        float choiceSpacing = isObjectInteraction
            ? actionTopSpacing
            : choiceTopSpacing;

        float minPanelHeight = isObjectInteraction
            ? minimumObjectPanelHeight
            : minimumPanelHeight;

        float responseHeight = Mathf.Max(
            minimumTextHeight,
            activeResponseText.preferredHeight
        );

        responseRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            responseHeight
        );

        float choiceOffset =
            textTopOffset +
            responseHeight +
            choiceSpacing;

        Vector2 choicePosition =
            choicesRect.anchoredPosition;

        choicePosition.y = -choiceOffset;

        choicesRect.anchoredPosition = choicePosition;

        RefreshButtonHeights();

        float choicesHeight = Mathf.Max(
            0f,
            LayoutUtility.GetPreferredHeight(choicesRect)
        );

        float requiredHeight;

        if (isObjectInteraction)
        {
            // Reserve independent space below the actions
            // for the Close button.
            requiredHeight =
                choiceOffset +
                choicesHeight +
                objectFooterHeight;
        }
        else
        {
            // The dialogue Close button sits beside
            // the question list.
            requiredHeight =
                choiceOffset +
                Mathf.Max(choicesHeight, minimumButtonHeight) +
                bottomPadding;
        }

        panelRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            Mathf.Max(minPanelHeight, requiredHeight)
        );

        Canvas.ForceUpdateCanvases();
    }

    private void ClearChoiceButtons()
    {
        foreach (Button button in spawnedChoiceButtons)
        {
            if (button != null)
            {
                button.gameObject.SetActive(false);
                Destroy(button.gameObject);
            }
        }

        spawnedChoiceButtons.Clear();
    }

    public void CloseDialogue()
    {
        ClearChoiceButtons();

        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (objectInteractionPanel != null)
            objectInteractionPanel.SetActive(false);

        activePanel = null;
        activeResponseText = null;
        activeChoiceContainer = null;
    }

    public bool IsDialogueOpen()
    {
        bool npcDialogueOpen =
            dialoguePanel != null &&
            dialoguePanel.activeInHierarchy;

        bool objectInteractionOpen =
            objectInteractionPanel != null &&
            objectInteractionPanel.activeInHierarchy;

        return npcDialogueOpen || objectInteractionOpen;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}

public class DialogueChoice
{
    public string Text { get; }
    public string Response { get; }
    public Action OnSelected { get; }

    public DialogueChoice(
        string text,
        string response,
        Action onSelected = null)
    {
        Text = text;
        Response = response;
        OnSelected = onSelected;
    }
}
