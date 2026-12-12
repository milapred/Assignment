using Assignment.Models;
using Assignment.ViewModels;
using Caliburn.Micro;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace Assignment.Tests.Integration
{
    // LoadersViewModel + ThreadWorker sa pravim pozadinskim thread-ovima.
    // Jedan "korak" traje TickInterval umesto 1 s, da test ne bi trajao desetinama sekundi.
    [TestClass]
    [TestCategory("Integration")]
    public class LoadersIntegrationTests
    {
        private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(10);

        // Trajanje u koracima: dovoljno dugo da thread-ovi ne zavrse pre provere (~5 s).
        private const int LongDuration = 500;

        private LoadersViewModel _vm;

        private LoadersViewModel Start(params int[] durations)
        {
            var workers = durations.Select((d, i) => new ThreadWorker($"Thread{i + 1}", d));
            _vm = new LoadersViewModel(workers, TickInterval);
            return _vm;
        }

        [TestCleanup]
        public void CleanUp()
        {
            // Nijedan thread ne sme da nadzivi test.
            if (_vm != null)
            {
                foreach (var worker in _vm.Threads) worker.Cancel();
            }
        }

        [TestMethod]
        public void RealThreads_ProgressIncreasesOverTime()
        {
            var vm = Start(LongDuration, LongDuration, LongDuration);

            Wait.Until(() => vm.Threads.All(t => t.Elapsed >= 3), "every thread to advance at least 3 ticks");
            var firstSnapshot = vm.Threads.Select(t => t.Progress).ToArray();

            Wait.Until(() => vm.Threads.Select((t, i) => t.Progress > firstSnapshot[i]).All(x => x),
                "every thread to advance further");

            Assert.IsTrue(vm.Threads.All(t => t.Progress > 0 && t.Progress < 100));
            Assert.IsTrue(vm.TotalProgress > 0);
        }

        [TestMethod]
        public void RealThreads_RunToCompletionAndStopAt100()
        {
            var vm = Start(5, 10, 15);

            Wait.Until(() => vm.Threads.All(t => t.IsCompleted), "all threads to complete");

            Assert.IsTrue(vm.Threads.All(t => t.Progress == 100.0 && t.Elapsed == t.Duration));
            Assert.AreEqual(100.0, vm.TotalProgress);
            Assert.IsTrue(vm.Threads.All(t => t.IsActive), "completed threads are not cancelled");
        }

        [TestMethod]
        public void CancelledThread_StopsProgressing_WhileOthersContinue()
        {
            var vm = Start(LongDuration, LongDuration, LongDuration);
            var cancelled = vm.Threads[0];
            Wait.Until(() => cancelled.Elapsed >= 3, "first thread to make some progress");

            vm.CancelCommand.Execute(cancelled);
            int frozenElapsed = cancelled.Elapsed;
            int othersAtCancel = vm.Threads[1].Elapsed;

            // Ostali thread-ovi moraju da odrade jos dosta koraka; za to vreme cancelovani stoji.
            Wait.Until(() => vm.Threads[1].Elapsed >= othersAtCancel + 20, "other threads to keep progressing");

            Assert.IsFalse(cancelled.IsActive);
            Assert.AreEqual(frozenElapsed, cancelled.Elapsed, "cancelled thread must not progress");
            Assert.IsTrue(vm.Threads[2].Elapsed > frozenElapsed);
        }

        [TestMethod]
        public void TotalProgress_IsUpdatedWhileThreadsRun()
        {
            var vm = Start(LongDuration, LongDuration, LongDuration);
            int notifications = 0;
            vm.PropertyChanged += (s, e) =>
            {
                if (e.PropertyName == nameof(LoadersViewModel.TotalProgress)) Interlocked.Increment(ref notifications);
            };

            Wait.Until(() => Volatile.Read(ref notifications) >= 10, "TotalProgress change notifications");
            double first = vm.TotalProgress;
            Wait.Until(() => vm.TotalProgress > first, "TotalProgress to grow");
        }

        [TestMethod]
        public void TotalProgress_ExcludesCancelledThread()
        {
            // Thread1 je dug pa ga cancelujemo usred rada; Thread2 i Thread3 brzo zavrse.
            var vm = Start(LongDuration, 10, 20);
            Wait.Until(() => vm.Threads[0].Elapsed >= 2, "first thread to start progressing");

            vm.CancelCommand.Execute(vm.Threads[0]);
            Wait.Until(() => vm.Threads[1].IsCompleted && vm.Threads[2].IsCompleted, "remaining threads to complete");

            // Cancelovani thread je zaustavljen ispod 100%, ali ne ulazi u prosek.
            Assert.IsTrue(vm.Threads[0].Progress < 100);
            Assert.AreEqual(100.0, vm.TotalProgress);
        }

        [TestMethod]
        public void TotalProgress_WhenAllThreadsCancelledWhileRunning_IsZero()
        {
            var vm = Start(LongDuration, LongDuration, LongDuration);
            Wait.Until(() => vm.Threads.All(t => t.Elapsed >= 1), "every thread to make some progress");

            foreach (var worker in vm.Threads) vm.CancelCommand.Execute(worker);

            Assert.AreEqual(0.0, vm.TotalProgress);
            Assert.IsTrue(vm.Threads.All(t => t.Progress > 0), "threads keep the progress they reached");
        }

        [TestMethod]
        public void DeactivatingView_StopsAllThreadsWithoutCancellingThem()
        {
            // Caliburn zivotni ciklus: kada Shell zameni ActiveItem, stari LoadersViewModel se deaktivira.
            var vm = Start(LongDuration, LongDuration, LongDuration);
            ((IActivate)vm).ActivateAsync(CancellationToken.None).GetAwaiter().GetResult();
            Wait.Until(() => vm.Threads.All(t => t.Elapsed >= 2), "threads to start");

            ((IDeactivate)vm).DeactivateAsync(true, CancellationToken.None).GetAwaiter().GetResult();

            // Korak koji je vec bio u toku sme da se zavrsi; posle toga vrednosti moraju da miruju.
            int[] settled = WaitUntilStable(vm.Threads);
            Thread.Sleep(TimeSpan.FromTicks(TickInterval.Ticks * 20));

            CollectionAssert.AreEqual(settled, vm.Threads.Select(t => t.Elapsed).ToArray(), "threads must stop after deactivation");
            Assert.IsTrue(vm.Threads.All(t => t.IsActive));
        }

        private static int[] WaitUntilStable(IReadOnlyList<ThreadWorker> threads)
        {
            int[] previous = threads.Select(t => t.Elapsed).ToArray();
            int[] current = previous;
            Wait.Until(() =>
            {
                Thread.Sleep(TimeSpan.FromTicks(TickInterval.Ticks * 3));
                current = threads.Select(t => t.Elapsed).ToArray();
                bool stable = current.SequenceEqual(previous);
                previous = current;
                return stable;
            }, "thread progress to settle");
            return current;
        }
    }
}
 