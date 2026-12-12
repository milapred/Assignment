using Assignment.UITests.Infrastructure;
using FlaUI.Core.AutomationElements;
using System.Linq;

namespace Assignment.UITests.Pages
{
    /// <summary>Loaders ekran onako kako ga vidi korisnik: vrednosti se citaju iz progress barova.</summary>
    internal sealed class LoadersPage
    {
        public const int ThreadCount = 3;

        private readonly AppSession _app;

        private LoadersPage(AppSession app)
        {
            _app = app;
        }

        public static LoadersPage Open(AppSession app)
        {
            app.Button(UiIds.LoadersButton).Click();
            app.WaitFor(UiIds.LoadersView);
            return new LoadersPage(app);
        }

        public ProgressBar ThreadProgressBar(int thread) =>
            _app.WaitFor(UiIds.ThreadProgressBar(thread)).AsProgressBar();

        public double ThreadProgress(int thread) => ThreadProgressBar(thread).Value;

        public double[] AllThreadProgress() =>
            Enumerable.Range(1, ThreadCount).Select(ThreadProgress).ToArray();

        public double TotalProgress => _app.WaitFor(UiIds.TotalProgressBar).AsProgressBar().Value;

        public Button CancelButton(int thread) => _app.Button(UiIds.ThreadCancelButton(thread));

        /// <summary>Klik na Cancel i cekanje da aplikacija obradi klik (dugme postaje onemoguceno).</summary>
        public void Cancel(int thread)
        {
            CancelButton(thread).Click();
            UiWait.Until(() => !CancelButton(thread).IsEnabled, $"Cancel of thread {thread} to be processed");
        }

        /// <summary>Ceka da thread napreduje bar jednom u odnosu na trenutno prikazanu vrednost.</summary>
        public double WaitForProgress(int thread)
        {
            double before = ThreadProgress(thread);
            double after = before;
            UiWait.Until(() => (after = ThreadProgress(thread)) > before, $"thread {thread} progress to increase from {before:0.##}");
            return after;
        }
    }
}
