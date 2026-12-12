using Assignment.Models;
using Assignment.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Assignment.Tests.ToDo
{
    [TestClass]
    [TestCategory("Unit")]
    public class ToDoListViewModelTests
    {
        [TestMethod]
        public void Items_OnInitialization_IsEmpty()
        {
            var vm = new ToDoListViewModel();

            Assert.AreEqual(0, vm.Items.Count);
        }

        [TestMethod]
        public void AddItem_PlacesItemsByPriorityRules()
        {
            var vm = new ToDoListViewModel();

            vm.AddItem(new ToDoItem("low", 3));
            vm.AddItem(new ToDoItem("high", 1));
            vm.AddItem(new ToDoItem("medium", 2));
            vm.AddItem(new ToDoItem("high2", 1));

            CollectionAssert.AreEqual(
                new[] { "high", "high2", "medium", "low" },
                vm.Items.Select(i => i.Name).ToArray());
        }

        [TestMethod]
        public void AddItem_WhenItemIsNull_Throws()
        {
            var vm = new ToDoListViewModel();

            Assert.ThrowsException<ArgumentNullException>(() => vm.AddItem(null));
        }
    }
}
