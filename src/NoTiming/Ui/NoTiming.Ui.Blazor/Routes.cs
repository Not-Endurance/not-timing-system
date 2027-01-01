namespace NoTiming.Ui.Blazor;

public static class Routes
{
    // The dashboard had the address in FORMER_DASHBOARD_PAGE before. It still opens it, for the links people saved.
    public const string HOME = "";
    public const string SNAPSHOT_PAGE = "snapshot";
    public const string VET_GATE_PAGE = "vet-gate";
    public const string STARTLIST_PAGE = "startlist";
    public const string ARRIVELIST_PAGE = "arrivelist";
    public const string PRESENTLIST_PAGE = "presentlist";
    public const string DASHBOARD_PAGE = "dashboard";
    public const string FORMER_DASHBOARD_PAGE = "performance";
    public const string PROFILE_PAGE = "profile";
    public const string USER_ROLES_PAGE = "user-roles";
    public const string REGISTER_PAGE = "register";
    public const string TRACK_RECORD_PAGE = "track-record";
    public const string PAST_EVENTS_PAGE = "past-events";
    public const string PAST_EVENT_DETAILS_PAGE = "past-events/{eventId:int}";
}
