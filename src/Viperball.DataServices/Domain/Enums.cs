namespace Viperball.DataServices.Domain;

public enum GameStatus
{
    NeedsReview,
    ReadyForCertification,
    Certified
}

public enum TeamSide
{
    Home,
    Away
}

public enum ExceptionSeverity
{
    Warning,
    Error
}

public enum ExceptionStatus
{
    Open,
    Resolved,
    Waived
}

public enum BatchStatus
{
    Processing,
    Completed,
    Duplicate,
    Failed
}
