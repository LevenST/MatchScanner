using System.Windows.Input;


namespace MatchScanner
{
    public class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;
        private bool _lastCanExecute;

        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
            _lastCanExecute = CanExecute(null);
        }

        public bool CanExecute(object? parameter)
        {
            bool current = _canExecute?.Invoke() ?? true;
            if (current != _lastCanExecute)
            {
                _lastCanExecute = current;
                CanExecuteChanged?.Invoke(this, EventArgs.Empty);
            }
            return current;
        }

        public void Execute(object? parameter) => _execute();
        
        public event EventHandler? CanExecuteChanged;
    }
}
