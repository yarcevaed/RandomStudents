using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using WpfApp8.ViewModels;
using WpfApp8.Converters;
using WpfApp8.Models;

namespace WpfApp8
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly MainWindowViewModel _vm;

        public MainWindow()
        {
            InitializeComponent();
            _vm = new MainWindowViewModel();
            DataContext = _vm;
            _vm.SpinRequested += OnSpinRequested;
        }
        private void AddStudent_ButtonClick(object sender, RoutedEventArgs e)
        {
            if (AddStudentLastNameTextBox.Text == null) { return; }
            string NewStudent = AddStudentLastNameTextBox.Text;

            new Student { FirstName = AddStudentFirstTextBox.Text, LastName = AddStudentLastNameTextBox.Text,
                MiddleName = AddStudentMiddleTextBox.Text};
            
        }

        private async void OnSpinRequested(double sectorCenterAngle, double sweepAngle, bool fastMode)
        {
            if (fastMode)
            {
                // Быстрый режим — без анимации (ТЗ §8.4)
                _vm.OnSpinCompleted();
                return;
            }

            // 1. Указатель колеса находится на 270° (верх)
            const double pointerAngle = 270.0;

            double currentAngle = WheelRotate.Angle;
            double currentMod = ((currentAngle % 360) + 360) % 360;

            double targetMod = ((pointerAngle - sectorCenterAngle) % 360 + 360) % 360;
            double delta = targetMod - currentMod;
            if (delta < 0) delta += 360;

            // Лёгкий разброс внутри сектора, чтобы результат не всегда был строго в центре
            double jitter = (Random.Shared.NextDouble() - 0.5) * sweepAngle * 0.7;
            delta += jitter;

            int turns = 6 + Random.Shared.Next(3);              // 6–8 оборотов
            double finalAngle = currentAngle + delta + 360.0 * turns;

            // 2. Анимация
            var animation = new DoubleAnimation
            {
                From = currentAngle,
                To = finalAngle,
                Duration = TimeSpan.FromSeconds(3.0 + Random.Shared.NextDouble() * 1.5),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            };

            var tcs = new TaskCompletionSource();
            animation.Completed += (_, _) => tcs.SetResult();

            WheelRotate.BeginAnimation(RotateTransform.AngleProperty, animation);
            await tcs.Task;

            // 3. Фиксируем угол (чтобы следующая анимация шла от корректного значения)
            WheelRotate.BeginAnimation(RotateTransform.AngleProperty, null);
            WheelRotate.Angle = finalAngle % 360;

            // 4. Сообщаем VM, что розыгрыш завершён — она покажет результат и перестроит колесо
            _vm.OnSpinCompleted();
        }
    }
}