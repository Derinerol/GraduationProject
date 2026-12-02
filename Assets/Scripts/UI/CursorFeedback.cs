
using UnityEngine;
using UnityEngine.InputSystem;

public class CursorFeedback : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera gameCamera;

    [Header("Cursor Textures")]
    [SerializeField] private Texture2D defaultCursor;
    [SerializeField] private Texture2D npcCursor;
    [SerializeField] private Texture2D objectCursor;
    [SerializeField] private Texture2D transitionCursor;

    [Header("Cursor Hotspots")]
    [SerializeField] private Vector2 defaultHotspot = new Vector2(2, 2);
    [SerializeField] private Vector2 dialogueHotspot = new Vector2(24, 24);
    [SerializeField] private Vector2 objectHotspot = new Vector2(24, 24);
    [SerializeField] private Vector2 transitionHotspot = new Vector2(24, 24);

    [Header("Raycast Settings")]
    [SerializeField] private float rayDistance = 100f;

    private Texture2D currentCursor;
    private Vector2 currentHotspot;

    private void Awake()
    {
        if (gameCamera == null)
            gameCamera = Camera.main;
    }

    private void OnEnable()
    {
        ShowDefaultCursor();
    }

    private void Update()
    {
        if (gameCamera == null || Mouse.current == null)
        {
            ShowDefaultCursor();
            return;
        }

        bool dialogueOpen =
            DialogueManager.Instance != null &&
            DialogueManager.Instance.IsDialogueOpen();

        bool journalOpen =
            JournalManager.Instance != null &&
            JournalManager.Instance.IsJournalOpen();

        bool pauseOpen =
    PauseMenuController.Instance != null &&
    PauseMenuController.Instance.IsPaused;

        if (dialogueOpen || journalOpen)
        {
            ShowDefaultCursor();
            return;
        }

        Ray ray = gameCamera.ScreenPointToRay(
            Mouse.current.position.ReadValue()
        );

        if (Physics.Raycast(ray, out RaycastHit hit, rayDistance))
        {
            Interactable interactable =
                hit.collider.GetComponentInParent<Interactable>();

            if (interactable != null &&
                interactable.isActiveAndEnabled)
            {
                switch (interactable.CursorType)
                {
                    case Interactable.InteractionCursorType.Dialogue:

                        SetCursor(npcCursor, dialogueHotspot);
                        break;

                    case Interactable.InteractionCursorType.Object:

                        SetCursor(objectCursor, objectHotspot);
                        break;

                    case Interactable.InteractionCursorType.Transition:

                        SetCursor(transitionCursor, transitionHotspot);
                        break;

                    default:

                        ShowDefaultCursor();
                        break;
                }

                return;
            }
        }

        ShowDefaultCursor();
    }

    private void ShowDefaultCursor()
    {
        SetCursor(defaultCursor, defaultHotspot);
    }

    private void SetCursor(Texture2D cursorTexture, Vector2 hotspot)
    {
        if (cursorTexture == null)
        {
            cursorTexture = defaultCursor;
            hotspot = defaultHotspot;
        }

        if (cursorTexture == null)
            hotspot = Vector2.zero;

        if (currentCursor == cursorTexture &&
            currentHotspot == hotspot)
            return;

        currentCursor = cursorTexture;
        currentHotspot = hotspot;

        Cursor.SetCursor(
            cursorTexture,
            hotspot,
            CursorMode.Auto
        );
    }

    private void OnDisable()
    {
        currentCursor = null;
        currentHotspot = Vector2.zero;

        Cursor.SetCursor(
            null,
            Vector2.zero,
            CursorMode.Auto
        );
    }
}
