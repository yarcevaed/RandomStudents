using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using WpfApp8.Commands;
using WpfApp8.Models;

namespace WpfApp8.ViewModels
{
    public class MainWindowViewModel : INotifyPropertyChanged
    {
        // ============ Коллекции ============
        public ObservableCollection<StudentViewModel> Students { get; } = new();
        public ObservableCollection<StudentViewModel> FilteredStudents { get; } = new();
        public ObservableCollection<WheelSectorViewModel> WheelSectors { get; } = new();
        public ObservableCollection<ProbabilityItemViewModel> Probabilities { get; } = new();
        public ObservableCollection<string> RecentDraws { get; } = new();
        public ObservableCollection<string> AvailableGroups { get; } = new();

        private static readonly string[] Palette =
        {
        "#7C4DFF", "#FF4D6D", "#3DDC84", "#FFB020",
        "#4DB8FF", "#FF6EC7", "#A0E060", "#FF8C42"
    };

        // ============ Событие для анимации ============
        /// <summary>CenterAngle, SweepAngle, FastMode</summary>
        public event Action<double, double, bool>? SpinRequested;

        // ============ Свойства ============
        private string? _selectedGroup;
        public string? SelectedGroup
        {
            get => _selectedGroup;
            set { _selectedGroup = value; OnPropertyChanged(); }
        }

        private string _searchQuery = "";
        public string SearchQuery
        {
            get => _searchQuery;
            set { _searchQuery = value; OnPropertyChanged(); ApplyFilter(); }
        }

        public int PresentCount => Students.Count(s => s.IsPresent);
        public int ExcludedCount => Students.Count(s => s.IsExcluded);
        public int AvailableStudentsCount => Students.Count(s => s.IsAvailable);

        private string _sessionStatus = "Готово";
        public string SessionStatus
        {
            get => _sessionStatus;
            set { _sessionStatus = value; OnPropertyChanged(); }
        }

        private bool _hasResult;
        public bool HasResult
        {
            get => _hasResult;
            set { _hasResult = value; OnPropertyChanged(); }
        }

        private string _selectedStudentFullName = "";
        public string SelectedStudentFullName
        {
            get => _selectedStudentFullName;
            set { _selectedStudentFullName = value; OnPropertyChanged(); }
        }

        private string _selectedStudentGroup = "";
        public string SelectedStudentGroup
        {
            get => _selectedStudentGroup;
            set { _selectedStudentGroup = value; OnPropertyChanged(); }
        }

        private bool _isSingleMode = true;
        public bool IsSingleMode
        {
            get => _isSingleMode;
            set { _isSingleMode = value; OnPropertyChanged(); OnPropertyChanged(nameof(CanSpin)); }
        }

        private bool _isMultipleMode;
        public bool IsMultipleMode
        {
            get => _isMultipleMode;
            set { _isMultipleMode = value; OnPropertyChanged(); }
        }

        private bool _isQueueMode;
        public bool IsQueueMode
        {
            get => _isQueueMode;
            set { _isQueueMode = value; OnPropertyChanged(); }
        }

        private int _selectionCount = 3;
        public int SelectionCount
        {
            get => _selectionCount;
            set { _selectionCount = Math.Max(1, value); OnPropertyChanged(); }
        }

        private bool _isUniform = true;
        public bool IsUniform
        {
            get => _isUniform;
            set
            {
                if (!value) return;
                _isUniform = true; _isAdaptive = false;
                OnPropertyChanged(); OnPropertyChanged(nameof(IsAdaptive));
                ResetAllWeights(); RebuildWheel(); UpdateProbabilities();
            }
        }

        private bool _isAdaptive;
        public bool IsAdaptive
        {
            get => _isAdaptive;
            set
            {
                if (!value) return;
                _isAdaptive = true; _isUniform = false;
                OnPropertyChanged(); OnPropertyChanged(nameof(IsUniform));
                RebuildWheel(); UpdateProbabilities();
            }
        }

        private bool _banConsecutiveRepeats;
        public bool BanConsecutiveRepeats
        {
            get => _banConsecutiveRepeats;
            set { _banConsecutiveRepeats = value; OnPropertyChanged(); }
        }

        private bool _fastMode;
        public bool FastMode
        {
            get => _fastMode;
            set { _fastMode = value; OnPropertyChanged(); }
        }

        private bool _canSpin = true;
        public bool CanSpin
        {
            get => _canSpin;
            set { _canSpin = value; OnPropertyChanged(); SpinCommand.RaiseCanExecuteChanged(); }
        }

