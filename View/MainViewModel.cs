using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace MatchScanner
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly IMatchCrawler _crawler;
        private bool _isBusy;
        private string _progressLog = "";
        private string _siteDataUrl = "";
        
        public ICommand StartCommand { get; }
        public bool IsBusy { get => _isBusy; set => SetField(ref _isBusy, value); }
        public string ProgressLog { get => _progressLog; set => SetField(ref _progressLog, value); }
        public string SiteDataUrl { get => _siteDataUrl; set => SetField(ref _siteDataUrl, value); }
        
        public MainViewModel()
        {
            _crawler = ServiceFactory.BuildHarmonyPatchCrawler();
            StartCommand = new RelayCommand(StartCrawl);
        }
        
        private async void StartCrawl()
        {
            if (string.IsNullOrWhiteSpace(SiteDataUrl))
            {
                ProgressLog += "Please enter a site data URL\n";
                return;
            }

            IsBusy = true;
            ProgressLog += $"Starting crawl for {SiteDataUrl}...\n";
            await _crawler.CrawlFromSiteDataAsync(SiteDataUrl);
            IsBusy = false;
            ProgressLog += "Crawl completed\n";
        }
        
        public event PropertyChangedEventHandler? PropertyChanged;
        internal void OnPropertyChanged([CallerMemberName] string? propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        
        internal bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
