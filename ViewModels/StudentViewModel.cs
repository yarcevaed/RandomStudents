using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using WpfApp8.Models;

namespace WpfApp8.ViewModels
{
    public class StudentViewModel : INotifyPropertyChanged
    {
        public Student Model { get; }
        public string GroupName { get; set; } = "";

        public StudentViewModel(Student model) => Model = model;

        public Guid Id => Model.Id;
        public string FullName => Model.FullName;
        public string ShortName => Model.ShortName;

        private bool _isPresent = true;
        public bool IsPresent
        {
            get => _isPresent;
            set { if (_isPresent == value) return; _isPresent = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsAvailable)); }
        }

        private bool _isExcluded;
        public bool IsExcluded
        {
            get => _isExcluded;
            set { if (_isExcluded == value) return; _isExcluded = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsAvailable)); }
        }

        // Доступен для розыгрыша: присутствует и не исключён
        public bool IsAvailable => IsPresent && !IsExcluded;

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? n = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}