        private string _statusMessage = "Готово к работе";
        public string StatusMessage
        {
            get => _statusMessage;
            set { _statusMessage = value; OnPropertyChanged(); }
        }

        private DateTime _lastSaveTime = DateTime.Now;
        public DateTime LastSaveTime
        {
            get => _lastSaveTime;
            set { _lastSaveTime = value; OnPropertyChanged(); }
        }

        // ============ Команды ============
        public RelayCommand SpinCommand { get; }
        public RelayCommand MarkAllPresentCommand { get; }
        public RelayCommand ResetSessionCommand { get; }
        public RelayCommand ResetWeightsCommand { get; }

        // ============ Внутреннее состояние ============
        private StudentViewModel? _pendingSelection;
        private readonly HashSet<Guid> _lastDrawn = new();
        private readonly List<StudentViewModel> _multipleResult = new();

        public MainWindowViewModel()
        {
            SpinCommand = new RelayCommand(_ => StartSpin(), _ => CanSpin && AvailableStudentsCount > 0);
            MarkAllPresentCommand = new RelayCommand(_ => MarkAllPresent());
            ResetSessionCommand = new RelayCommand(_ => ResetSession());
            ResetWeightsCommand = new RelayCommand(_ => { ResetAllWeights(); RebuildWheel(); UpdateProbabilities(); });

            LoadDemoData();
            ApplyFilter();
            RebuildWheel();
            UpdateProbabilities();
        }

        // ============ Демо-данные ============
        private void LoadDemoData()
        {
            var groupName = "ИС-23";
            AvailableGroups.Add(groupName);
            SelectedGroup = groupName;

            var names = new[]
            {
            ("Иванов","Иван","Иванович"),
            ("Петров","Пётр","Сергеевич"),
            ("Сидоров","Алексей",""),
            ("Кузнецова","Мария","Андреевна"),
            ("Смирнов","Дмитрий","Олегович"),
            ("Волкова","Анна","Викторовна"),
            ("Морозов","Никита",""),
            ("Новикова","Елена","Павловна"),
        };

            foreach (var (l, f, m) in names)
                AddStudent(new Student { LastName = l, FirstName = f, MiddleName = m }, groupName);
        }

        private void AddStudent(Student model, string groupName)
        {
            var vm = new StudentViewModel(model) { GroupName = groupName };
            vm.PropertyChanged += OnStudentChanged;
            Students.Add(vm);
        }

