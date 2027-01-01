using static NC.Localization.LocalizationHelper;
// ReSharper disable InconsistentNaming

#pragma warning disable IDE1006 // Naming Styles
#pragma warning disable IDE0130 // Namespace does not match folder structure
#pragma warning disable NA0004 // Member spacing rule violation

namespace NoTiming.Shared.Localization
{
    public static class NoTimingStrings
    {
        public static string km_string => LocalizeString(nameof(km_string));
        public static string hrs_string => LocalizeString(nameof(hrs_string));
        public static string Athlete_FEI_ID_must_be_numeric_value_string =>
            LocalizeString(nameof(Athlete_FEI_ID_must_be_numeric_value_string));
        public static string Reset_Timing_string => LocalizeString(nameof(Reset_Timing_string));
        public static string Export_FEI_string => LocalizeString(nameof(Export_FEI_string));
        public static string rest_string => LocalizeString(nameof(rest_string));
        public static string ARR_string => LocalizeString(nameof(ARR_string));
        public static string IN_string => LocalizeString(nameof(IN_string));
        public static string complete_string => LocalizeString(nameof(complete_string));
        public static string min_string => LocalizeString(nameof(min_string));
        public static string max_string => LocalizeString(nameof(max_string));
        public static string km_per_hour_string => LocalizeString(nameof(km_per_hour_string));
        public static string Min_value_is_1_minute_string => LocalizeString(nameof(Min_value_is_1_minute_string));
        public static string Distance_cannot_be_zero_or_less_string =>
            LocalizeString(nameof(Distance_cannot_be_zero_or_less_string));
        public static string Setup_string => LocalizeString(nameof(Setup_string));
        public static string Dashboard_string => LocalizeString(nameof(Dashboard_string));
        public static string Athletes_and_Horses_string => LocalizeString(nameof(Athletes_and_Horses_string));
        public static string Combinations_string => LocalizeString(nameof(Combinations_string));
        public static string Clubs_string => LocalizeString(nameof(Clubs_string));
        public static string Club_string => LocalizeString(nameof(Club_string));
        public static string Startlist_string => LocalizeString(nameof(Startlist_string));
        public static string Arrivelist_string => LocalizeString(nameof(Arrivelist_string));
        public static string Presentlist_string => LocalizeString(nameof(Presentlist_string));
        public static string Ranklist_string => LocalizeString(nameof(Ranklist_string));
        public static string Handouts_string => LocalizeString(nameof(Handouts_string));
        public static string Download_string => LocalizeString(nameof(Download_string));
        public static string Download_file_string => LocalizeString(nameof(Download_file_string));
        public static string Print_scale_string => LocalizeString(nameof(Print_scale_string));
        public static string Page_format_string => LocalizeString(nameof(Page_format_string));
        public static string Orientation_string => LocalizeString(nameof(Orientation_string));
        public static string Landscape_string => LocalizeString(nameof(Landscape_string));
        public static string Portrait_string => LocalizeString(nameof(Portrait_string));
        public static string Generating_PDF_string => LocalizeString(nameof(Generating_PDF_string));
        public static string Generated_by_NoTiming_System_v_string =>
            LocalizeString(nameof(Generated_by_NoTiming_System_v_string));
        public static string Failed_to_Qualify_Reason_string => LocalizeString(nameof(Failed_to_Qualify_Reason_string));
        public static string Disqualify_Reason_string => LocalizeString(nameof(Disqualify_Reason_string));
        public static string Select_a_reason_string => LocalizeString(nameof(Select_a_reason_string));
        public static string Reason_string => LocalizeString(nameof(Reason_string));
        public static string Print_confirmation_string => LocalizeString(nameof(Print_confirmation_string));
        public static string Are_handouts_printed_successfully_Yes_will_delete_all_handouts_This_cannot_be_undone_string =>
            LocalizeString(
                nameof(Are_handouts_printed_successfully_Yes_will_delete_all_handouts_This_cannot_be_undone_string)
            );
        public static string Edit_times_string => LocalizeString(nameof(Edit_times_string));
        public static string Total_string => LocalizeString(nameof(Total_string));
        public static string Finished_at_colon_string => LocalizeString(nameof(Finished_at_colon_string));
        public static string Ride_time_in_hours_colon_string => LocalizeString(nameof(Ride_time_in_hours_colon_string));
        public static string Incomplete_string => LocalizeString(nameof(Incomplete_string));
        public static string Protocol_string => LocalizeString(nameof(Protocol_string));
        public static string Rank_string => LocalizeString(nameof(Rank_string));
        public static string Combination_string => LocalizeString(nameof(Combination_string));
        public static string Arrival_string => LocalizeString(nameof(Arrival_string));
        public static string Speed_string => LocalizeString(nameof(Speed_string));
        public static string Loop_string => LocalizeString(nameof(Loop_string));
        public static string Recovery_string => LocalizeString(nameof(Recovery_string));
        public static string Stage_string => LocalizeString(nameof(Stage_string));
        public static string Search_by_ID_colon_string => LocalizeString(nameof(Search_by_ID_colon_string));
        public static string Search_by_name_colon_string => LocalizeString(nameof(Search_by_name_colon_string));
        public static string Event_string => LocalizeString(nameof(Event_string));
        public static string Configure_events_string => LocalizeString(nameof(Configure_events_string));
        public static string Select_event_string => LocalizeString(nameof(Select_event_string));
        public static string Change_event_string => LocalizeString(nameof(Change_event_string));
        public static string Stages_string => LocalizeString(nameof(Stages_string));
        public static string Ride_string => LocalizeString(nameof(Ride_string));
        public static string Not_ranked_string => LocalizeString(nameof(Not_ranked_string));
        public static string Name_string => LocalizeString(nameof(Name_string));
        public static string Name_in_English_string => LocalizeString(nameof(Name_in_English_string));
        public static string Middle_name_string => LocalizeString(nameof(Middle_name_string));
        public static string Combination_Number_string => LocalizeString(nameof(Combination_Number_string));
        public static string Location_string => LocalizeString(nameof(Location_string));
        public static string Place_string => LocalizeString(nameof(Place_string));
        public static string Country_string => LocalizeString(nameof(Country_string));
        public static string Connection_Status_string => LocalizeString(nameof(Connection_Status_string));
        public static string Connected_string => LocalizeString(nameof(Connected_string));
        public static string Witnesses_connected__colon_string =>
            LocalizeString(nameof(Witnesses_connected__colon_string));
        public static string Loops_string => LocalizeString(nameof(Loops_string));
        public static string Settings_string => LocalizeString(nameof(Settings_string));
        public static string Start_string => LocalizeString(nameof(Start_string));
        public static string Invalid_setup_string => LocalizeString(nameof(Invalid_setup_string));
        public static string Start_validation_invalid_setup_title_string =>
            LocalizeString(nameof(Start_validation_invalid_setup_title_string));
        public static string Start_validation_invalid_setup_description_string =>
            LocalizeString(nameof(Start_validation_invalid_setup_description_string));
        public static string Start_validation_issue_different_phase_configurations_string =>
            LocalizeString(nameof(Start_validation_issue_different_phase_configurations_string));
        public static string Start_validation_issue_explanation_string =>
            LocalizeString(nameof(Start_validation_issue_explanation_string));
        public static string Remove_from__string => LocalizeString(nameof(Remove_from__string));
        public static string Reset_string => LocalizeString(nameof(Reset_string));
        public static string Confirm_string => LocalizeString(nameof(Confirm_string));
        public static string Hard_reset_string => LocalizeString(nameof(Hard_reset_string));
        public static string Soft_reset_string => LocalizeString(nameof(Soft_reset_string));
        public static string Disconnect_from_current_Event => LocalizeString(nameof(Disconnect_from_current_Event));
        public static string Reset_Timing_this_will_DELETE_Timing_data =>
            LocalizeString(nameof(Reset_Timing_this_will_DELETE_Timing_data));
        public static string Are_you_sure_you_want_to_reset_This_will_permanently_delete_Snapshots_Rankings_Protocols_and_Handouts_string =>
            LocalizeString(
                nameof(
                    Are_you_sure_you_want_to_reset_This_will_permanently_delete_Snapshots_Rankings_Protocols_and_Handouts_string
                )
            );
        public static string This_action_is_final_There_is_no_recovery_string =>
            LocalizeString(nameof(This_action_is_final_There_is_no_recovery_string));
        public static string Confirmation_code_string => LocalizeString(nameof(Confirmation_code_string));
        public static string Setup_configuration_will_not_be_deleted_string =>
            LocalizeString(nameof(Setup_configuration_will_not_be_deleted_string));
        public static string Deactivate_Event_string => LocalizeString(nameof(Deactivate_Event_string));
        public static string Deactivate_event_instructions_string =>
            LocalizeString(nameof(Deactivate_event_instructions_string));
        public static string Type_1338_to_enable_confirmation_string =>
            LocalizeString(nameof(Type_1338_to_enable_confirmation_string));
        public static string Configure_Event_string => LocalizeString(nameof(Configure_Event_string));
        public static string Configure_Competition_string => LocalizeString(nameof(Configure_Competition_string));
        public static string Configure_Club_string => LocalizeString(nameof(Configure_Club_string));
        public static string Configure_Horse_string => LocalizeString(nameof(Configure_Horse_string));
        public static string Configure_Athlete_string => LocalizeString(nameof(Configure_Athlete_string));
        public static string Configure_Combinations_string => LocalizeString(nameof(Configure_Combinations_string));
        public static string Configure_Participation_string => LocalizeString(nameof(Configure_Participation_string));
        public static string Create_Custom_Ranking_string => LocalizeString(nameof(Create_Custom_Ranking_string));
        public static string Optionally_select_existing_ranking_to_prepopulate_the_form_string =>
            LocalizeString(nameof(Optionally_select_existing_ranking_to_prepopulate_the_form_string));
        public static string Select_participation_to_add_string =>
            LocalizeString(nameof(Select_participation_to_add_string));
        public static string Configure_Official_string => LocalizeString(nameof(Configure_Official_string));
        public static string Configure_Operator_string => LocalizeString(nameof(Configure_Operator_string));
        public static string Configure_Loops_string => LocalizeString(nameof(Configure_Loops_string));
        public static string Process_string => LocalizeString(nameof(Process_string));
        public static string Representation_string => LocalizeString(nameof(Representation_string));
        public static string Required_Inspection_string => LocalizeString(nameof(Required_Inspection_string));
        public static string Manual_handout_strings => LocalizeString(nameof(Manual_handout_strings));
        public static string Template_ranking_string => LocalizeString(nameof(Template_ranking_string));
        public static string Handouts_list_empty_message_string =>
            LocalizeString(nameof(Handouts_list_empty_message_string));
        public static string History_string => LocalizeString(nameof(History_string));
        public static string Past_events_string => LocalizeString(nameof(Past_events_string));
        public static string Required_inspection_is_compulsory_string =>
            LocalizeString(nameof(Required_inspection_is_compulsory_string));
        public static string Cannot_disable_Reinspection_because_time_of_Reinspection_is_already_present_string =>
            LocalizeString(nameof(Cannot_disable_Reinspection_because_time_of_Reinspection_is_already_present_string));
        public static string Cannot_request_Required_Inspection_without_Representation_time_string =>
            LocalizeString(nameof(Cannot_request_Required_Inspection_without_Representation_time_string));
        public static string Please_provide_reason_to_eliminate_as__ =>
            LocalizeString(nameof(Please_provide_reason_to_eliminate_as__));
        public static string Select_FTQ_codes => LocalizeString(nameof(Select_FTQ_codes));
        public static string Official__already_exists => LocalizeString(nameof(Official__already_exists));
        public static string Competition__already_exists => LocalizeString(nameof(Competition__already_exists));
        public static string Loop_distance__already_exists => LocalizeString(nameof(Loop_distance__already_exists));
        public static string Combination_number__already_exists =>
            LocalizeString(nameof(Combination_number__already_exists));
        public static string Combination_athlete__already_exists =>
            LocalizeString(nameof(Combination_athlete__already_exists));
        public static string Combination_horse__already_exists =>
            LocalizeString(nameof(Combination_horse__already_exists));
        public static string Athletes_string => LocalizeString(nameof(Athletes_string));
        public static string Horses_string => LocalizeString(nameof(Horses_string));
        public static string Competitions_string => LocalizeString(nameof(Competitions_string));
        public static string Officials_string => LocalizeString(nameof(Officials_string));
        public static string Operators_string => LocalizeString(nameof(Operators_string));
        public static string Phases_string => LocalizeString(nameof(Phases_string));
        public static string Participations_string => LocalizeString(nameof(Participations_string));
        public static string Athlete_string => LocalizeString(nameof(Athlete_string));
        public static string Horse_string => LocalizeString(nameof(Horse_string));
        public static string Operator_string => LocalizeString(nameof(Operator_string));
        public static string Loop_speed_min_string => LocalizeString(nameof(Loop_speed_min_string));
        public static string Loop_speed_max_string => LocalizeString(nameof(Loop_speed_max_string));
        public static string Phase_speed_min_string => LocalizeString(nameof(Phase_speed_min_string));
        public static string Phase_speed_max_string => LocalizeString(nameof(Phase_speed_max_string));
        public static string Loop_average_speed_min_string => LocalizeString(nameof(Loop_average_speed_min_string));
        public static string Loop_average_speed_max_string => LocalizeString(nameof(Loop_average_speed_max_string));
        public static string Phase_average_speed_min_string => LocalizeString(nameof(Phase_average_speed_min_string));
        public static string Phase_average_speed_max_string => LocalizeString(nameof(Phase_average_speed_max_string));
        public static string Speed_limits_string => LocalizeString(nameof(Speed_limits_string));
        public static string Speed_limits_helper_string => LocalizeString(nameof(Speed_limits_helper_string));
        public static string Average_speed_limits_string => LocalizeString(nameof(Average_speed_limits_string));
        public static string Average_speed_limits_helper_string =>
            LocalizeString(nameof(Average_speed_limits_helper_string));
        public static string Loop_speed_min_helper_string => LocalizeString(nameof(Loop_speed_min_helper_string));
        public static string Loop_speed_max_helper_string => LocalizeString(nameof(Loop_speed_max_helper_string));
        public static string Phase_speed_min_helper_string => LocalizeString(nameof(Phase_speed_min_helper_string));
        public static string Phase_speed_max_helper_string => LocalizeString(nameof(Phase_speed_max_helper_string));
        public static string Loop_average_speed_min_helper_string =>
            LocalizeString(nameof(Loop_average_speed_min_helper_string));
        public static string Loop_average_speed_max_helper_string =>
            LocalizeString(nameof(Loop_average_speed_max_helper_string));
        public static string Phase_average_speed_min_helper_string =>
            LocalizeString(nameof(Phase_average_speed_min_helper_string));
        public static string Phase_average_speed_max_helper_string =>
            LocalizeString(nameof(Phase_average_speed_max_helper_string));
        public static string Strictest_restriction_wins_helper_string =>
            LocalizeString(nameof(Strictest_restriction_wins_helper_string));
        public static string English_names_string => LocalizeString(nameof(English_names_string));
        public static string Automatic_CRI_string => LocalizeString(nameof(Automatic_CRI_string));
        public static string Require_Compulsory_Inspection_string =>
            LocalizeString(nameof(Require_Compulsory_Inspection_string));
        public static string Official_Role_string => LocalizeString(nameof(Official_Role_string));
        public static string Select_a_role_string => LocalizeString(nameof(Select_a_role_string));
        public static string Is_not_ranked_string => LocalizeString(nameof(Is_not_ranked_string));
        public static string Custom_ranking_string => LocalizeString(nameof(Custom_ranking_string));
        public static string Override_Start_Time_string => LocalizeString(nameof(Override_Start_Time_string));
        public static string Start_Time_string => LocalizeString(nameof(Start_Time_string));
        public static string Max_Speed_string => LocalizeString(nameof(Max_Speed_string));
        public static string Min_Speed_string => LocalizeString(nameof(Min_Speed_string));
        public static string Max_Speed_Restriction_string => LocalizeString(nameof(Max_Speed_Restriction_string));
        public static string Min_Speed_Restriction_string => LocalizeString(nameof(Min_Speed_Restriction_string));
        public static string Max_Speed_Override_string => LocalizeString(nameof(Max_Speed_Override_string));
        public static string Min_Speed_Override_string => LocalizeString(nameof(Min_Speed_Override_string));
        public static string Applies_to_all_Participations_added_to_the_competition_when_set_string =>
            LocalizeString(nameof(Applies_to_all_Participations_added_to_the_competition_when_set_string));
        public static string Presentation_string => LocalizeString(nameof(Presentation_string));
        public static string Loop_distance_string => LocalizeString(nameof(Loop_distance_string));
        public static string Select_a_loop_string => LocalizeString(nameof(Select_a_loop_string));
        public static string Recovery_time_string => LocalizeString(nameof(Recovery_time_string));
        public static string Rest_time_string => LocalizeString(nameof(Rest_time_string));
        public static string __cannot_be_sooner_than__string => LocalizeString(nameof(__cannot_be_sooner_than__string));
        public static string Number_string => LocalizeString(nameof(Number_string));
        public static string Type_string => LocalizeString(nameof(Type_string));
        public static string Category_string => LocalizeString(nameof(Category_string));
        public static string FEI_ID_string => LocalizeString(nameof(FEI_ID_string));
        public static string Actions_string => LocalizeString(nameof(Actions_string));
        public static string FEI_Show_ID_string => LocalizeString(nameof(FEI_Show_ID_string));
        public static string FEI_Show_ID_helper_text_string => LocalizeString(nameof(FEI_Show_ID_helper_text_string));
        public static string FEI_Event_ID_string => LocalizeString(nameof(FEI_Event_ID_string));
        public static string Locate_FEI_Show_data_instructions_string =>
            LocalizeString(nameof(Locate_FEI_Show_data_instructions_string));
        public static string FEI_Event_Code_helper_text_string =>
            LocalizeString(nameof(FEI_Event_Code_helper_text_string));
        public static string FEI_Competition_ID_helper_text_string =>
            LocalizeString(nameof(FEI_Competition_ID_helper_text_string));
        public static string FEI_Rule_helper_text_string => LocalizeString(nameof(FEI_Rule_helper_text_string));
        public static string FEI_Schedule_Number_helper_text_string =>
            LocalizeString(nameof(FEI_Schedule_Number_helper_text_string));
        public static string Missing_FEI_export_configurations_colon__ =>
            LocalizeString(nameof(Missing_FEI_export_configurations_colon__));
        public static string FEI_Rule_string => LocalizeString(nameof(FEI_Rule_string));
        public static string FEI_Event_ID_helper_text_string => LocalizeString(nameof(FEI_Event_ID_helper_text_string));
        public static string FEI_Event_Code_string => LocalizeString(nameof(FEI_Event_Code_string));
        public static string FEI_Schedule_Number_string => LocalizeString(nameof(FEI_Schedule_Number_string));
        public static string FEI_Competition_ID_string => LocalizeString(nameof(FEI_Competition_ID_string));
        public static string Cannot_require_representation_without_presentation_time =>
            LocalizeString(nameof(Cannot_require_representation_without_presentation_time));
        public static string Invalid_phase_configuration_in_competition__missing_rest =>
            LocalizeString(nameof(Invalid_phase_configuration_in_competition__missing_rest));
        public static string Time_format_is_incorrect_hrs_colon_mins_colon_secs_string =>
            LocalizeString(nameof(Time_format_is_incorrect_hrs_colon_mins_colon_secs_string));
        public static string Null_or_malformed_string => LocalizeString(nameof(Null_or_malformed_string));
        public static string Fast_string => LocalizeString(nameof(Fast_string));
        public static string Average_string => LocalizeString(nameof(Average_string));
        public static string Slow_string => LocalizeString(nameof(Slow_string));
        public static string Average_speed => LocalizeString(nameof(Average_speed));
        public static string Eliminated_string => LocalizeString(nameof(Eliminated_string));
        public static string Competition_ongoing_string => LocalizeString(nameof(Competition_ongoing_string));
        public static string Cannot_select_another_event_before_disconnect__string =>
            LocalizeString(nameof(Cannot_select_another_event_before_disconnect__string));
        public static string Component_missing_required_value_string =>
            LocalizeString(nameof(Component_missing_required_value_string));
        public static string Home_string => LocalizeString(nameof(Home_string));
        public static string Login_string => LocalizeString(nameof(Login_string));
        public static string Login_page_string => LocalizeString(nameof(Login_page_string));
        public static string Snapshot_string => LocalizeString(nameof(Snapshot_string));
        public static string Snapshot_page_string => LocalizeString(nameof(Snapshot_page_string));
        public static string Resend_string => LocalizeString(nameof(Resend_string));
        public static string Vetin_string => LocalizeString(nameof(Vetin_string));
        public static string Participant_string => LocalizeString(nameof(Participant_string));
        public static string Username_string => LocalizeString(nameof(Username_string));
        public static string Password_string => LocalizeString(nameof(Password_string));
        public static string Send_snapshot_string => LocalizeString(nameof(Send_snapshot_string));
        public static string Select_participants_to_snapshot_string =>
            LocalizeString(nameof(Select_participants_to_snapshot_string));
        public static string Edit_timestamp_string => LocalizeString(nameof(Edit_timestamp_string));
        public static string Timestamp_string => LocalizeString(nameof(Timestamp_string));
        public static string Profile_page_string => LocalizeString(nameof(Profile_page_string));
        public static string Access_denied_string => LocalizeString(nameof(Access_denied_string));
        public static string Access_denied_next_steps => LocalizeString(nameof(Access_denied_next_steps));
        public static string Try_another_account_string => LocalizeString(nameof(Try_another_account_string));
        public static string Connect_string => LocalizeString(nameof(Connect_string));
        public static string Disconnect_string => LocalizeString(nameof(Disconnect_string));
        public static string Connected_to__string => LocalizeString(nameof(Connected_to__string));
        public static string Connected_to_string => LocalizeString(nameof(Connected_to_string));
        public static string Disconnected_from__string => LocalizeString(nameof(Disconnected_from__string));
        public static string Empty_event_list_message => LocalizeString(nameof(Empty_event_list_message));
        public static string Select_athlete_string => LocalizeString(nameof(Select_athlete_string));
        public static string Empty_performance_official_message =>
            LocalizeString(nameof(Empty_performance_official_message));
        public static string Empty_performance_competitor_message =>
            LocalizeString(nameof(Empty_performance_competitor_message));
        public static string Cannot_add_completed_participations_in_startlist =>
            LocalizeString(nameof(Cannot_add_completed_participations_in_startlist));
        public static string Arrive_string => LocalizeString(nameof(Arrive_string));
        public static string Represent_string => LocalizeString(nameof(Represent_string));
        public static string RI_string => LocalizeString(nameof(RI_string));
        public static string CRI_string => LocalizeString(nameof(CRI_string));
        public static string RI_Time_string => LocalizeString(nameof(RI_Time_string));
        public static string CRI_Time_string => LocalizeString(nameof(CRI_Time_string));
        public static string Loop_T_string => LocalizeString(nameof(Loop_T_string));
        public static string Phase_T_string => LocalizeString(nameof(Phase_T_string));
        public static string Loop_average_S_string => LocalizeString(nameof(Loop_average_S_string));
        public static string Phase_average_S_string => LocalizeString(nameof(Phase_average_S_string));
        public static string Loop_S_string => LocalizeString(nameof(Loop_S_string));
        public static string Phase_S_string => LocalizeString(nameof(Phase_S_string));
        public static string Start_In_string => LocalizeString(nameof(Start_In_string));
        public static string Load_string => LocalizeString(nameof(Load_string));
        public static string Search_string => LocalizeString(nameof(Search_string));
        public static string Configure_Phase_string => LocalizeString(nameof(Configure_Phase_string));
        public static string Configure_Combination_string => LocalizeString(nameof(Configure_Combination_string));
        public static string Configure_Clubs_string => LocalizeString(nameof(Configure_Clubs_string));
        public static string Eliminate_string => LocalizeString(nameof(Eliminate_string));
        public static string Restore_string => LocalizeString(nameof(Restore_string));
        public static string Sorry_theres_nothing_at_this_address_string =>
            LocalizeString(nameof(Sorry_theres_nothing_at_this_address_string));
        public static string This_page_redirects_to_Signin_string =>
            LocalizeString(nameof(This_page_redirects_to_Signin_string));
        public static string Signed_in_as__string => LocalizeString(nameof(Signed_in_as__string));
        public static string You_have___privileges_string => LocalizeString(nameof(You_have___privileges_string));
        public static string No_roles_assigned_string => LocalizeString(nameof(No_roles_assigned_string));
        public static string An_error_occurred_while_sending_snapshots_Please_try_again_string =>
            LocalizeString(nameof(An_error_occurred_while_sending_snapshots_Please_try_again_string));
        public static string This_device_could_not_keep_a_copy_Do_not_close_the_page_until_it_is_saved_string =>
            LocalizeString(nameof(This_device_could_not_keep_a_copy_Do_not_close_the_page_until_it_is_saved_string));
        public static string The_server_refused_to_save__It_is_kept_on_this_device_string =>
            LocalizeString(nameof(The_server_refused_to_save__It_is_kept_on_this_device_string));
        public static string Number__was_captured_twice_at__and__The_earlier_time_is_kept_string =>
            LocalizeString(nameof(Number__was_captured_twice_at__and__The_earlier_time_is_kept_string));
        public static string Times_not_saved_yet__string => LocalizeString(nameof(Times_not_saved_yet__string));
        public static string __is_already_recorded_at__string =>
            LocalizeString(nameof(__is_already_recorded_at__string));
        public static string The_participation_is_already_complete_string =>
            LocalizeString(nameof(The_participation_is_already_complete_string));
        public static string This_time_belongs_to_another_finish_line_string =>
            LocalizeString(nameof(This_time_belongs_to_another_finish_line_string));
        public static string No_participation_has_this_number_string =>
            LocalizeString(nameof(No_participation_has_this_number_string));
        public static string __recorded_Not_recorded___string =>
            LocalizeString(nameof(__recorded_Not_recorded___string));
        public static string Watch_string => LocalizeString(nameof(Watch_string));
        public static string Stop_watching_string => LocalizeString(nameof(Stop_watching_string));
        public static string Watched_string => LocalizeString(nameof(Watched_string));
        public static string Snapshots_sent_as__string => LocalizeString(nameof(Snapshots_sent_as__string));
        public static string Please_select_the_combination_string =>
            LocalizeString(nameof(Please_select_the_combination_string));
        public static string This_combination_already_has_a_handout_string =>
            LocalizeString(nameof(This_combination_already_has_a_handout_string));
        public static string Reason_is_required_string => LocalizeString(nameof(Reason_is_required_string));
        public static string Event_is_not_started_yet_string => LocalizeString(nameof(Event_is_not_started_yet_string));
        public static string File_uploaded_successfully_string =>
            LocalizeString(nameof(File_uploaded_successfully_string));
        public static string Cannot_delete_default_image_string =>
            LocalizeString(nameof(Cannot_delete_default_image_string));
        public static string Deleting_used_record_string => LocalizeString(nameof(Deleting_used_record_string));
        public static string Cascading_delete_confirmation_prefix_string =>
            LocalizeString(nameof(Cascading_delete_confirmation_prefix_string));
        public static string Cascading_delete_warning_string => LocalizeString(nameof(Cascading_delete_warning_string));
        public static string Affected_resources_string => LocalizeString(nameof(Affected_resources_string));
        public static string Image_deleted_string => LocalizeString(nameof(Image_deleted_string));
        public static string File_not_found_string => LocalizeString(nameof(File_not_found_string));
        public static string Configure_events_cannot_be_deleted_string =>
            LocalizeString(nameof(Configure_events_cannot_be_deleted_string));
        public static string Is_on_time_for_Presentation_Inspection_string =>
            LocalizeString(nameof(Is_on_time_for_Presentation_Inspection_string));
        public static string User_roles_string => LocalizeString(nameof(User_roles_string));
        public static string Admin_string => LocalizeString(nameof(Admin_string));
        public static string Admins_string => LocalizeString(nameof(Admins_string));
        public static string Owner_string => LocalizeString(nameof(Owner_string));
        public static string Owners_string => LocalizeString(nameof(Owners_string));
        public static string Manager_string => LocalizeString(nameof(Manager_string));
        public static string Managers_string => LocalizeString(nameof(Managers_string));
        public static string No_role_string => LocalizeString(nameof(No_role_string));
        public static string Remove_role_string => LocalizeString(nameof(Remove_role_string));
        public static string Change_role_of_0_string => LocalizeString(nameof(Change_role_of_0_string));
        public static string Search_by_email_string => LocalizeString(nameof(Search_by_email_string));
        public static string Nobody_found_string => LocalizeString(nameof(Nobody_found_string));
        public static string First_0_matches_string => LocalizeString(nameof(First_0_matches_string));
        public static string Nobody_has_this_role_string => LocalizeString(nameof(Nobody_has_this_role_string));
        public static string User_roles_no_access_string => LocalizeString(nameof(User_roles_no_access_string));
        public static string Give_role_0_to_1_string => LocalizeString(nameof(Give_role_0_to_1_string));
        public static string Remove_role_0_from_1_string => LocalizeString(nameof(Remove_role_0_from_1_string));
        public static string Role_changed_string => LocalizeString(nameof(Role_changed_string));
        public static string Role_not_changed_string => LocalizeString(nameof(Role_not_changed_string));
        public static string Track_record_string => LocalizeString(nameof(Track_record_string));
        public static string Guest_string => LocalizeString(nameof(Guest_string));
        public static string Member_string => LocalizeString(nameof(Member_string));
        public static string Staff_string => LocalizeString(nameof(Staff_string));
        public static string Show_phase_details_string => LocalizeString(nameof(Show_phase_details_string));
        public static string Click_for_details_string => LocalizeString(nameof(Click_for_details_string));
        public static string Select_athlete_or_horse_string => LocalizeString(nameof(Select_athlete_or_horse_string));
        public static string Search_by_name_or_FEI_ID_string => LocalizeString(nameof(Search_by_name_or_FEI_ID_string));
        public static string Vet_gate_page_string => LocalizeString(nameof(Vet_gate_page_string));
        public static string Record_vet_gate_string => LocalizeString(nameof(Record_vet_gate_string));
        public static string Gate_string => LocalizeString(nameof(Gate_string));
        public static string Heart_rate_string => LocalizeString(nameof(Heart_rate_string));
        public static string Second_heart_rate_string => LocalizeString(nameof(Second_heart_rate_string));
        public static string Heart_rate_after_trot_string => LocalizeString(nameof(Heart_rate_after_trot_string));
        public static string Cardiac_recovery_string => LocalizeString(nameof(Cardiac_recovery_string));
        public static string Mucous_membranes_string => LocalizeString(nameof(Mucous_membranes_string));
        public static string Capillary_refill_string => LocalizeString(nameof(Capillary_refill_string));
        public static string Skin_turgor_string => LocalizeString(nameof(Skin_turgor_string));
        public static string Gut_sounds_string => LocalizeString(nameof(Gut_sounds_string));
        public static string Girth_back_withers_string => LocalizeString(nameof(Girth_back_withers_string));
        public static string Muscle_tone_string => LocalizeString(nameof(Muscle_tone_string));
        public static string Gait_string => LocalizeString(nameof(Gait_string));
        public static string Remarks_string => LocalizeString(nameof(Remarks_string));
        public static string Remarks_hint_string => LocalizeString(nameof(Remarks_hint_string));
        public static string Reinspection_heart_rate_string => LocalizeString(nameof(Reinspection_heart_rate_string));
        public static string Vet_gate_result_string => LocalizeString(nameof(Vet_gate_result_string));
        public static string Pass_string => LocalizeString(nameof(Pass_string));
        public static string Fail_string => LocalizeString(nameof(Fail_string));
        public static string Vet_initials_string => LocalizeString(nameof(Vet_initials_string));
        public static string bpm_string => LocalizeString(nameof(bpm_string));
        public static string seconds_string => LocalizeString(nameof(seconds_string));
        public static string Requested_string => LocalizeString(nameof(Requested_string));
        public static string Required_for_a_vet_gate_result_string =>
            LocalizeString(nameof(Required_for_a_vet_gate_result_string));
        public static string Must_be_between__and__string => LocalizeString(nameof(Must_be_between__and__string));
        public static string Phase__is_not_in_this_participation_string =>
            LocalizeString(nameof(Phase__is_not_in_this_participation_string));
        public static string Pick_a_participation_string => LocalizeString(nameof(Pick_a_participation_string));
        public static string Must_be__or__string => LocalizeString(nameof(Must_be__or__string));
        public static string Vet_data_string => LocalizeString(nameof(Vet_data_string));
        public static string Heart_rate_short_string => LocalizeString(nameof(Heart_rate_short_string));
        public static string Second_heart_rate_short_string => LocalizeString(nameof(Second_heart_rate_short_string));
        public static string Heart_rate_after_trot_short_string =>
            LocalizeString(nameof(Heart_rate_after_trot_short_string));
        public static string Cardiac_recovery_short_string => LocalizeString(nameof(Cardiac_recovery_short_string));
        public static string Mucous_membranes_short_string => LocalizeString(nameof(Mucous_membranes_short_string));
        public static string Capillary_refill_short_string => LocalizeString(nameof(Capillary_refill_short_string));
        public static string Skin_turgor_short_string => LocalizeString(nameof(Skin_turgor_short_string));
        public static string Gut_sounds_short_string => LocalizeString(nameof(Gut_sounds_short_string));
        public static string Girth_back_withers_short_string => LocalizeString(nameof(Girth_back_withers_short_string));
        public static string Muscle_tone_short_string => LocalizeString(nameof(Muscle_tone_short_string));
        public static string Reinspection_heart_rate_short_string =>
            LocalizeString(nameof(Reinspection_heart_rate_short_string));
    }
}
#pragma warning restore NA0004
#pragma warning restore IDE1006
#pragma warning restore IDE0130
