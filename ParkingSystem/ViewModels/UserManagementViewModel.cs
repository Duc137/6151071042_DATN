using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using ParkingSystem.Models;
using ParkingSystem.Services;
using ParkingSystem.Helpers;

namespace ParkingSystem.ViewModels
{
    public class UserManagementViewModel : INotifyPropertyChanged
    {
        private readonly UserRepository _repo = new UserRepository();
        public ObservableCollection<UserModel> Users { get; set; } = new ObservableCollection<UserModel>();

        private UserModel? _selectedUser;
        public UserModel? SelectedUser
        {
            get => _selectedUser;
            set { _selectedUser = value; OnPropertyChanged(nameof(SelectedUser)); }
        }

        public string SearchText { get; set; } = "";
        public ICommand SearchCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand EditCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand LockUnlockCommand { get; }
        public ICommand ResetPasswordCommand { get; }
        public ICommand ChangePasswordCommand { get; }
        public ObservableCollection<UserRoleModel> UserRoles { get; set; } = new ObservableCollection<UserRoleModel>();

        public UserManagementViewModel()
        {
            SearchCommand = new RelayCommand(async _ => await SearchAsync());
            AddCommand = new RelayCommand(_ => ShowAddDialog());
            EditCommand = new RelayCommand(_ => ShowEditDialog(), _ => SelectedUser != null);
            DeleteCommand = new RelayCommand(async _ => await DeleteAsync(), _ => SelectedUser != null);
            LockUnlockCommand = new RelayCommand(async _ => await LockUnlockAsync(), _ => SelectedUser != null);
            ResetPasswordCommand = new RelayCommand(async _ => await ResetPasswordAsync(), _ => SelectedUser != null);
            ChangePasswordCommand = new RelayCommand(_ => ShowChangePasswordDialog(), _ => SelectedUser != null);

            _ = LoadRoles();
            _ = LoadAllAsync();
        }
        private async Task LoadRoles()
        {
            var roles = await new UserRoleRepository().GetAllAsync();
            UserRoles.Clear();
            foreach (var r in roles) UserRoles.Add(r);
        }
        public async Task LoadAllAsync()
        {
            Users.Clear();
            var all = await _repo.GetAllAsync();
            foreach (var u in all) Users.Add(u);
        }

        public async Task SearchAsync()
        {
            Users.Clear();
            var all = await _repo.GetAllAsync();
            foreach (var u in all.Where(x =>
                string.IsNullOrWhiteSpace(SearchText) ||
                x.Username.Contains(SearchText, StringComparison.OrdinalIgnoreCase) ||
                x.DisplayName.Contains(SearchText, StringComparison.OrdinalIgnoreCase)))
            {
                Users.Add(u);
            }
        }

        private void ShowAddDialog()
        {
            var dlg = new ParkingSystem.Views.Dialogs.AddEditUserDialog(null);
            if (dlg.ShowDialog() == true)
            {
                _ = LoadAllAsync();
            }
        }

        private void ShowEditDialog()
        {
            if (SelectedUser == null) return;
            var dlg = new ParkingSystem.Views.Dialogs.AddEditUserDialog(SelectedUser);
            if (dlg.ShowDialog() == true)
            {
                _ = LoadAllAsync();
            }
        }

        private async Task DeleteAsync()
        {
            if (SelectedUser == null) return;

            if (SelectedUser.Username == CurrentUser.Username)
            {
                MessageBox.Show("Không thể xoá tài khoản đang đăng nhập.", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Nếu là admin cuối cùng thì không cho xóa!
            var admins = Users.Where(u => u.RoleId == 1 && u.IsActive).Count();
            if (SelectedUser.RoleId == 1 && admins <= 1)
            {
                MessageBox.Show("Không thể xoá tài khoản Admin cuối cùng!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var confirm = MessageBox.Show($"Bạn chắc chắn muốn xoá tài khoản {SelectedUser.Username}?", "Xác nhận xoá", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (confirm == MessageBoxResult.Yes)
            {
                await _repo.DeleteAsync(SelectedUser.Id);
                await LoadAllAsync();
            }
        }

        private async Task LockUnlockAsync()
        {
            if (SelectedUser == null) return;
            if (SelectedUser.Username == CurrentUser.Username)
            {
                MessageBox.Show("Không thể khoá/mở tài khoản đang đăng nhập.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            SelectedUser.IsActive = !SelectedUser.IsActive;
            await _repo.UpdateAsync(SelectedUser);
            await LoadAllAsync();
        }

        private async Task ResetPasswordAsync()
        {
            if (SelectedUser == null) return;
            var pwd = Microsoft.VisualBasic.Interaction.InputBox($"Nhập mật khẩu mới cho user {SelectedUser.Username}:", "Đặt lại mật khẩu", "");
            if (!string.IsNullOrWhiteSpace(pwd))
            {
                SelectedUser.PasswordHash = HashHelper.Hash(pwd);
                await _repo.UpdateAsync(SelectedUser);
                MessageBox.Show("Đã đặt lại mật khẩu thành công!", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void ShowChangePasswordDialog()
        {
            if (SelectedUser == null) return;
            var dlg = new ParkingSystem.Views.Dialogs.ChangePasswordDialog(SelectedUser);
            dlg.ShowDialog();
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
