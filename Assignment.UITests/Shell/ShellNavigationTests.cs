using Assignment.UITests.Infrastructure;
using FlaUI.Core.Definitions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Assignment.UITests.Shell
{
    // Scenario 1: aplikacija se pokrece, oba dugmeta su prikazana i prebacivanje prikazuje odgovarajuci ekran.
    [TestClass]
    [TestCategory("UI")]
    public class ShellNavigationTests : UiTestBase
    {
        [TestMethod]
        public void AppStarts_MainWindowIsShownWithTitle()
        {
            Assert.AreEqual(UiIds.MainWindowTitle, App.MainWindow.Title);
            Assert.IsFalse(App.MainWindow.IsOffscreen, "main window should be visible");
        }

        [DataTestMethod]
        [DataRow(UiIds.LoadersButton, "Loaders")]
        [DataRow(UiIds.ToDoListButton, "To-Do List")]
        public void AppStarts_NavigationButtonIsDisplayedAndEnabled(string automationId, string expectedText)
        {
            var button = App.Button(automationId);

            Assert.AreEqual(ControlType.Button, button.ControlType);
            Assert.AreEqual(expectedText, button.Name);
            Assert.IsTrue(button.IsEnabled, $"'{expectedText}' should be enabled");
            Assert.IsFalse(button.IsOffscreen, $"'{expectedText}' should be visible");
        }

        [TestMethod]
        public void AppStarts_NoViewIsShownBeforeNavigation()
        {
            Assert.IsFalse(App.IsShown(UiIds.LoadersView));
            Assert.IsFalse(App.IsShown(UiIds.ToDoListView));
        }

        [TestMethod]
        public void ClickingLoaders_ShowsLoadersView()
        {
            App.Button(UiIds.LoadersButton).Click();

            App.WaitFor(UiIds.LoadersView);
            for (int thread = 1; thread <= 3; thread++)
            {
                Assert.AreEqual(ControlType.ProgressBar, App.WaitFor(UiIds.ThreadProgressBar(thread)).ControlType,
                    $"thread {thread} progress bar");
                Assert.AreEqual("Cancel", App.Button(UiIds.ThreadCancelButton(thread)).Name);
            }
            Assert.IsNotNull(App.Find(UiIds.TotalProgressBar), "total progress bar");
            Assert.IsFalse(App.IsShown(UiIds.ToDoListView));
        }

        [TestMethod]
        public void ClickingToDoList_ShowsToDoListView()
        {
            App.Button(UiIds.ToDoListButton).Click();

            App.WaitFor(UiIds.ToDoListView);
            Assert.AreEqual(ControlType.Edit, App.WaitFor(UiIds.ItemNameTextBox).ControlType);
            Assert.AreEqual(ControlType.ComboBox, App.WaitFor(UiIds.PriorityComboBox).ControlType);
            Assert.AreEqual("Submit", App.Button(UiIds.SubmitButton).Name);
            Assert.IsFalse(App.IsShown(UiIds.LoadersView));
        }

        [TestMethod]
        public void SwitchingBetweenButtons_AlwaysShowsMatchingView()
        {
            App.Button(UiIds.LoadersButton).Click();
            App.WaitFor(UiIds.LoadersView);

            App.Button(UiIds.ToDoListButton).Click();
            App.WaitFor(UiIds.ToDoListView);
            App.WaitUntilGone(UiIds.LoadersView);

            App.Button(UiIds.LoadersButton).Click();
            App.WaitFor(UiIds.LoadersView);
            App.WaitUntilGone(UiIds.ToDoListView);
        }
    }
}
