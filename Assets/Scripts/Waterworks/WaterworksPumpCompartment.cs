
using System.Collections.Generic;
using UnityEngine;

public class WaterworksPumpCompartment : Interactable
{
    private const string RequiredInformation =
        "chamber_pump_cover_marks";

    private const string CoverEvidenceID =
        "chamber_pump_cover_marks";

    private const string EnvelopeEvidenceID =
        "chamber_concealed_access_note";

    private const string Source =
        "Waterworks Lower Chamber L-02";

    [Header("Maintenance Cover Visuals")]
    [SerializeField] private GameObject attachedCover;
    [SerializeField] private GameObject removedCover;


    private void Start()
    {
        RefreshVisuals();
    }

    private void RefreshVisuals()
    {
        JournalManager journal = JournalManager.Instance;

        bool coverRemoved = journal != null &&
            journal.HasInformation(EnvelopeEvidenceID);

        if (attachedCover != null)
            attachedCover.SetActive(!coverRemoved);

        if (removedCover != null)
            removedCover.SetActive(coverRemoved);
    }

    public override void Interact()
    {
        JournalManager journal = JournalManager.Instance;
        DialogueManager dialogue = DialogueManager.Instance;

        if (journal == null || dialogue == null)
            return;

        bool hasCoverObservation =
            journal.HasInformation(CoverEvidenceID);

        bool canOpen =
            journal.HasInformation(RequiredInformation);

        bool hasEnvelope =
            journal.HasInformation(EnvelopeEvidenceID);

        var choices = new List<DialogueChoice>();

        if (!hasCoverObservation)
        {
            choices.Add(new DialogueChoice(
                "Examine the pump maintenance cover",
                "The cover is coated in dust, but the metal " +
                "around several fasteners is scratched. " +
                "It doesn't sit entirely flush.",
                () => journal.AddEntry(
                    CoverEvidenceID,
                    "Marks on Pump Maintenance Cover",
                    "The pump's maintenance cover has scratched " +
                    "fasteners and sits unevenly against its housing.",
                    "Observation",
                    Source
                )
            ));
        }

        if (canOpen && !hasEnvelope)
        {
            if (!InvestigationState.HasFlag(InvestigationState.PumpCoverInspected))
            {
                choices.Add(new DialogueChoice(
                    "Inspect the cover's retaining mechanism",
                    "Most fasteners are loose or missing. " +
                    "One retaining fastener still holds the " +
                    "cover in place.",
                    () => InvestigationState.SetFlag(InvestigationState.PumpCoverInspected)
                ));
            }
            else if (!InvestigationState.HasFlag(InvestigationState.PumpFastenerReleased))
            {
                choices.Add(new DialogueChoice(
                    "Release the remaining fastener",
                    "The fastener turns with some resistance. " +
                    "The maintenance cover is now free.",
                    () => InvestigationState.SetFlag(InvestigationState.PumpFastenerReleased)
                ));
            }
            else
            {
                choices.Add(new DialogueChoice(
                    "Remove the cover and inspect inside",
                    "Behind the cover is a shallow service " +
                    "compartment. There is a paper envelope. " +
                    "Inside is a folded maintenance note dated " +
                    "October 17, 1991.",
                    () =>
                    {
                        journal.AddEntry(
                            EnvelopeEvidenceID,
                            "Concealed October 1991 Access Note",
                            "A note hidden behind the pump cover refers to " +
                            "an evening access request for the lower service " +
                            "area on October 17, 1991. The requester is unnamed.",
                            "Evidence",
                            Source
                        );

                        RefreshVisuals();
                    }
                ));
            }
        }

        if (hasEnvelope)
        {
            choices.Add(new DialogueChoice(
                "Reexamine the service compartment",
                "The shallow compartment is otherwise empty. " +
                "The note's date and reference to evening " +
                "access remain its most significant details."
            ));
        }

        if (choices.Count == 0)
        {
            choices.Add(new DialogueChoice(
                "Inspect the old pump",
                "The machinery is inactive. Its maintenance " +
                "cover shows signs of previous handling."
            ));
        }

        dialogue.ShowObjectInteraction(
            "Old Pump Equipment",
            hasEnvelope
                ? "The maintenance compartment has been examined."
                : canOpen
                    ? "The cover may conceal a small service space."
                    : "An old pump assembly stands against the wall.",
            choices
        );
    }
}
