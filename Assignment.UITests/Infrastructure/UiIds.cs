namespace Assignment.UITests.Infrastructure
{
    /// <summary>AutomationId vrednosti iz XAML-a aplikacije, na jednom mestu.</summary>
    internal static class UiIds
    {
        public const string MainWindowTitle = "TBP Software";

        public const string LoadersButton = "LoadersButton";
        public const string ToDoListButton = "ToDoListButton";

        public const string LoadersView = "LoadersView";
        public const string ToDoListView = "ToDoListView";

        public const string TotalProgressBar = "TotalProgressBar";
        public static string ThreadProgressBar(int threadNumber) => $"Thread{threadNumber}_ProgressBar";
        public static string ThreadCancelButton(int threadNumber) => $"Thread{threadNumber}_CancelButton";

        public const string ItemNameTextBox = "ItemNameTextBox";
        public const string PriorityComboBox = "PriorityComboBox";
        public const string SubmitButton = "SubmitButton";
        public const string ToDoItemsList = "ToDoItemsList";
    }
}
