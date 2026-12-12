using Assignment.UITests.Infrastructure;
using Assignment.UITests.Pages;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Assignment.UITests.ToDo
{
    // Scenario 3: dodavanje vise stavki razlicitih prioriteta preko forme - stavke se prikazuju u ispravnom redosledu.
    [TestClass]
    [TestCategory("UI")]
    public class ToDoUiTests : UiTestBase
    {
        [TestMethod]
        public void AddingItemsWithDifferentPriorities_ShowsThemInCorrectOrder()
        {
            var page = ToDoPage.Open(App);

            page.AddItem("Clean desk", 3);
            page.AddItem("Call client", 2);
            page.AddItem("Fix bug", 1);
            page.AddItem("Write report", 2);
            page.AddItem("Deploy", 1);
            page.AddItem("Water plants", 3);

            Assert.AreEqual(
                "Fix bug:1, Deploy:1, Call client:2, Write report:2, Clean desk:3, Water plants:3",
                page.ItemsAsText());
        }

        [TestMethod]
        public void EachNewItem_IsPlacedByPriorityRules()
        {
            var page = ToDoPage.Open(App);

            page.AddItem("P2 first", 2);
            Assert.AreEqual("P2 first:2", page.ItemsAsText());

            // Prioritet 3 ide na kraj liste.
            page.AddItem("P3 first", 3);
            Assert.AreEqual("P2 first:2, P3 first:3", page.ItemsAsText());

            // Prioritet 1 ide ispred prve stavke sa prioritetom 2.
            page.AddItem("P1 first", 1);
            Assert.AreEqual("P1 first:1, P2 first:2, P3 first:3", page.ItemsAsText());

            // Prioritet 2 ide iza poslednje P2, a ispred prve P3.
            page.AddItem("P2 second", 2);
            Assert.AreEqual("P1 first:1, P2 first:2, P2 second:2, P3 first:3", page.ItemsAsText());

            // Prioritet 1 ide iza poslednje P1, a ispred prve P2.
            page.AddItem("P1 second", 1);
            Assert.AreEqual("P1 first:1, P1 second:1, P2 first:2, P2 second:2, P3 first:3", page.ItemsAsText());
        }

        [TestMethod]
        public void SubmittedItem_ShowsEnteredNameAndPriority_AndNameFieldIsCleared()
        {
            var page = ToDoPage.Open(App);

            page.AddItem("Prepare demo", 2);

            Assert.AreEqual("Prepare demo:2", page.ItemsAsText());
            UiWait.Until(() => page.NameTextBox.Text == string.Empty, "name field to be cleared");
            Assert.IsFalse(page.SubmitButton.IsEnabled, "Submit is disabled while the name is empty");
        }
    }
}
