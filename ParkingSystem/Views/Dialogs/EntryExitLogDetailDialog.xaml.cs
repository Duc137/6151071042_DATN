using System.Windows;
using System.Windows.Media.Imaging;
using ParkingSystem.Models;
using System.IO;

namespace ParkingSystem.Views.Dialogs
{
    public partial class EntryExitLogDetailDialog : Window
    {
        public EntryExitLogDetailDialog(EntryExitLogModel log)
        {
            InitializeComponent();
            DataContext = new EntryExitLogDetailViewModel(log);
        }
    }

    public class EntryExitLogDetailViewModel
    {
        public EntryExitLogModel Log { get; }
        public string LogInfo => $"Mã thẻ: {Log.CardId} | Biển số vào: {Log.EntryPlate} | Biển số ra: {Log.ExitPlate}";
        public string TimeInfo => $"Vào: {Log.EntryTime}    Ra: {Log.ExitTime}";
        public string FeeInfo => $"Phí: {Log.FeeCharged:#,##0} VND";

        public BitmapImage? EntryFaceImage => LoadImage("entryface.jpg");
        public BitmapImage? EntryPlateImage => LoadImage("entryplate.jpg");
        public BitmapImage? ExitFaceImage => LoadImage("exitface.jpg");
        public BitmapImage? ExitPlateImage => LoadImage("exitplate.jpg");

        string SnapshotFolder => Path.Combine(@"D:\DATN\ParkingSystem\Assets\Snapshots\", Log.Id.ToString());

        private BitmapImage? LoadImage(string file)
        {
            var path = Path.Combine(SnapshotFolder, file);
            if (File.Exists(path))
                return new BitmapImage(new System.Uri(path));
            return null;
        }

        public EntryExitLogDetailViewModel(EntryExitLogModel log)
        {
            Log = log;
        }
    }
}
