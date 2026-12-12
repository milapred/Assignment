using FlaUI.Core;
using FlaUI.Core.AutomationElements;
using FlaUI.UIA3;
using System;

namespace Assignment.UITests.Infrastructure
{
    // Jedna pokrenuta instanca aplikacije i pristup njenom glavnom prozoru
    internal sealed class AppSession : IDisposable
    {
        private static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(20);
        private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

        private readonly Application _application;
        private readonly UIA3Automation _automation;

        private AppSession(Application application, UIA3Automation automation, Window mainWindow)
        {
            _application = application;
            _automation = automation;
            MainWindow = mainWindow;
        }

        public Window MainWindow { get; }

        public static AppSession Launch()
        {
            var application = Application.Launch(AppLocator.FindExecutable());
            var automation = new UIA3Automation();
            try
            {
                var window = application.GetMainWindow(automation, StartupTimeout);
                if (window == null)
                    throw new InvalidOperationException("Main window did not appear.");

                // Bootstrapper postavlja naslov tek posle prikaza prozora; tada je aplikacija spremna.
                UiWait.Until(() => window.Title == UiIds.MainWindowTitle, StartupTimeout, "main window title");
                window.SetForeground();
                return new AppSession(application, automation, window);
            }
            catch
            {
                Kill(application);
                automation.Dispose();
                throw;
            }
        }

        // Element sa datim AutomationId-jem ili null ako trenutno nije prikazan
        public AutomationElement Find(string automationId) =>
            MainWindow.FindFirstDescendant(cf => cf.ByAutomationId(automationId));

        public bool IsShown(string automationId) => Find(automationId) != null;

        public AutomationElement WaitFor(string automationId)
        {
            AutomationElement element = null;
            UiWait.Until(() => (element = Find(automationId)) != null, $"element '{automationId}' to be shown");
            return element;
        }

        public void WaitUntilGone(string automationId) =>
            UiWait.Until(() => Find(automationId) == null, $"element '{automationId}' to disappear");

        public Button Button(string automationId) => WaitFor(automationId).AsButton();

        public void Dispose()
        {
            try
            {
                if (!_application.HasExited)
                {
                    _application.Close();
                    UiWait.TryUntil(() => _application.HasExited, ShutdownTimeout);
                }
            }
            finally
            {
                Kill(_application);
                _application.Dispose();
                _automation.Dispose();
            }
        }

        private static void Kill(Application application)
        {
            try
            {
                if (!application.HasExited) application.Kill();
            }
            catch (Exception)
            {
                // Proces je vec zavrsen.
            }
        }
    }
}
 