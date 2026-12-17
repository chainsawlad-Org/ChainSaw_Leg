namespace ChainSawLeg.Features.Dialogue
{
    public enum DialogueStartFailure
    {
        None,
        InvalidRequest,
        DialogueNotFound,
        ParticipantBusy,
        UiDialogueAlreadyActive,
        StoryDialogueAlreadyActive,
        BackgroundDialogueBlocked,
        SessionConflict
    }
}