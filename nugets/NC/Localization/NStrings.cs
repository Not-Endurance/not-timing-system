using static NC.Localization.LocalizationHelper;
// ReSharper disable InconsistentNaming

#pragma warning disable IDE1006 // Naming Styles
#pragma warning disable NA0004 // Member spacing rule violation
namespace NC.Localization;

public static class NStrings
{
    public static string Localize(Enum value)
    {
        return LocalizeEnum(value);
    }

    public static string hash_string => LocalizeString("#");
    public static string X_string => LocalizeString("X");
    public static string Create_string => LocalizeString(nameof(Create_string));
    public static string Back_string => LocalizeString(nameof(Back_string));
    public static string Update_string => LocalizeString(nameof(Update_string));
    public static string Updated_string => LocalizeString(nameof(Updated_string));
    public static string Delete_string => LocalizeString(nameof(Delete_string));
    public static string Cascading_Delete_string => LocalizeString(nameof(Cascading_Delete_string));
    public static string Print_string => LocalizeString(nameof(Print_string));
    public static string Print_scale_string => LocalizeString(nameof(Print_scale_string));
    public static string Page_format_string => LocalizeString(nameof(Page_format_string));
    public static string Orientation_string => LocalizeString(nameof(Orientation_string));
    public static string Date_string => LocalizeString(nameof(Date_string));
    public static string Time_string => LocalizeString(nameof(Time_string));
    public static string Export_string => LocalizeString(nameof(Export_string));
    public static string Print_Preview_string => LocalizeString(nameof(Print_Preview_string));
    public static string Search_string => LocalizeString(nameof(Search_string));
    public static string Yes_string => LocalizeString(nameof(Yes_string));
    public static string Cancel_string => LocalizeString(nameof(Cancel_string));
    public static string Field_1_is_required_on_2_string => LocalizeString(nameof(Field_1_is_required_on_2_string));
    public static string List_is_empty_string => LocalizeString(nameof(List_is_empty_string));
    public static string Add_string => LocalizeString(nameof(Add_string));
    public static string Are_you_sure_you_want_to_remove__the_snapshot_will_be_lost_string =>
        LocalizeString(nameof(Are_you_sure_you_want_to_remove__the_snapshot_will_be_lost_string));
    public static string Are_you_sure_you_want_to_delete_0_string =>
        LocalizeString(nameof(Are_you_sure_you_want_to_delete_0_string));
    public static string Cascading_delete_confirmation_prefix_string =>
        LocalizeString(nameof(Cascading_delete_confirmation_prefix_string));
    public static string Cascading_delete_warning_string => LocalizeString(nameof(Cascading_delete_warning_string));
    public static string Affected_resources_string => LocalizeString(nameof(Affected_resources_string));
    public static string Cannot_connect_to_server_string => LocalizeString(nameof(Cannot_connect_to_server_string));
    public static string Language_string => LocalizeString(nameof(Language_string));
    public static string Upload_string => LocalizeString(nameof(Upload_string));
    public static string Delete_selection_string => LocalizeString(nameof(Delete_selection_string));
    public static string Image_browser_string => LocalizeString(nameof(Image_browser_string));
    public static string Image_browser_empty_string => LocalizeString(nameof(Image_browser_empty_string));
    public static string Use_image_string => LocalizeString(nameof(Use_image_string));
    public static string Empty_string => LocalizeString(nameof(Empty_string));
    public static string Login_string => LocalizeString(nameof(Login_string));
    public static string Sign_in_to_continue_string => LocalizeString(nameof(Sign_in_to_continue_string));
    public static string Sign_in_with_Microsoft_string => LocalizeString(nameof(Sign_in_with_Microsoft_string));
    public static string Register_string => LocalizeString(nameof(Register_string));
    public static string Confirm_action_string => LocalizeString(nameof(Confirm_action_string));
    public static string Code_not_right_or_expired_string =>
        LocalizeString(nameof(Code_not_right_or_expired_string));
    public static string Too_many_codes_requested_string => LocalizeString(nameof(Too_many_codes_requested_string));
    public static string Request_could_not_be_checked_string =>
        LocalizeString(nameof(Request_could_not_be_checked_string));
    public static string Check_details_string => LocalizeString(nameof(Check_details_string));
    public static string Sign_in_string => LocalizeString(nameof(Sign_in_string));
    public static string Email_string => LocalizeString(nameof(Email_string));
    public static string Send_me_a_code_string => LocalizeString(nameof(Send_me_a_code_string));
    public static string Enter_six_digit_code_string => LocalizeString(nameof(Enter_six_digit_code_string));
    public static string Code_string => LocalizeString(nameof(Code_string));
    public static string Account_string => LocalizeString(nameof(Account_string));
    public static string Add_passkey_to_device_string => LocalizeString(nameof(Add_passkey_to_device_string));
    public static string Added_on_string => LocalizeString(nameof(Added_on_string));
    public static string Browser_cannot_use_passkeys_sign_in_with_code_string =>
        LocalizeString(nameof(Browser_cannot_use_passkeys_sign_in_with_code_string));
    public static string Browser_cannot_use_passkeys_string =>
        LocalizeString(nameof(Browser_cannot_use_passkeys_string));
    public static string Create_account_string => LocalizeString(nameof(Create_account_string));
    public static string Create_an_account_string => LocalizeString(nameof(Create_an_account_string));
    public static string Description_hint_string => LocalizeString(nameof(Description_hint_string));
    public static string Description_required_string => LocalizeString(nameof(Description_required_string));
    public static string Description_string => LocalizeString(nameof(Description_string));
    public static string First_name_string => LocalizeString(nameof(First_name_string));
    public static string I_already_have_an_account_string =>
        LocalizeString(nameof(I_already_have_an_account_string));
    public static string I_understand_string => LocalizeString(nameof(I_understand_string));
    public static string Last_name_string => LocalizeString(nameof(Last_name_string));
    public static string Last_used_string => LocalizeString(nameof(Last_used_string));
    public static string Never_used_string => LocalizeString(nameof(Never_used_string));
    public static string Not_now_string => LocalizeString(nameof(Not_now_string));
    public static string Passkey_device_question_string => LocalizeString(nameof(Passkey_device_question_string));
    public static string Passkey_explanation_string => LocalizeString(nameof(Passkey_explanation_string));
    public static string Passkey_not_accepted_string => LocalizeString(nameof(Passkey_not_accepted_string));
    public static string Passkey_not_added_string => LocalizeString(nameof(Passkey_not_added_string));
    public static string Passkey_not_used_string => LocalizeString(nameof(Passkey_not_used_string));
    public static string Passkey_prompt_string => LocalizeString(nameof(Passkey_prompt_string));
    public static string Passkey_shared_device_warning_string =>
        LocalizeString(nameof(Passkey_shared_device_warning_string));
    public static string Passkeys_string => LocalizeString(nameof(Passkeys_string));
    public static string Privacy_email_use_string => LocalizeString(nameof(Privacy_email_use_string));
    public static string Remove_passkey_confirmation_string =>
        LocalizeString(nameof(Remove_passkey_confirmation_string));
    public static string Remove_string => LocalizeString(nameof(Remove_string));
    public static string Rename_string => LocalizeString(nameof(Rename_string));
    public static string Save_string => LocalizeString(nameof(Save_string));
    public static string Sign_Out_string => LocalizeString(nameof(Sign_Out_string));
    public static string Sign_in_faster_next_time_string => LocalizeString(nameof(Sign_in_faster_next_time_string));
    public static string Sign_in_to_manage_passkeys_string =>
        LocalizeString(nameof(Sign_in_to_manage_passkeys_string));
    public static string Sign_in_with_code_string => LocalizeString(nameof(Sign_in_with_code_string));
    public static string Sign_in_with_passkey_string => LocalizeString(nameof(Sign_in_with_passkey_string));
    public static string Type_phrase_to_enable_string => LocalizeString(nameof(Type_phrase_to_enable_string));
    public static string Welcome_string => LocalizeString(nameof(Welcome_string));

    public static string? Validation_errors_string => LocalizeString(nameof(Validation_errors_string));
}
#pragma warning restore NA0004
#pragma warning restore IDE1006
