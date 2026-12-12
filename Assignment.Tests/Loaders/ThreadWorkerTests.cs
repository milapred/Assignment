using Assignment.Models;
using Assignment.Tests.TestDoubles;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assignment.Tests.Loaders
{
    // Ovi testovi proveravaju logiku jednog thread-a (ThreadWorker).
    // Thread se nikad ne pokrece (Start): Elapsed se postavlja direktno ili kroz Tick(),
    // pa su testovi brzi i deterministicki.
    [TestClass]
    [TestCategory("Unit")]
    public class ThreadWorkerTests
    {
        private const double Precision = 1e-9;

        [TestMethod]
        public void Progress_WhenElapsedIsHalfOfDuration_Returns50()
        {
            // Arrange
            var worker = new ThreadWorker("Thread1", 50) { Elapsed = 25 };

            // Act
            double result = worker.Progress;

            // Assert
            Assert.AreEqual(50.0, result);
        }

        [TestMethod]
        public void Progress_WhenCompleted_Returns100()
        {
            // Arrange
            var worker = new ThreadWorker("Thread1", 30) { Elapsed = 30 };

            // Act
            double result = worker.Progress;

            // Assert
            Assert.AreEqual(100.0, result);
        }

        [TestMethod]
        public void Cancel_WhenCalled_SetsIsActiveToFalse()
        {
            // Arrange
            var worker = new ThreadWorker("Thread1", 30);

            // Act
            worker.Cancel();

            // Assert
            Assert.IsFalse(worker.IsActive);
        }

        // Izracunavanje napretka

        [TestMethod]
        public void Progress_WhenNothingElapsed_ReturnsZero()
        {
            var worker = new ThreadWorker("Thread1", 30);

            Assert.AreEqual(0.0, worker.Progress);
        }

        [DataTestMethod]
        [DataRow(10, 1, 10.0)]
        [DataRow(40, 10, 25.0)]
        [DataRow(30, 10, 100.0 / 3)]
        [DataRow(50, 49, 98.0)]
        [DataRow(10, 10, 100.0)]
        public void Progress_IsElapsedDividedByDurationTimes100(int duration, int elapsed, double expected)
        {
            var worker = new ThreadWorker("Thread1", duration) { Elapsed = elapsed };

            Assert.AreEqual(expected, worker.Progress, Precision);
        }

        [TestMethod]
        public void Elapsed_WhenSetAboveDuration_IsClampedSoProgressNeverExceeds100()
        {
            var worker = new ThreadWorker("Thread1", 20) { Elapsed = 25 };

            Assert.AreEqual(20, worker.Elapsed);
            Assert.AreEqual(100.0, worker.Progress);
        }

        [TestMethod]
        public void Elapsed_WhenSetNegative_IsClampedToZero()
        {
            var worker = new ThreadWorker("Thread1", 20) { Elapsed = -5 };

            Assert.AreEqual(0, worker.Elapsed);
            Assert.AreEqual(0.0, worker.Progress);
        }

        [TestMethod]
        public void Duration_WhenShortenedBelowElapsed_ClampsElapsedAndProgressIs100()
        {
            var worker = new ThreadWorker("Thread1", 40) { Elapsed = 30 };

            worker.Duration = 20;

            Assert.AreEqual(20, worker.Elapsed);
            Assert.AreEqual(100.0, worker.Progress);
        }

        [DataTestMethod]
        [DataRow(0)]
        [DataRow(-1)]
        public void Constructor_WhenDurationIsNotPositive_Throws(int duration)
        {
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => new ThreadWorker("Thread1", duration));
        }

        // Tick (jedan korak tajmera)

        [TestMethod]
        public void Tick_WhenActive_AdvancesElapsedByOneSecond()
        {
            var worker = new ThreadWorker("Thread1", 10);

            bool keepRunning = worker.Tick();

            Assert.IsTrue(keepRunning);
            Assert.AreEqual(1, worker.Elapsed);
            Assert.AreEqual(10.0, worker.Progress);
        }

        [TestMethod]
        public void Tick_WhenReachingDuration_ReturnsFalseAndCompletes()
        {
            var worker = new ThreadWorker("Thread1", 10) { Elapsed = 9 };

            bool keepRunning = worker.Tick();

            Assert.IsFalse(keepRunning);
            Assert.IsTrue(worker.IsCompleted);
            Assert.AreEqual(100.0, worker.Progress);
        }

        [TestMethod]
        public void Tick_WhenAlreadyCompleted_DoesNotExceedDuration()
        {
            var worker = new ThreadWorker("Thread1", 10) { Elapsed = 10 };

            bool keepRunning = worker.Tick();

            Assert.IsFalse(keepRunning);
            Assert.AreEqual(10, worker.Elapsed);
        }

        [TestMethod]
        public void Tick_AfterCancel_DoesNotAdvanceProgress()
        {
            var worker = new ThreadWorker("Thread1", 10) { Elapsed = 4 };
            worker.Cancel();

            bool keepRunning = worker.Tick();

            Assert.IsFalse(keepRunning);
            Assert.AreEqual(4, worker.Elapsed);
            Assert.AreEqual(40.0, worker.Progress);
        }

        // Cancel

        [TestMethod]
        public void Cancel_KeepsProgressReachedSoFar()
        {
            var worker = new ThreadWorker("Thread1", 20) { Elapsed = 5 };

            worker.Cancel();

            Assert.AreEqual(25.0, worker.Progress);
        }

        [TestMethod]
        public void Cancel_WhenCalledTwice_StaysCancelledWithoutError()
        {
            var worker = new ThreadWorker("Thread1", 20);

            worker.Cancel();
            worker.Cancel();

            Assert.IsFalse(worker.IsActive);
        }

        [TestMethod]
        public void CanCancel_IsTrueOnlyWhileActiveAndNotCompleted()
        {
            var running = new ThreadWorker("Thread1", 10) { Elapsed = 5 };
            var completed = new ThreadWorker("Thread2", 10) { Elapsed = 10 };
            var cancelled = new ThreadWorker("Thread3", 10);
            cancelled.Cancel();

            Assert.IsTrue(running.CanCancel);
            Assert.IsFalse(completed.CanCancel);
            Assert.IsFalse(cancelled.CanCancel);
        }

        [TestMethod]
        public void CompletedThread_RemainsActive()
        {
            // Zavrsen thread nije cancelovan, pa i dalje ulazi u Total progress.
            var worker = new ThreadWorker("Thread1", 10) { Elapsed = 10 };

            Assert.IsTrue(worker.IsActive);
            Assert.IsTrue(worker.IsCompleted);
        }

        // Notifikacije za UI

        [TestMethod]
        public void Elapsed_WhenChanged_RaisesPropertyChangedForProgress()
        {
            var worker = new ThreadWorker("Thread1", 10);
            var changed = new List<string>();
            worker.PropertyChanged += (s, e) => changed.Add(e.PropertyName);

            worker.Elapsed = 3;

            CollectionAssert.Contains(changed, nameof(ThreadWorker.Elapsed));
            CollectionAssert.Contains(changed, nameof(ThreadWorker.Progress));
        }

        [TestMethod]
        public void Cancel_RaisesPropertyChangedForIsActiveAndCanCancel()
        {
            var worker = new ThreadWorker("Thread1", 10);
            var changed = new List<string>();
            worker.PropertyChanged += (s, e) => changed.Add(e.PropertyName);

            worker.Cancel();

            CollectionAssert.Contains(changed, nameof(ThreadWorker.IsActive));
            CollectionAssert.Contains(changed, nameof(ThreadWorker.CanCancel));
        }

        // Nasumicno trajanje (10-50 s)

        [TestMethod]
        public void CreateWithRandomDuration_RequestsInclusiveRange10To50()
        {
            var random = FakeRandom.AlwaysMin();

            ThreadWorker.CreateWithRandomDuration("Thread1", random);

            // Random.Next ima ekskluzivnu gornju granicu, pa 51 znaci da je 50 ukljucen.
            Assert.AreEqual(1, random.Calls.Count);
            Assert.AreEqual(Tuple.Create(10, 51), random.Calls[0]);
        }

        [TestMethod]
        public void CreateWithRandomDuration_WhenRandomReturnsLowestValue_DurationIs10()
        {
            var worker = ThreadWorker.CreateWithRandomDuration("Thread1", FakeRandom.AlwaysMin());

            Assert.AreEqual(10, worker.Duration);
        }

        [TestMethod]
        public void CreateWithRandomDuration_WhenRandomReturnsHighestValue_DurationIs50()
        {
            var worker = ThreadWorker.CreateWithRandomDuration("Thread1", FakeRandom.AlwaysMax());

            Assert.AreEqual(50, worker.Duration);
        }

        [TestMethod]
        public void CreateWithRandomDuration_WithSeededRandom_AlwaysStaysWithin10To50()
        {
            // Fiksni seed: test je deterministicki, a i dalje koristi pravi Random.
            var random = new Random(12345);

            var durations = Enumerable.Range(0, 2000)
                .Select(_ => ThreadWorker.CreateWithRandomDuration("Thread", random).Duration)
                .ToList();

            Assert.AreEqual(ThreadWorker.MinDurationSeconds, durations.Min());
            Assert.AreEqual(ThreadWorker.MaxDurationSeconds, durations.Max());
        }

        [TestMethod]
        public void CreateWithRandomDuration_WhenRandomIsNull_Throws()
        {
            Assert.ThrowsException<ArgumentNullException>(() => ThreadWorker.CreateWithRandomDuration("Thread1", null));
        }
    }
}
