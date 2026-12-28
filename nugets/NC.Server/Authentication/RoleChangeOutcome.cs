namespace NC.Server.Authentication;

public enum RoleChangeOutcome
{
    Changed,
    Refused,
    UserNotFound,
    Conflict,
}
