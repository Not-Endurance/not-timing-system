using NoTiming.Application.Contracts.Access;

namespace NoTiming.Ui.Blazor.Features.ManageUserRoles;

public static class UserRoleLabels
{
    public static string Of(string? role)
    {
        return role switch
        {
            UserRoles.ADMIN => Admin_string,
            UserRoles.OWNER => Owner_string,
            UserRoles.MANAGER => Manager_string,
            _ => No_role_string,
        };
    }

    public static string PluralOf(string role)
    {
        return role switch
        {
            UserRoles.ADMIN => Admins_string,
            UserRoles.OWNER => Owners_string,
            UserRoles.MANAGER => Managers_string,
            _ => role,
        };
    }
}
