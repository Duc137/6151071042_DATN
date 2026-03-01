using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Models;
using ParkingSystem.Services;
using ParkingSystem.Helpers;
using System.Collections.ObjectModel;

namespace ParkingSystem.ViewModels
{
    public class AddEditUserDialogViewModel : INotifyPropertyChanged
    {
        public UserModel User { get; set; }
        public string Password { get; set; } = "";
        public string ConfirmPassword { get; set; } = "";
        public bool IsEditMode { get; set; }
        public ObservableCollection<UserRoleModel> UserRoles { get; set; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public Action? CloseAction { get; set; }
        public bool? DialogResult { get; set; }

        public AddEditUserDialogViewModel(UserModel? user = null)
        {
            UserRoles = new ObservableCollection<UserRoleModel>(new UserRoleRepository().GetAllAsync().Result);
            if (user != null)
            {
                User = new UserModel
                {
                    Id = user.Id,
                    Username = user.Username,
                    DisplayName = user.DisplayName,
                    RoleId = user.RoleId,
                    IsActive = user.IsActive,
                    PasswordHash = user.PasswordHash
                };
                IsEditMode = true;
            }
            else
            {
                User = new UserModel { IsActive = true, RoleId = 2 };
                IsEditMode = false;
            }
            SaveCommand = new RelayCommand(async _ => await SaveAsync());
            CancelCommand = new RelayCommand(_ => Cancel());
        }

        private async System.Threading.Tasks.Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(User.Username) || string.IsNullOrWhiteSpace(User.DisplayName))
            {
                MessageBox.Show("Vui lòng nhập đủ Tên đăng nhập và Họ tên!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!IsEditMode)
            {
                if (string.IsNullOrWhiteSpace(Password) || string.IsNullOrWhiteSpace(ConfirmPassword))
                {
                    MessageBox.Show("Nhập mật khẩu và xác nhận!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (Password != ConfirmPassword)
                {
                    MessageBox.Show("Mật khẩu xác nhận không khớp!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                User.PasswordHash = HashHelper.Hash(Password);

                // Kiểm tra trùng username
                var existed = await new UserRepository().GetByUsernameAsync(User.Username);
                if (existed != null)
                {
                    MessageBox.Show("Tên đăng nhập đã tồn tại!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                await new UserRepository().InsertAsync(User);
            }
            else
            {
                // Không cho sửa username và password ở chế độ sửa, chỉ sửa display name, role, active
                await new UserRepository().UpdateAsync(User);
            }
            DialogResult = true;
            CloseAction?.Invoke();
        }

        private void Cancel()
        {
            DialogResult = false;
            CloseAction?.Invoke();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
