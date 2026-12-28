using NoTiming.Application.Contracts.Access;

namespace NoTiming.Ui.Blazor.Features.Roles;

public static class RoleLabels
{
    public static string Of(string? role)
    {
        return role switch
        {
            AccessRoles.ADMIN => Admin_string,
            AccessRoles.OWNER => Owner_string,
            AccessRoles.MANAGER => Manager_string,
            _ => No_role_string,
        };
    }

    public static string PluralOf(string role)
    {
        return role switch
        {
            AccessRoles.ADMIN => Admins_string,
            AccessRoles.OWNER => Owners_string,
            AccessRoles.MANAGER => Managers_string,
            _ => role,
        };
    }
}
