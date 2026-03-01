using System;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using ParkingSystem.Models;
using ParkingSystem.Services;
using System.Linq;
using System.Threading.Tasks;
using ParkingSystem.Helpers;
using System.Collections.ObjectModel;

namespace ParkingSystem.ViewModels
{
    public class AddEditVehicleDialogViewModel : INotifyPropertyChanged
    {
        public VehicleModel Vehicle { get; set; }
        public ObservableCollection<VehicleTypeModel> VehicleTypes { get; set; }

        public ICommand SaveCommand { get; }
        public ICommand CancelCommand { get; }
        public ICommand UploadFaceImageCommand { get; }

        public Action? CloseAction { get; set; }
        public bool? DialogResult { get; set; }

        private string? _faceImagePath;
        public string? FaceImagePath
        {
            get => _faceImagePath;
            set { _faceImagePath = value; OnPropertyChanged(nameof(FaceImagePath)); }
        }

        // Nếu xe có thẻ tháng thì không cho sửa biển số (truyền vào khi sửa)
        public bool IsLicensePlateReadonly { get; set; }

        public AddEditVehicleDialogViewModel(VehicleModel? vehicle = null, bool isLicensePlateReadonly = false)
        {
            Vehicle = vehicle != null ? Clone(vehicle) : new VehicleModel();
            VehicleTypes = new ObservableCollection<VehicleTypeModel>(new VehicleTypeRepository().GetAllAsync().Result);

            SaveCommand = new RelayCommand(async _ => await SaveAsync());
            CancelCommand = new RelayCommand(_ => Cancel());
            UploadFaceImageCommand = new RelayCommand(_ => UploadFaceImage());

            IsLicensePlateReadonly = isLicensePlateReadonly;

            // Nếu sửa, gán sẵn ảnh preview
            if (!string.IsNullOrWhiteSpace(Vehicle.RegisterPath) && File.Exists(Vehicle.RegisterPath))
                FaceImagePath = Vehicle.RegisterPath;
        }

        private async Task SaveAsync()
        {
            if (string.IsNullOrWhiteSpace(Vehicle.LicensePlate) || string.IsNullOrWhiteSpace(Vehicle.OwnerName) || string.IsNullOrWhiteSpace(Vehicle.IdentityNumber) || Vehicle.VehicleTypeId == 0)
            {
                MessageBox.Show("Nhập đầy đủ biển số, chủ xe, căn cước, loại xe!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Kiểm tra trùng biển số khi thêm mới
            if (Vehicle.Id == 0)
            {
                var repo = new VehicleRepository();
                var exists = await repo.GetByLicensePlateAsync(Vehicle.LicensePlate);
                if (exists != null)
                {
                    MessageBox.Show("Biển số xe đã tồn tại!", "Trùng biển số", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
            }
            if (string.IsNullOrWhiteSpace(FaceImagePath) || string.IsNullOrWhiteSpace(Vehicle.IdentityNumber))
            {
                MessageBox.Show("Thiếu ảnh hoặc mã căn cước (ID)!", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }


            // Lưu ảnh nếu có upload
            if (!string.IsNullOrWhiteSpace(FaceImagePath) && File.Exists(FaceImagePath))
            {
                string registerDir = @"D:\DATN\ParkingSystem\Assets\Registers\";
                string embeddingDir = @"D:\DATN\ParkingSystem\Assets\Embeddings\";
                Directory.CreateDirectory(registerDir);
                Directory.CreateDirectory(embeddingDir);

                string fileName = $"{Vehicle.IdentityNumber}.jpg";
                string destPath = Path.Combine(registerDir, fileName);

                File.Copy(FaceImagePath, destPath, true);
                Vehicle.RegisterPath = destPath;

                // Gọi API để tạo embedding
                try
                {
                    using (var client = new System.Net.Http.HttpClient())
                    using (var form = new System.Net.Http.MultipartFormDataContent())
                    {
                        var imgContent = new System.Net.Http.ByteArrayContent(File.ReadAllBytes(destPath));
                        imgContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/jpeg");
                        form.Add(imgContent, "image", fileName);
                        form.Add(new System.Net.Http.StringContent(Vehicle.IdentityNumber), "user_id");

                        var apiUrl = "http://localhost:5000/register_face";
                        var response = await client.PostAsync(apiUrl, form);
                        var content = await response.Content.ReadAsStringAsync();

                        if (!response.IsSuccessStatusCode)
                        {
                            MessageBox.Show($"Lỗi gửi ảnh tới API: {content}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }

                        Vehicle.EmbeddingPath = $@"D:\DATN\ParkingSystem\Assets\Embeddings\{Vehicle.IdentityNumber}.npy";
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi gọi API nhận diện khuôn mặt: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
            }

            if (Vehicle.Id > 0)
                await new VehicleRepository().UpdateAsync(Vehicle);
            else
                await new VehicleRepository().InsertAsync(Vehicle);

            DialogResult = true;
            CloseAction?.Invoke();
        }

        private void Cancel()
        {
            DialogResult = false;
            CloseAction?.Invoke();
        }

        private void UploadFaceImage()
        {
            var dlg = new OpenFileDialog { Filter = "Image Files (*.jpg;*.jpeg;*.png)|*.jpg;*.jpeg;*.png" };
            if (dlg.ShowDialog() == true)
            {
                FaceImagePath = dlg.FileName;
            }
        }

        private VehicleModel Clone(VehicleModel v)
        {
            return new VehicleModel
            {
                Id = v.Id,
                LicensePlate = v.LicensePlate,
                OwnerName = v.OwnerName,
                Address = v.Address,
                Phone = v.Phone,
                IdentityNumber = v.IdentityNumber,
                VehicleTypeId = v.VehicleTypeId,
                EmbeddingPath = v.EmbeddingPath,
                RegisterPath = v.RegisterPath,
                CreatedAt = v.CreatedAt
            };
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
