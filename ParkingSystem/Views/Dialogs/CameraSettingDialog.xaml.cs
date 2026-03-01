using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media.Imaging;

namespace ParkingSystem.Views.Dialogs
{
    public partial class CameraSettingDialog : System.Windows.Window
    {
        private VideoCapture? _previewCapture;
        private bool _previewing = false;

        public int EntryCameraIndex { get; private set; }
        public int ExitCameraIndex { get; private set; }

        public CameraSettingDialog(int entryCam, int exitCam)
        {
            InitializeComponent();

            // Load danh sách thiết bị camera (index 0, 1, 2,...)
            cbEntryCam.ItemsSource = GetAllCameraDevices();
            cbExitCam.ItemsSource = GetAllCameraDevices();

            cbEntryCam.SelectedIndex = entryCam;
            cbExitCam.SelectedIndex = exitCam;
        }

        private string[] GetAllCameraDevices()
        {
            // Cho demo, giả sử 0-7, bạn có thể quét thật nếu muốn
            return new[] { "0", "1", "2", "3", "4", "5", "6", "7" };
        }

        private void BtnTestEntryCam_Click(object sender, RoutedEventArgs e)
        {
            int idx = cbEntryCam.SelectedIndex;
            if (idx < 0) return;
            PreviewCamera(idx);
        }

        private void BtnTestExitCam_Click(object sender, RoutedEventArgs e)
        {
            int idx = cbExitCam.SelectedIndex;
            if (idx < 0) return;
            PreviewCamera(idx);
        }

        private async void PreviewCamera(int index)
        {
            _previewCapture?.Release();
            _previewCapture = new VideoCapture(index);
            _previewing = true;
            await Task.Run(() =>
            {
                using var mat = new Mat();
                if (_previewCapture.IsOpened())
                {
                    _previewCapture.Read(mat);
                    if (!mat.Empty())
                    {
                        var bitmap = mat.ToBitmapSource();
                        bitmap.Freeze();
                        Dispatcher.Invoke(() => imgPreview.Source = bitmap);
                    }
                }
            });
            _previewCapture.Release();
            _previewing = false;
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (cbEntryCam.SelectedIndex < 0 || cbExitCam.SelectedIndex < 0)
            {
                MessageBox.Show("Vui lòng chọn đủ vị trí camera!");
                return;
            }
            EntryCameraIndex = cbEntryCam.SelectedIndex;
            ExitCameraIndex = cbExitCam.SelectedIndex;
            DialogResult = true;
            SaveCameraConfig(EntryCameraIndex, ExitCameraIndex);
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        // Lưu config vào file .ini trong thư mục chương trình
        public static void SaveCameraConfig(int entryIdx, int exitIdx)
        {
            File.WriteAllText("camera_config.ini", $"{entryIdx},{exitIdx}");
        }

        // Đọc config từ file .ini
        public static (int entryIdx, int exitIdx) LoadCameraConfig()
        {
            try
            {
                if (File.Exists("camera_config.ini"))
                {
                    var arr = File.ReadAllText("camera_config.ini").Split(',');
                    return (int.Parse(arr[0]), int.Parse(arr[1]));
                }
            }
            catch { }
            return (0, 1);
        }
    }
}
