using Assignment.Models;
using System;
using System.Collections.ObjectModel;

namespace Assignment.ViewModels
{
    public class ToDoListViewModel : ViewModelBase
    {
        public ToDoSubmitViewModel ToDoSubmitViewModel { get; set; }

        public ObservableCollection<ToDoItem> Items { get; } = new ObservableCollection<ToDoItem>();

        public ToDoListViewModel()
        {
            Initialize();
        }

        private void Initialize()
        {
            ToDoSubmitViewModel = new ToDoSubmitViewModel();
            ToDoSubmitViewModel.ItemSubmitted += OnItemSubmitted;
        }

        public void AddItem(ToDoItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            ToDoOrdering.Insert(Items, item);
        }

        private void OnItemSubmitted(object sender, ToDoItem item) => AddItem(item);
    }
}
