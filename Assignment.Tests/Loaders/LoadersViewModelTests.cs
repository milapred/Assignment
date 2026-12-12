using Assignment.Models;
using Assignment.Tests.TestDoubles;
using Assignment.ViewModels;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assignment.Tests.Loaders
{
    // Ovi testovi proveravaju logiku LoadersViewModel-a.
    // VM se pravi sa startThreads: false, pa se ne pokrece nijedan pravi thread.
    [TestClass]
    [TestCategory("Unit")]
    public class LoadersViewModelTests
    {
        private const double Precision = 1e-9;

        private static LoadersViewModel CreateViewModel() =>
            new LoadersViewModel(new Random(1), startThreads: false);

        // Postavlja trajanje i protekle sekunde svim thread-ovima
        private static LoadersViewModel CreateViewModel(params (int duration, int elapsed)[] threads)
        {
            var vm = CreateViewModel();
            for (int i = 0; i < threads.Length; i++)
            {
                vm.Threads[i].Duration = threads[i].duration;
                vm.Threads[i].Elapsed = threads[i].elapsed;
            }
            return vm;
        }

        [TestMethod]
        public void Threads_OnInitialization_ContainsExactlyThree()
        {
            // Arrange
            var vm = CreateViewModel();

            // Assert
            Assert.AreEqual(3, vm.Threads.Count);
        }

        [TestMethod]
        public void TotalProgress_WhenOneThreadCancelled_ExcludesCancelledThread()
        {
            // Arrange: Progress redom 40%, 60%, 80%
            var vm = CreateViewModel();
            vm.Threads[0].Duration = 10; vm.Threads[0].Elapsed = 4;
            vm.Threads[1].Duration = 10; vm.Threads[1].Elapsed = 6;
            vm.Threads[2].Duration = 10; vm.Threads[2].Elapsed = 8;

            vm.Threads[0].Cancel();

            // Act
            double result = vm.TotalProgress;

            // Assert: prosek preostala dva aktivna thread-a: (60 + 80) / 2 = 70
            Assert.AreEqual(70.0, result, Precision);
        }

        [TestMethod]
        public void TotalProgress_WhenAllThreadsCancelled_ReturnsZero()
        {
            // Arrange
            var vm = CreateViewModel((10, 4), (10, 6), (10, 8));
            vm.Threads[0].Cancel();
            vm.Threads[1].Cancel();
            vm.Threads[2].Cancel();

            // Act
            double result = vm.TotalProgress;

            // Assert
            Assert.AreEqual(0.0, result);
        }

        // Inicijalizacija

        [TestMethod]
        public void Threads_OnInitialization_AreActiveAndHaveNoProgress()
        {
            var vm = CreateViewModel();

            Assert.IsTrue(vm.Threads.All(t => t.IsActive));
            Assert.IsTrue(vm.Threads.All(t => t.Elapsed == 0));
            Assert.AreEqual(0.0, vm.TotalProgress);
        }

        [TestMethod]
        public void Threads_OnInitialization_GetDurationFromRandomWithin10To50()
        {
            var values = new Queue<int>(new[] { 10, 27, 50 });
            var random = new FakeRandom((min, max) => values.Dequeue());

            var vm = new LoadersViewModel(random, startThreads: false);

            CollectionAssert.AreEqual(new[] { 10, 27, 50 }, vm.Threads.Select(t => t.Duration).ToArray());
            Assert.IsTrue(random.Calls.All(c => c.Item1 == 10 && c.Item2 == 51));
        }

        [TestMethod]
        public void Threads_OnInitialization_HaveDistinctNames()
        {
            var vm = CreateViewModel();

            Assert.AreEqual(3, vm.Threads.Select(t => t.Name).Distinct().Count());
        }

        // Total progress

        [TestMethod]
        public void TotalProgress_WhenAllActive_ReturnsAverageOfAllThreads()
        {
            var vm = CreateViewModel((10, 4), (10, 6), (10, 8));

            Assert.AreEqual(60.0, vm.TotalProgress, Precision);
        }

        [TestMethod]
        public void TotalProgress_WithDifferentDurations_AveragesPercentagesNotSeconds()
        {
            // 50%, 25%, 25% -> 33.33%
            var vm = CreateViewModel((10, 5), (20, 5), (40, 10));

            Assert.AreEqual(100.0 / 3, vm.TotalProgress, Precision);
        }

        [TestMethod]
        public void TotalProgress_WhenAllCompleted_Returns100()
        {
            var vm = CreateViewModel((10, 10), (20, 20), (30, 30));

            Assert.AreEqual(100.0, vm.TotalProgress, Precision);
        }

        [TestMethod]
        public void TotalProgress_WhenOnlyOneThreadIsActive_EqualsItsProgress()
        {
            var vm = CreateViewModel((10, 9), (10, 1), (10, 3));
            vm.Threads[0].Cancel();
            vm.Threads[1].Cancel();

            Assert.AreEqual(30.0, vm.TotalProgress, Precision);
        }

        [TestMethod]
        public void TotalProgress_CompletedThreadIsStillCountedAsActive()
        {
            // Zavrsen (100%) thread nije cancelovan: (100 + 50) / 2 = 75
            var vm = CreateViewModel((10, 10), (10, 2), (10, 5));
            vm.Threads[1].Cancel();

            Assert.AreEqual(75.0, vm.TotalProgress, Precision);
        }

        [TestMethod]
        public void TotalProgress_WhenThreadProgresses_RaisesPropertyChanged()
        {
            var vm = CreateViewModel();
            var changed = new List<string>();
            vm.PropertyChanged += (s, e) => changed.Add(e.PropertyName);

            vm.Threads[0].Tick();

            CollectionAssert.Contains(changed, nameof(LoadersViewModel.TotalProgress));
        }

        [TestMethod]
        public void TotalProgress_WhenThreadCancelled_RaisesPropertyChanged()
        {
            var vm = CreateViewModel();
            var changed = new List<string>();
            vm.PropertyChanged += (s, e) => changed.Add(e.PropertyName);

            vm.Threads[2].Cancel();

            CollectionAssert.Contains(changed, nameof(LoadersViewModel.TotalProgress));
        }

        // Cancel komanda

        [TestMethod]
        public void CancelCommand_WithThread_CancelsOnlyThatThread()
        {
            var vm = CreateViewModel();

            vm.CancelCommand.Execute(vm.Threads[1]);

            Assert.IsTrue(vm.Threads[0].IsActive);
            Assert.IsFalse(vm.Threads[1].IsActive);
            Assert.IsTrue(vm.Threads[2].IsActive);
        }

        [TestMethod]
        public void CancelCommand_WithoutThreadParameter_DoesNothing()
        {
            var vm = CreateViewModel();

            vm.CancelCommand.Execute(null);

            Assert.IsTrue(vm.Threads.All(t => t.IsActive));
        }
    }
}
