using Assignment.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;

namespace Assignment.Tests.ToDo
{
    [TestClass]
    [TestCategory("Unit")]
    public class ToDoItemTests
    {
        [TestMethod]
        public void Constructor_StoresNameAndPriority()
        {
            var item = new ToDoItem("Buy milk", 2);

            Assert.AreEqual("Buy milk", item.Name);
            Assert.AreEqual(2, item.Priority);
        }

        [TestMethod]
        public void Constructor_TrimsName()
        {
            var item = new ToDoItem("  Buy milk  ", 1);

            Assert.AreEqual("Buy milk", item.Name);
        }

        [DataTestMethod]
        [DataRow((string)null)]
        [DataRow("")]
        [DataRow("   ")]
        public void Constructor_WhenNameIsBlank_Throws(string name)
        {
            Assert.ThrowsException<ArgumentException>(() => new ToDoItem(name, 1));
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(4)]
        [DataRow(-1)]
        public void Constructor_WhenPriorityIsOutOfRange_Throws(int priority)
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ToDoItem("Task", priority));
        }
    }
}
 