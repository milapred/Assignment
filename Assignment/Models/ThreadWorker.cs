using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;

namespace Assignment.Models
{
    // Jedan "loader" thread. Logika napretka (Duration/Elapsed/Progress) je odvojena od tajmera koji pomera Elapsed, pa se model moze testirati bez pravih thread-ova.
    public class ThreadWorker : INotifyPropertyChanged
    {
        public const int MinDurationSeconds = 10;
        public const int MaxDurationSeconds = 50;

        private static readonly TimeSpan DefaultTickInterval = TimeSpan.FromSeconds(1);

        private readonly object _sync = new object();
        private int _duration;
        private int _elapsed;
        private bool _isActive = true;
        private CancellationTokenSource _cts;
        private Thread _thread;

        public ThreadWorker(string name, int duration)
        {
            Name = name;
            Duration = duration;
        }

        /// <summary>Kreira worker sa nasumicnim trajanjem u opsegu [10, 50] sekundi.</summary>
        public static ThreadWorker CreateWithRandomDuration(string name, Random random)
        {
            if (random == null) throw new ArgumentNullException(nameof(random));
            return new ThreadWorker(name, random.Next(MinDurationSeconds, MaxDurationSeconds + 1));
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public string Name { get; }

        // Ukupno vreme izvrsavanja u sekundama
        public int Duration
        {
            get { lock (_sync) return _duration; }
            set
            {
                if (value <= 0) throw new ArgumentOutOfRangeException(nameof(value), "Duration must be positive.");
                lock (_sync)
                {
                    _duration = value;
                    if (_elapsed > _duration) _elapsed = _duration;
                }
                RaiseProgressChanged(nameof(Duration));
            }
        }

        // Broj proteklih sekundi (0..Duration).
        public int Elapsed
        {
            get { lock (_sync) return _elapsed; }
            set
            {
                lock (_sync)
                {
                    _elapsed = Math.Max(0, Math.Min(value, _duration));
                }
                RaiseProgressChanged(nameof(Elapsed));
            }
        }

        //Napredak u procentima: (Elapsed / Duration) * 100
        public double Progress
        {
            get
            {
                lock (_sync)
                {
                    return _duration <= 0 ? 0.0 : _elapsed * 100.0 / _duration;
                }
            }
        }

        //True dok thread nije cancelovan (zavrsen thread ostaje aktivan)
        public bool IsActive
        {
            get { lock (_sync) return _isActive; }
        }

        public bool IsCompleted
        {
            get { lock (_sync) return _elapsed >= _duration; }
        }

        public bool CanCancel
        {
            get { lock (_sync) return _isActive && _elapsed < _duration; }
        }

        //Pokrece pozadinski thread koji svake sekunde poziva <see cref="Tick"/>
        public void Start() => Start(DefaultTickInterval);

        //Pokrece thread sa zadatim intervalom (podesivo radi integracionih testova)
        public void Start(TimeSpan tickInterval)
        {
            if (tickInterval <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(tickInterval));

            lock (_sync)
            {
                if (_thread != null || !_isActive || _elapsed >= _duration) return;

                _cts = new CancellationTokenSource();
                var token = _cts.Token;
                _thread = new Thread(() => Run(tickInterval, token))
                {
                    IsBackground = true,
                    Name = Name
                };
                _thread.Start();
            }
        }

        // Pomera Elapsed za jednu sekundu. Vraca false kada je worker zavrsen ili stopiran
        public bool Tick()
        {
            bool advanced;
            bool completed;
            lock (_sync)
            {
                advanced = _isActive && _elapsed < _duration;
                if (advanced) _elapsed++;
                completed = _elapsed >= _duration;
            }

            if (advanced) RaiseProgressChanged(nameof(Elapsed));
            return advanced && !completed;
        }

        //Zaustavlja thread i oznacava ga kao stopiran
        public void Cancel()
        {
            lock (_sync)
            {
                if (!_isActive) return;
                _isActive = false;
                _cts?.Cancel();
            }

            OnPropertyChanged(nameof(IsActive));
            OnPropertyChanged(nameof(CanCancel));
        }

        // Zaustavlja pozadinski thread bez oznacavanja kao cancelovan
        // (npr. kada se LoadersView zatvori).
        public void Stop()
        {
            lock (_sync)
            {
                _cts?.Cancel();
            }
        }

        private void Run(TimeSpan tickInterval, CancellationToken token)
        {
            try
            {
                // WaitOne vraca true cim se token cancel-uje, pa thread odmah izlazi.
                while (!token.WaitHandle.WaitOne(tickInterval))
                {
                    if (!Tick()) break;
                }
            }
            finally
            {
                lock (_sync)
                {
                    _cts?.Dispose();
                    _cts = null;
                }
            }
        }

        private void RaiseProgressChanged(string changedProperty)
        {
            OnPropertyChanged(changedProperty);
            OnPropertyChanged(nameof(Progress));
            OnPropertyChanged(nameof(IsCompleted));
            OnPropertyChanged(nameof(CanCancel));
        }

        // Event se podize van lock-a; WPF binding sam marshaluje promenu skalarnih
        // propertija sa pozadinskog thread-a na UI thread.
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
