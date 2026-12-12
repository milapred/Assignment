using Assignment.Converters;
using Assignment.Models;
using Assignment.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Linq;
using System.Windows.Media;

namespace Assignment.Tests.Integration
{
    // ToDoListViewModel + ToDoSubmitViewModel + ToDoOrdering zajedno: stavke se unose iskljucivo kroz formu,
    // isto kao sto bi korisnik radio, a proverava se lista koju prikazuje leva strana.
    [TestClass]
    [TestCategory("Integration")]
    public class ToDoIntegrationTests
    {
        private ToDoListViewModel _list;
        private ToDoSubmitViewModel _form;

        [TestInitialize]
        public void SetUp()
        {
            _list = new ToDoListViewModel();
            _form = _list.ToDoSubmitViewModel;
        }

        private void SubmitThroughForm(string name, int priority)
        {
            _form.ItemName = name;
            _form.SelectedPriority = priority;
            Assert.IsTrue(_form.SubmitCommand.CanExecute(null), $"Submit should be enabled for '{name}'");
            _form.SubmitCommand.Execute(null);
        }

        private string ListContent() =>
            string.Join(", ", _list.Items.Select(i => $"{i.Name}:{i.Priority}"));

        [TestMethod]
        public void ItemsSubmittedThroughForm_AppearInListInPriorityOrder()
        {
            SubmitThroughForm("Clean desk", 3);
            SubmitThroughForm("Call client", 2);
            SubmitThroughForm("Fix bug", 1);
            SubmitThroughForm("Write report", 2);
            SubmitThroughForm("Deploy", 1);
            SubmitThroughForm("Water plants", 3);
            SubmitThroughForm("Reply to boss", 1);

            Assert.AreEqual(
                "Fix bug:1, Deploy:1, Reply to boss:1, Call client:2, Write report:2, Clean desk:3, Water plants:3",
                ListContent());
        }

        [TestMethod]
        public void EachSubmit_InsertsAtPositionGivenByPriorityRules()
        {
            var insertedAt = new List<int>();
            _list.Items.CollectionChanged += (s, e) =>
            {
                if (e.Action == NotifyCollectionChangedAction.Add) insertedAt.Add(e.NewStartingIndex);
            };

            SubmitThroughForm("p2-a", 2);  // [p2-a]
            SubmitThroughForm("p3-a", 3);  // na kraj
            SubmitThroughForm("p1-a", 1);  // ispred prve P2
            SubmitThroughForm("p2-b", 2);  // iza poslednje P2, ispred prve P3
            SubmitThroughForm("p1-b", 1);  // iza poslednje P1, ispred prve P2

            CollectionAssert.AreEqual(new[] { 0, 1, 0, 2, 1 }, insertedAt);
            Assert.AreEqual("p1-a:1, p1-b:1, p2-a:2, p2-b:2, p3-a:3", ListContent());
        }

        [TestMethod]
        public void SubmittedItem_HasEnteredNameAndPriority_AndFormIsReadyForNextEntry()
        {
            SubmitThroughForm("  Prepare demo  ", 2);

            Assert.AreEqual(1, _list.Items.Count);
            Assert.AreEqual("Prepare demo", _list.Items[0].Name);
            Assert.AreEqual(2, _list.Items[0].Priority);
            Assert.AreEqual(string.Empty, _form.ItemName);
            Assert.IsFalse(_form.SubmitCommand.CanExecute(null), "empty name must disable Submit again");
        }

        [TestMethod]
        public void InvalidSubmit_DoesNotChangeList()
        {
            SubmitThroughForm("Existing", 1);

            _form.ItemName = "   ";
            _form.SubmitCommand.Execute(null);

            Assert.AreEqual("Existing:1", ListContent());
        }

        [TestMethod]
        public void ListedItems_AreColoredByPriority()
        {
            SubmitThroughForm("Low", 3);
            SubmitThroughForm("High", 1);
            SubmitThroughForm("Medium", 2);
            var converter = new PriorityToBrushConverter();

            var colors = _list.Items
                .Select(i => ((SolidColorBrush)converter.Convert(i.Priority, typeof(Brush), null, CultureInfo.InvariantCulture)).Color)
                .ToArray();

            CollectionAssert.AreEqual(new[] { Colors.Red, Colors.Yellow, Colors.Green }, colors);
        }
    }
}
 