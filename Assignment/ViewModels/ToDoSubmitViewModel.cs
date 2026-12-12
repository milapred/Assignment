using Assignment.Commands;
using Assignment.Models;
using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace Assignment.ViewModels
{
    public class ToDoSubmitViewModel : ViewModelBase
    {
        private string _itemName;
        private int _selectedPriority = ToDoItem.HighestPriority;

        public string ItemName
        {
            get => _itemName;
            set
            {
                _itemName = value;
                OnPropertyChanged(nameof(ItemName));
                OnPropertyChanged(nameof(CanSubmit));
            }
        }

        public int SelectedPriority
        {
            get => _selectedPriority;
            set
            {
                _selectedPriority = value;
                OnPropertyChanged(nameof(SelectedPriority));
                OnPropertyChanged(nameof(CanSubmit));
            }
        }

        public List<int> Priorities { get; private set; }

        public ICommand SubmitCommand { get; private set; }

        public bool CanSubmit =>
            !string.IsNullOrWhiteSpace(ItemName) && ToDoItem.IsValidPriority(SelectedPriority);

        //Pokreće se kada korisnik uspesno submit-uje novu stavku
        public event EventHandler<ToDoItem> ItemSubmitted;

        public ToDoSubmitViewModel()
        {
            Initialize();
        }

        private void Initialize()
        {
            SubmitCommand = new RelayCommand(SubmitItem, _ => CanSubmit);
            Priorities = new List<int> { 1, 2, 3 };
        }

        private void SubmitItem(object obj)
        {
            if (!CanSubmit) return;

            var item = new ToDoItem(ItemName, SelectedPriority);
            ItemSubmitted?.Invoke(this, item);

            // Polje za ime se prazni za sledeci unos, izabrani prioritet ostaje.
            ItemName = string.Empty;
        }
    }
}
