
using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ConfirmationDialogUI : MonoBehaviour
{
    [Header("Text References")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text confirmButtonText;

    [Header("Buttons")]
    [SerializeField] private Button cancelButton;
    [SerializeField] private Button confirmButton;

    private Action confirmedAction;
    private GameObject previouslySelectedObject;

    public bool IsOpen => gameObject.activeInHierarchy;

    private void Awake()
    {
        if (confirmButton != null)
            confirmButton.onClick.AddListener(Confirm);

        if (cancelButton != null)
            cancelButton.onClick.AddListener(Cancel);

        if (confirmButtonText == null && confirmButton != null)
        {
            confirmButtonText =
                confirmButton.GetComponentInChildren<TMP_Text>(true);
        }
    }

    public void Show(
        string title,
        string message,
        string confirmLabel,
        Action onConfirmed)
    {
        if (titleText == null ||
            messageText == null ||
            cancelButton == null ||
            confirmButton == null)
        {
            Debug.LogError(
                "ConfirmationDialogUI: Required references are missing.",
                this
            );
            return;
        }

        // Preserve the previous selection only when
        // opening a previously closed confirmation.
        if (!gameObject.activeSelf &&
            EventSystem.current != null)
        {
            previouslySelectedObject =
                EventSystem.current.currentSelectedGameObject;
        }

        titleText.text = title;
        messageText.text = message;

        if (confirmButtonText != null)
        {
            confirmButtonText.text = confirmLabel;
        }

        confirmedAction = onConfirmed;

        gameObject.SetActive(true);

        // Keep keyboard/controller navigation inside the dialog.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(
                cancelButton.gameObject
            );
        }
    }

    public void Cancel()
    {
        if (!gameObject.activeSelf)
            return;

        Close();
    }

    public void Hide()
    {
        confirmedAction = null;

        if (gameObject.activeSelf)
            Close();
    }

    private void Confirm()
    {
        if (!gameObject.activeSelf)
            return;

        Action action = confirmedAction;

        // Close before executing the requested operation.
        Close();

        action?.Invoke();
    }

    private void Close()
    {
        confirmedAction = null;

        gameObject.SetActive(false);

        if (EventSystem.current != null)
        {
            if (previouslySelectedObject != null &&
                previouslySelectedObject.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(
                    previouslySelectedObject
                );
            }
            else
            {
                EventSystem.current.SetSelectedGameObject(null);
            }
        }

        previouslySelectedObject = null;
    }

    private void OnDestroy()
    {
        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(Confirm);

        if (cancelButton != null)
            cancelButton.onClick.RemoveListener(Cancel);
    }
}
