
namespace RPG.Dialogue;

public enum DialogueResults
{
    OptionA,
    OptionB,
    OptionC,
    OptionD,
}

internal enum DialogueStates
{
    Queued,
    Playing,
    Finished,
    Cancelled,
}
