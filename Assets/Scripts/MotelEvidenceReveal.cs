
using UnityEngine;

public class MotelEvidenceReveal : MonoBehaviour
{
    [Header("Package")]
    [SerializeField] private GameObject anonymousPackage;

    [Header("Documents")]
    [SerializeField] private GameObject maintenanceRecord;
    [SerializeField] private GameObject workOrderFragment;
    [SerializeField] private GameObject anonymousNote;

    private const string PackageID = "anonymous_package";

    private CaseResolutionManager subscribedManager;

    private void Start()
    {
        SubscribeToResolutionManager();
        RefreshEvidenceVisibility();
    }

    private void Update()
    {
        // Handle late initialization or replacement
        // of the persistent resolution manager.
        if (subscribedManager != CaseResolutionManager.Instance)
        {
            SubscribeToResolutionManager();
            RefreshEvidenceVisibility();
        }
    }

    private void SubscribeToResolutionManager()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnCaseResolved -=
                RefreshEvidenceVisibility;
        }

        subscribedManager = CaseResolutionManager.Instance;

        if (subscribedManager != null)
        {
            subscribedManager.OnCaseResolved +=
                RefreshEvidenceVisibility;
        }
    }

    public void RevealDocuments()
    {
        if (JournalManager.Instance == null)
        {
            Debug.LogError(
                "MotelEvidenceReveal: JournalManager not found.",
                this
            );

            return;
        }

        if (!JournalManager.Instance.HasInformation(PackageID))
            return;

        RefreshEvidenceVisibility();
    }

    private void RefreshEvidenceVisibility()
    {
        // Case resolution takes priority over
        // all previous desk states.
        bool caseResolved =
            CaseResolutionManager.Instance != null &&
            CaseResolutionManager.Instance.IsCaseResolved;

        if (caseResolved)
        {
            SetEvidenceVisibility(false, false);
            return;
        }

        if (JournalManager.Instance == null)
        {
            Debug.LogWarning(
                "MotelEvidenceReveal: Waiting for JournalManager.",
                this
            );

            return;
        }

        bool packageDiscovered =
            JournalManager.Instance.HasInformation(PackageID);

        SetEvidenceVisibility(
            !packageDiscovered,
            packageDiscovered
        );
    }

    private void SetEvidenceVisibility(
        bool packageVisible,
        bool documentsVisible)
    {
        if (anonymousPackage != null)
            anonymousPackage.SetActive(packageVisible);

        if (maintenanceRecord != null)
            maintenanceRecord.SetActive(documentsVisible);

        if (workOrderFragment != null)
            workOrderFragment.SetActive(documentsVisible);

        if (anonymousNote != null)
            anonymousNote.SetActive(documentsVisible);
    }

    private void OnDestroy()
    {
        if (subscribedManager != null)
        {
            subscribedManager.OnCaseResolved -=
                RefreshEvidenceVisibility;
        }
    }
}
