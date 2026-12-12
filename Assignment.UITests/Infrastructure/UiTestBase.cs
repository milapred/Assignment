using FlaUI.Core.Capturing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using System.IO;

namespace Assignment.UITests.Infrastructure
{
    /// <summary>
    /// Svaki test dobija svezu instancu aplikacije (nezavisnost testova). Ako test padne,
    /// pre zatvaranja aplikacije snima se screenshot i prilaze rezultatu testa.
    /// </summary>
    public abstract class UiTestBase
    {
        public TestContext TestContext { get; set; }

        internal AppSession App { get; private set; }

        [TestInitialize]
        public void LaunchApplication()
        {
            App = AppSession.Launch();
        }

        [TestCleanup]
        public void CloseApplication()
        {
            try
            {
                if (TestContext.CurrentTestOutcome != UnitTestOutcome.Passed)
                {
                    SaveScreenshot();
                }
            }
            finally
            {
                App?.Dispose();
                App = null;
            }
        }

        private void SaveScreenshot()
        {
            try
            {
                var directory = Path.Combine(TestContext.TestResultsDirectory ?? Path.GetTempPath(), "UiFailures");
                Directory.CreateDirectory(directory);
                var file = Path.Combine(directory, $"{TestContext.TestName}_{DateTime.Now:yyyyMMdd_HHmmss}.png");

                Capture.Screen().ToFile(file);
                TestContext.AddResultFile(file);
                TestContext.WriteLine($"Screenshot saved: {file}");
            }
            catch (Exception ex)
            {
                TestContext.WriteLine($"Could not save screenshot: {ex.Message}");
            }
        }
    }
}
