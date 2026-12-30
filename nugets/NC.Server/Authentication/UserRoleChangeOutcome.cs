namespace NC.Server.Authentication;

public enum UserRoleChangeOutcome
{
    Changed,
    Refused,
    UserNotFound,
    Conflict,
}
