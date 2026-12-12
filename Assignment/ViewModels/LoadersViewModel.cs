using Assignment.Commands;
using Assignment.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Assignment.ViewModels
{
    public class LoadersViewModel : ViewModelBase
    {
        public const int ThreadCount = 3;

        private static readonly Random SharedRandom = new Random();

        public IReadOnlyList<ThreadWorker> Threads { get; }

        public ICommand CancelCommand { get; }

        public LoadersViewModel()
            : this(SharedRandom, startThreads: true)
        {
        }

        // Pravi ThreadCount thread-ova sa nasumicnim trajanjem, startThreads = false se koristi u unit testovima.
        public LoadersViewModel(Random random, bool startThreads)
            : this(CreateDefaultThreads(random), startThreads)
        {
        }

        public LoadersViewModel(IEnumerable<ThreadWorker> threads, bool startThreads)
            : this(threads, startThreads ? (Action<ThreadWorker>)(worker => worker.Start()) : null)
        {
        }

        // Pokrece thread-ove sa zadatim intervalom umesto 1 s, koristi se u integracionim testovima.
        public LoadersViewModel(IEnumerable<ThreadWorker> threads, TimeSpan tickInterval)
            : this(threads, worker => worker.Start(tickInterval))
        {
        }

        private LoadersViewModel(IEnumerable<ThreadWorker> threads, Action<ThreadWorker> startWorker)
        {
            if (threads == null) throw new ArgumentNullException(nameof(threads));

            Threads = threads.ToList().AsReadOnly();
            CancelCommand = new RelayCommand(CancelThread);

            foreach (var worker in Threads)
            {
                worker.PropertyChanged += OnWorkerPropertyChanged;
            }

            if (startWorker != null)
            {
                foreach (var worker in Threads)
                {
                    startWorker(worker);
                }
            }
        }

        // Prosek napretka aktivnih (ne-cancelovanih) thread-ova; 0 ako su svi cancelovani.
        public double TotalProgress
        {
            get
            {
                var activeProgress = Threads
                    .Where(t => t.IsActive)
                    .Select(t => t.Progress)
                    .ToList();

                return activeProgress.Count == 0 ? 0.0 : activeProgress.Average();
            }
        }

        public static IEnumerable<ThreadWorker> CreateDefaultThreads(Random random)
        {
            return Enumerable.Range(1, ThreadCount)
                .Select(i => ThreadWorker.CreateWithRandomDuration($"Thread{i}", random))
                .ToList();
        }

        private void CancelThread(object parameter)
        {
            (parameter as ThreadWorker)?.Cancel();
        }

        private void OnWorkerPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ThreadWorker.Progress) ||
                e.PropertyName == nameof(ThreadWorker.IsActive))
            {
                OnPropertyChanged(nameof(TotalProgress));
            }
        }

        protected override Task OnDeactivateAsync(bool close, CancellationToken cancellationToken)
        {
            // ShellViewModel pravi novi LoadersViewModel pri svakom kliku na "Loaders",
            // thread-ovi prethodne instance se stopiraju da ne bi ostali da rade u pozadini.
            foreach (var worker in Threads)
            {
                worker.Stop();
            }

            return base.OnDeactivateAsync(close, cancellationToken);
        }
    }
}
 