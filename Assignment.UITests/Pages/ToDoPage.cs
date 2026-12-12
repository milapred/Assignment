using Assignment.UITests.Infrastructure;
using FlaUI.Core.AutomationElements;
using FlaUI.Core.Definitions;
using System.Collections.Generic;
using System.Linq;

namespace Assignment.UITests.Pages
{
    /// <summary>To-Do ekran: unos kroz formu (tekst, izbor iz liste, klik) i citanje prikazane liste.</summary>
    internal sealed class ToDoPage
    {
        private readonly AppSession _app;

        private ToDoPage(AppSession app)
        {
            _app = app;
        }

        public static ToDoPage Open(AppSession app)
        {
            app.Button(UiIds.ToDoListButton).Click();
            app.WaitFor(UiIds.ToDoListView);
            return new ToDoPage(app);
        }

        public TextBox NameTextBox => _app.WaitFor(UiIds.ItemNameTextBox).AsTextBox();

        public ComboBox PriorityComboBox => _app.WaitFor(UiIds.PriorityComboBox).AsComboBox();

        public Button SubmitButton => _app.Button(UiIds.SubmitButton);

        public void EnterName(string name)
        {
            NameTextBox.Enter(name);
            UiWait.Until(() => NameTextBox.Text == name, $"name field to contain '{name}'");
        }

        /// <summary>Otvara padajucu listu i klikce na zeljeni prioritet, kao korisnik.</summary>
        public void SelectPriority(int priority)
        {
            string text = priority.ToString();
            var combo = PriorityComboBox;
            combo.Expand();

            AutomationElement option = null;
            UiWait.Until(() => (option = combo.Items.FirstOrDefault(i => i.Name == text)) != null,
                $"priority option '{text}' in the dropdown");
            option.Click();

            UiWait.Until(() => PriorityComboBox.SelectedItem?.Name == text, $"priority '{text}' to be selected");
        }

        /// <summary>Unosi stavku kroz formu i ceka da se pojavi u listi.</summary>
        public void AddItem(string name, int priority)
        {
            int countBefore = Items().Count;

            EnterName(name);
            SelectPriority(priority);
            UiWait.Until(() => SubmitButton.IsEnabled, "Submit to be enabled");
            SubmitButton.Click();

            UiWait.Until(() => Items().Count == countBefore + 1, $"'{name}' to appear in the list");
        }

        /// <summary>Stavke u redosledu u kom su prikazane: ime i prioritet.</summary>
        public IReadOnlyList<(string Name, string Priority)> Items()
        {
            var list = _app.WaitFor(UiIds.ToDoItemsList);
            return list.FindAllChildren(cf => cf.ByControlType(ControlType.ListItem))
                .Select(item => (item.Name, item.Properties.HelpText.ValueOrDefault))
                .ToList();
        }

        public string ItemsAsText() =>
            string.Join(", ", Items().Select(i => $"{i.Name}:{i.Priority}"));
    }
}
