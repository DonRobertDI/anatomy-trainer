public static class ChatContext
{
    public static string OrganId;
    public static string DisplayName;
    public static string AnatomyInfo;
    public static string NursingNotes;
    public static string CurrentOrganId;

    public static void SetFrom(OrganDataSO data)
    {
        if (data == null) return;

        OrganId = data.OrganId;
        CurrentOrganId = data.OrganId;
        DisplayName = data.DisplayName;
        AnatomyInfo = data.AnatomyInfo;
        NursingNotes = data.NursingNotes;
    }
}