        private void OnStudentChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(StudentViewModel.IsPresent) or nameof(StudentViewModel.IsExcluded))
            {
                OnPropertyChanged(nameof(PresentCount));
                OnPropertyChanged(nameof(ExcludedCount));
                OnPropertyChanged(nameof(AvailableStudentsCount));
                RebuildWheel();
                UpdateProbabilities();
                SpinCommand.RaiseCanExecuteChanged();
            }
        }

        // ============ Фильтрация ============
        private void ApplyFilter()
        {
            FilteredStudents.Clear();
            foreach (var s in Students)
            {
                if (string.IsNullOrWhiteSpace(SearchQuery) ||
                    s.FullName.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase))
                    FilteredStudents.Add(s);
            }
        }

        // ============ Построение колеса ============
        public void RebuildWheel()
        {
            WheelSectors.Clear();
            var available = Students.Where(s => s.IsAvailable).ToList();
            if (available.Count == 0) return;

            double total = IsAdaptive
                ? available.Sum(s => Math.Max(0.0001, s.Model.Weight))
                : available.Count;

            double current = 0;
            for (int i = 0; i < available.Count; i++)
            {
                double w = IsAdaptive ? Math.Max(0.0001, available[i].Model.Weight) : 1.0;
                double sweep = 360.0 * w / total;

                var brush = (Brush)new BrushConverter().ConvertFromString(Palette[i % Palette.Length])!;
                WheelSectors.Add(new WheelSectorViewModel(available[i], current, sweep, brush));
                current += sweep;
            }
        }

        // ============ Вероятности ============
        public void UpdateProbabilities()
        {
            Probabilities.Clear();
            var available = Students.Where(s => s.IsAvailable).ToList();
            if (available.Count == 0) return;

            double total = available.Sum(s => Math.Max(0.0001, s.Model.Weight));
            foreach (var s in available)
                Probabilities.Add(new ProbabilityItemViewModel(
                    s.FullName,
                    IsAdaptive ? Math.Max(0.0001, s.Model.Weight) / total : 1.0 / available.Count));
        }

        // ============ Запуск розыгрыша ============
        private void StartSpin()
        {
            var available = Students.Where(s => s.IsAvailable).ToList();
            if (available.Count == 0)
            {
                StatusMessage = "Нет доступных студентов";
                return;
            }

            // Учёт запрета повторов
            var candidates = available;
            if (BanConsecutiveRepeats)
            {
                var filtered = available.Where(s => !_lastDrawn.Contains(s.Id)).ToList();
                if (filtered.Count == 0)
                {
                    StatusMessage = "Невозможно выполнить: все доступные студенты были выбраны в прошлом розыгрыше. " +
                                    "Отключите ограничение или измените параметры.";
                    return;
                }
                candidates = filtered;
            }

            StudentViewModel chosen = PickAdaptiveOrUniform(candidates, IsAdaptive);

            if (chosen.Model == null) return; // safety

            // Запоминаем для ограничения повторов
            _lastDrawn.Clear();
            _lastDrawn.Add(chosen.Id);

            _pendingSelection = chosen;
            HasResult = false;
            CanSpin = false;
            SessionStatus = "Розыгрыш…";
            StatusMessage = $"Выбор из {candidates.Count} участников…";

            var sector = WheelSectors.FirstOrDefault(w => w.Student == chosen);
            if (sector == null)
            {
                // сектор отсутствует — результат без анимации
                OnSpinCompleted();
                return;
            }

            // Запускаем анимацию через code-behind
            SpinRequested?.Invoke(sector.CenterAngle, sector.SweepAngle, FastMode);
        }

        private static StudentViewModel Pick(List<StudentViewModel> candidates)
        {
            // Адаптивный выбор — по весам, равномерный — одинаково
            bool adaptive = candidates[0].Model.Weight != 1.0 || true; // см. ниже
                                                                       // Проще: параметризуем через замыкание — оставим как метод экземпляра
            return candidates[Random.Shared.Next(candidates.Count)];
        }

        // Перегрузка с учётом режима — вызывается из StartSpin, чтобы не плодить статику
        private StudentViewModel PickAdaptiveOrUniform(List<StudentViewModel> candidates, bool adaptive)
        {
            if (!adaptive)
                return candidates[Random.Shared.Next(candidates.Count)];

            double total = candidates.Sum(s => Math.Max(0.0001, s.Model.Weight));
            double r = Random.Shared.NextDouble() * total;
            double acc = 0;
            foreach (var s in candidates)
            {
                acc += Math.Max(0.0001, s.Model.Weight);
                if (r <= acc) return s;
            }
            return candidates[^1];
        }

        // ============ Завершение розыгрыша ============
        public void OnSpinCompleted()
        {
            if (_pendingSelection == null) return;

            SelectedStudentFullName = _pendingSelection.FullName;
            SelectedStudentGroup = _pendingSelection.GroupName;
            HasResult = true;
            SessionStatus = "Готово";
            StatusMessage = $"Выбран: {_pendingSelection.FullName}";

            RecentDraws.Insert(0, $"{DateTime.Now:HH:mm} — {_pendingSelection.FullName}");
            if (RecentDraws.Count > 15) RecentDraws.RemoveAt(RecentDraws.Count - 1);

            // Обновляем веса для адаптивного режима
            if (IsAdaptive)
            {
                foreach (var s in Students.Where(s => s.IsAvailable))
                {
                    if (s == _pendingSelection)
                        s.Model.Weight = Math.Max(0.1, s.Model.Weight * 0.5);
                    else
                        s.Model.Weight += 0.5;
                }
            }

            _pendingSelection = null;
            CanSpin = true;

            // Перестраиваем колесо ПОСЛЕ отображения результата (ТЗ §8.3)
            RebuildWheel();
            UpdateProbabilities();
        }

        // ============ Действия сессии ============
        private void MarkAllPresent()
        {
            foreach (var s in Students)
            {
                s.IsPresent = true;
                s.IsExcluded = false;
            }
            StatusMessage = "Все студенты отмечены присутствующими";
        }

        private void ResetSession()
        {
            _lastDrawn.Clear();
            _multipleResult.Clear();
            HasResult = false;
            SelectedStudentFullName = "";
            SelectedStudentGroup = "";
            SessionStatus = "Готово";
            StatusMessage = "Сессия сброшена";
            ResetAllWeights();
            RebuildWheel();
            UpdateProbabilities();
        }

        private void ResetAllWeights()
        {
            foreach (var s in Students) s.Model.Weight = 1.0;
        }

        // ============ INPC ============
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? n = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}
