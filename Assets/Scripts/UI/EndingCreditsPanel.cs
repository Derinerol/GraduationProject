
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EndingCreditsPanel : MonoBehaviour
{
    [Header("Return Button")]
    [SerializeField] private Button returnButton;
    [SerializeField] private TMP_Text returnButtonText;

    private Action returnAction;

    public void Configure(Action onReturn)
    {
        returnAction = onReturn;

        if (returnButtonText != null)
        {
            returnButtonText.text = "RETURN TO MAIN MENU";
        }

        if (returnButton == null)
        {
            Debug.LogError(
                "EndingCreditsPanel: Return button not assigned.",
                this
            );
            return;
        }

        returnButton.onClick.RemoveListener(HandleReturn);
        returnButton.onClick.AddListener(HandleReturn);
    }

    private void HandleReturn()
    {
        returnAction?.Invoke();
    }

    private void OnDestroy()
    {
        if (returnButton != null)
            returnButton.onClick.RemoveListener(HandleReturn);

        returnAction = null;
    }
}
