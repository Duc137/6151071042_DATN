using Microsoft.Win32;
using ParkingSystem.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ParkingSystem.Views.Dialogs
{
    /// <summary>
    /// Interaction logic for UploadImageDialog.xaml
    /// </summary>
    public partial class UploadImageDialog : Window
    {
        private EntryExitViewModel _mainVM;

        public UploadImageDialog(EntryExitViewModel vm)
        {
            InitializeComponent();
            _mainVM = vm;
            // Bind sẵn nếu có ảnh trước đó
            ImgPlate.Source = _mainVM.EntryCameraFrame;
            ImgFace.Source = _mainVM.ExitCameraFrame;
        }

        private async void BtnUploadPlate_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "Image files (*.jpg;*.png;*.bmp)|*.jpg;*.png;*.bmp";
            if (dlg.ShowDialog() == true)
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(dlg.FileName);
                bitmap.EndInit();
                bitmap.Freeze();
                ImgPlate.Source = bitmap;

                // CHỜ camera dừng hẳn, rồi mới gán ảnh!
                await _mainVM.StopCameraAsync();
                _mainVM.DemoMode = true;
                _mainVM.EntryCameraFrame = bitmap;
                _mainVM.RaiseAllImagesChanged();
            }
        }
        private async void BtnUploadFace_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog();
            dlg.Filter = "Image files (*.jpg;*.png;*.bmp)|*.jpg;*.png;*.bmp";
            if (dlg.ShowDialog() == true)
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(dlg.FileName);
                bitmap.EndInit();
                bitmap.Freeze();
                ImgFace.Source = bitmap;

                // CHỜ camera dừng hẳn, rồi mới gán ảnh!
                await _mainVM.StopCameraAsync();
                _mainVM.DemoMode = true;
                _mainVM.ExitCameraFrame = bitmap;
                _mainVM.RaiseAllImagesChanged();
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            _mainVM.RaiseAllImagesChanged();
            this.Close();
        }

        private void BtnResetCam_Click(object sender, RoutedEventArgs e)
        {
            _mainVM.DemoMode = false;
            ImgPlate.Source = null;
            ImgFace.Source = null;
            _mainVM.RestartCamera();
            _mainVM.RaiseAllImagesChanged();
        }

    }
}
