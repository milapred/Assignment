using Assignment.Models;
using Assignment.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.Collections.Generic;

namespace Assignment.Tests.ToDo
{
    [TestClass]
    [TestCategory("Unit")]
    public class ToDoSubmitViewModelTests
    {
        private ToDoSubmitViewModel _form;
        private List<ToDoItem> _submitted;

        [TestInitialize]
        public void SetUp()
        {
            _form = new ToDoSubmitViewModel();
            _submitted = new List<ToDoItem>();
            _form.ItemSubmitted += (s, item) => _submitted.Add(item);
        }

        [DataTestMethod]
        [DataRow("Write report", 1)]
        [DataRow("Call client", 2)]
        [DataRow("Clean desk", 3)]
        public void Submit_CreatesItemWithEnteredNameAndPriority(string name, int priority)
        {
            _form.ItemName = name;
            _form.SelectedPriority = priority;

            _form.SubmitCommand.Execute(null);

            Assert.AreEqual(1, _submitted.Count);
            Assert.AreEqual(name, _submitted[0].Name);
            Assert.AreEqual(priority, _submitted[0].Priority);
        }

        [TestMethod]
        public void Submit_TrimsEnteredName()
        {
            _form.ItemName = "  Write report  ";

            _form.SubmitCommand.Execute(null);

            Assert.AreEqual("Write report", _submitted[0].Name);
        }

        [TestMethod]
        public void Submit_ClearsNameAndKeepsSelectedPriority()
        {
            _form.ItemName = "Write report";
            _form.SelectedPriority = 3;

            _form.SubmitCommand.Execute(null);

            Assert.AreEqual(string.Empty, _form.ItemName);
            Assert.AreEqual(3, _form.SelectedPriority);
        }

        [DataTestMethod]
        [DataRow((string)null)]
        [DataRow("")]
        [DataRow("   ")]
        public void Submit_WhenNameIsBlank_IsDisabledAndAddsNothing(string name)
        {
            _form.ItemName = name;

            Assert.IsFalse(_form.SubmitCommand.CanExecute(null));
            _form.SubmitCommand.Execute(null);
            Assert.AreEqual(0, _submitted.Count);
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(4)]
        public void Submit_WhenPriorityIsInvalid_IsDisabledAndAddsNothing(int priority)
        {
            _form.ItemName = "Write report";
            _form.SelectedPriority = priority;

            Assert.IsFalse(_form.SubmitCommand.CanExecute(null));
            _form.SubmitCommand.Execute(null);
            Assert.AreEqual(0, _submitted.Count);
        }

        [TestMethod]
        public void Submit_WhenNameEntered_IsEnabled()
        {
            _form.ItemName = "Write report";

            Assert.IsTrue(_form.SubmitCommand.CanExecute(null));
        }

        [TestMethod]
        public void Priorities_Are1To3()
        {
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, _form.Priorities);
        }

        [TestMethod]
        public void SelectedPriority_DefaultsTo1()
        {
            Assert.AreEqual(1, _form.SelectedPriority);
        }
    }
}
