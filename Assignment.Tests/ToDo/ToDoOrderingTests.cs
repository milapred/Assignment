using Assignment.Models;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assignment.Tests.ToDo
{
    [TestClass]
    [TestCategory("Unit")]
    public class ToDoOrderingTests
    {
        // Gradi listu iz parova "ime:prioritet" redom kako su navedeni (bez preuredjivanja)
        private static List<ToDoItem> ListOf(params string[] items) =>
            items.Select(Parse).ToList();

        private static ToDoItem Parse(string s)
        {
            var parts = s.Split(':');
            return new ToDoItem(parts[0], int.Parse(parts[1]));
        }

        private static string Names(IEnumerable<ToDoItem> items) =>
            string.Join(",", items.Select(i => i.Name));

        [DataTestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        public void GetInsertIndex_WhenListIsEmpty_ReturnsZero(int priority)
        {
            Assert.AreEqual(0, ToDoOrdering.GetInsertIndex(new List<ToDoItem>(), priority));
        }

        [TestMethod]
        public void Insert_Priority1_GoesAfterLastPriority1AndBeforeFirstPriority2()
        {
            var items = ListOf("a1:1", "b1:1", "a2:2", "a3:3");

            ToDoOrdering.Insert(items, new ToDoItem("new", 1));

            Assert.AreEqual("a1,b1,new,a2,a3", Names(items));
        }

        [TestMethod]
        public void Insert_Priority2_GoesAfterLastPriority2AndBeforeFirstPriority3()
        {
            var items = ListOf("a1:1", "a2:2", "b2:2", "a3:3", "b3:3");

            ToDoOrdering.Insert(items, new ToDoItem("new", 2));

            Assert.AreEqual("a1,a2,b2,new,a3,b3", Names(items));
        }

        [TestMethod]
        public void Insert_Priority3_GoesToEndOfList()
        {
            var items = ListOf("a1:1", "a2:2", "a3:3");

            ToDoOrdering.Insert(items, new ToDoItem("new", 3));

            Assert.AreEqual("a1,a2,a3,new", Names(items));
        }

        [TestMethod]
        public void Insert_Priority1_WhenNoPriority1Exists_GoesToStart()
        {
            var items = ListOf("a2:2", "a3:3");

            ToDoOrdering.Insert(items, new ToDoItem("new", 1));

            Assert.AreEqual("new,a2,a3", Names(items));
        }

        [TestMethod]
        public void Insert_Priority2_WhenNoPriority2Exists_GoesBeforeFirstPriority3()
        {
            var items = ListOf("a1:1", "a3:3", "b3:3");

            ToDoOrdering.Insert(items, new ToDoItem("new", 2));

            Assert.AreEqual("a1,new,a3,b3", Names(items));
        }

        [TestMethod]
        public void Insert_Priority2_WhenNoPriority3Exists_GoesToEnd()
        {
            var items = ListOf("a1:1", "a2:2");

            ToDoOrdering.Insert(items, new ToDoItem("new", 2));

            Assert.AreEqual("a1,a2,new", Names(items));
        }

        [TestMethod]
        public void Insert_Priority1_WhenOnlyPriority1Exists_GoesToEnd()
        {
            var items = ListOf("a1:1", "b1:1");

            ToDoOrdering.Insert(items, new ToDoItem("new", 1));

            Assert.AreEqual("a1,b1,new", Names(items));
        }

        [DataTestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        public void Insert_SamePriority_KeepsOrderOfAddition(int priority)
        {
            var items = new List<ToDoItem>();

            ToDoOrdering.Insert(items, new ToDoItem("first", priority));
            ToDoOrdering.Insert(items, new ToDoItem("second", priority));
            ToDoOrdering.Insert(items, new ToDoItem("third", priority));

            Assert.AreEqual("first,second,third", Names(items));
        }

        [TestMethod]
        public void Insert_MixedSequence_GroupsByPriorityAndKeepsOrderWithinGroup()
        {
            var items = new List<ToDoItem>();

            foreach (var s in new[] { "a3:3", "a2:2", "a1:1", "b2:2", "b1:1", "b3:3", "c1:1" })
            {
                ToDoOrdering.Insert(items, Parse(s));
            }

            Assert.AreEqual("a1,b1,c1,a2,b2,a3,b3", Names(items));
        }

        [TestMethod]
        public void Insert_WhenItemIsNull_Throws()
        {
            Assert.ThrowsException<ArgumentNullException>(() => ToDoOrdering.Insert(new List<ToDoItem>(), null));
        }

        [TestMethod]
        public void GetInsertIndex_WhenListIsNull_Throws()
        {
            Assert.ThrowsException<ArgumentNullException>(() => ToDoOrdering.GetInsertIndex(null, 1));
        }
    }
}
