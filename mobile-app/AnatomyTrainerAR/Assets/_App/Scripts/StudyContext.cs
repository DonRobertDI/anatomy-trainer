public static class StudyContext
{
    public static string SelectedOrganId;
    public static StudySection SelectedSection;
    public static bool OpenFromSuggestion;

    public static void Clear()
    {
        SelectedOrganId = null;
        SelectedSection = StudySection.Overview;
        OpenFromSuggestion = false;
    }
}