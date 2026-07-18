using CommunityToolkit.Mvvm.ComponentModel;
using HSoft.Boardgame.Mobile.Services;

namespace HSoft.Boardgame.Mobile.ViewModels
{
    public abstract class BaseViewModel : ObservableValidator, IQueryAttributable, IDisposable
    {
        private readonly SemaphoreSlim _isBusyLock = new(1, 1);

        private bool _isInitialized;
        private bool _isBusy;
        private bool _disposedValue;

        public INavigationService NavigationService { get; set; }

        public BaseViewModel(INavigationService navigationService)
        {
            NavigationService = navigationService;
        }

        public bool IsInitialized
        {
            get => _isInitialized;
            set => SetProperty(ref _isInitialized, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    OnPropertyChanged(nameof(IsNotBusy));
                }
            }
        }

        public bool IsNotBusy
        {
            get => !IsBusy;
        }

        public virtual Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task IsBusyFor(Func<Task> unitOfWork)
        {
            await _isBusyLock.WaitAsync();

            try
            {
                IsBusy = true;

                await unitOfWork();
            }
            finally
            {
                IsBusy = false;
                _isBusyLock.Release();
            }
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposedValue)
            {
                if (disposing)
                {
                    _isBusyLock?.Dispose();
                }

                _disposedValue = true;
            }
        }

        public void Dispose()
        {
            // Do not change this code. Put cleanup code in 'Dispose(bool disposing)' method
            Dispose(disposing: true);
            GC.SuppressFinalize(this);
        }

        public virtual void ApplyQueryAttributes(IDictionary<string, object> query)
        {
        }
    }
}