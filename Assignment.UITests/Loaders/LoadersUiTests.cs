using Assignment.UITests.Infrastructure;
using Assignment.UITests.Pages;
using FlaUI.Core.Definitions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.Linq;

namespace Assignment.UITests.Loaders
{
    // Scenario 2: 3 thread-a sa napretkom; napredak raste; Cancel zaustavlja napredak tog thread-a;
    // Total progress se menja u skladu sa pravilima.
    // Aplikacija radi sa pravim trajanjem (10-50 s, korak 1 s), pa testovi cekaju na promenu prikaza.
    [TestClass]
    [TestCategory("UI")]
    public class LoadersUiTests : UiTestBase
    {
        private const double Tolerance = 0.01;

        [TestMethod]
        public void ThreeThreadsAreShown_EachWithProgressAndCancelButton()
        {
            var page = LoadersPage.Open(App);

            for (int thread = 1; thread <= LoadersPage.ThreadCount; thread++)
            {
                var bar = page.ThreadProgressBar(thread);
                Assert.AreEqual(ControlType.ProgressBar, bar.ControlType);
                Assert.AreEqual(0.0, bar.Minimum);
                Assert.AreEqual(100.0, bar.Maximum);
                Assert.IsTrue(page.CancelButton(thread).IsEnabled, $"Cancel {thread} should be enabled");
            }

            UiWait.Until(() => page.AllThreadProgress().All(p => p > 0), "all threads to show some progress");
        }

        [TestMethod]
        public void ThreadProgress_IncreasesOverTime()
        {
            var page = LoadersPage.Open(App);

            for (int thread = 1; thread <= LoadersPage.ThreadCount; thread++)
            {
                double first = page.WaitForProgress(thread);
                double second = page.WaitForProgress(thread);
                Assert.IsTrue(second > first && second <= 100, $"thread {thread}: {first} -> {second}");
            }
        }

        [TestMethod]
        public void Cancel_StopsProgressOfThatThreadOnly()
        {
            var page = LoadersPage.Open(App);
            page.WaitForProgress(1);

            page.Cancel(1);
            // Azuriranje koje je bilo na putu ka ekranu u trenutku klika sme da stigne;
            // posle jednog koraka drugog thread-a vrednost cancelovanog je konacna.
            page.WaitForProgress(2);
            double frozen = page.ThreadProgress(1);

            // Thread 2 i 3 nastavljaju da napreduju jos dva koraka, a thread 1 stoji.
            page.WaitForProgress(2);
            page.WaitForProgress(3);
            page.WaitForProgress(2);

            Assert.AreEqual(frozen, page.ThreadProgress(1), "cancelled thread must not progress");
            Assert.IsTrue(frozen > 0, "cancelled thread keeps the progress it reached");
            Assert.IsFalse(page.CancelButton(1).IsEnabled);
            Assert.IsTrue(page.CancelButton(2).IsEnabled);
            Assert.IsTrue(page.CancelButton(3).IsEnabled);
        }

        [TestMethod]
        public void TotalProgress_IsAverageOfAllThreads_WhileAllAreActive()
        {
            var page = LoadersPage.Open(App);
            UiWait.Until(() => page.AllThreadProgress().All(p => p > 0), "all threads to show some progress");

            // Vrednosti se menjaju svake sekunde, pa se ceka konzistentan snimak ekrana.
            UiWait.Until(() => Math.Abs(page.TotalProgress - page.AllThreadProgress().Average()) < Tolerance,
                "total progress to equal the average of all three threads");

            double before = page.TotalProgress;
            UiWait.Until(() => page.TotalProgress > before, "total progress to increase");
        }

        [TestMethod]
        public void TotalProgress_AfterCancel_IsAverageOfRemainingActiveThreads()
        {
            var page = LoadersPage.Open(App);
            UiWait.Until(() => page.AllThreadProgress().All(p => p > 0), "all threads to show some progress");

            page.Cancel(1);

            UiWait.Until(() =>
            {
                double[] p = page.AllThreadProgress();
                return Math.Abs(page.TotalProgress - (p[1] + p[2]) / 2) < Tolerance;
            }, "total progress to equal the average of threads 2 and 3 only");

            double before = page.TotalProgress;
            UiWait.Until(() => page.TotalProgress > before, "total progress to keep increasing from active threads");
        }

        [TestMethod]
        public void TotalProgress_WhenAllThreadsCancelled_IsZero()
        {
            var page = LoadersPage.Open(App);
            UiWait.Until(() => page.AllThreadProgress().All(p => p > 0), "all threads to show some progress");

            for (int thread = 1; thread <= LoadersPage.ThreadCount; thread++)
            {
                page.Cancel(thread);
            }

            UiWait.Until(() => page.TotalProgress == 0.0, "total progress to drop to 0");
            Assert.IsTrue(page.AllThreadProgress().All(p => p > 0), "threads keep the progress they reached");
        }
    }
}
