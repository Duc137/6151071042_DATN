using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using ParkingSystem.Helpers;
using ParkingSystem.Models;
using ParkingSystem.Services;
using System.Text.Json.Nodes;
using ParkingSystem.Views.Dialogs;
using System.Windows;

namespace ParkingSystem.ViewModels
{
    public class TransactionItem : INotifyPropertyChanged
    {
        public string LicensePlate { get; set; }
        public string EntryTime { get; set; }
        public string ExitTime { get; set; }
        public int FeeCharged { get; set; }
        public string StatusText { get; set; }
        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class EntryExitViewModel : INotifyPropertyChanged
    {
        // ==============================
        // DEMO MODE
        // ==============================
        private bool _demoMode = false;
        public bool DemoMode
        {
            get => _demoMode;
            set
            {
                if (_demoMode != value)
                {
                    _demoMode = value;
                    OnPropertyChanged(nameof(DemoMode));
                    if (_demoMode)
                    {
                        _running = false; // Ngắt camera
                    }
                    else
                    {
                        StartCamera();
                    }
                }
            }
        }

        // ==============================
        // SNAPSHOT IMAGES (UI)
        // ==============================
        public BitmapSource EntrySnapshot
        {
            get => _entrySnapshot;
            set { _entrySnapshot = value; OnPropertyChanged(nameof(EntrySnapshot)); }
        }

        public BitmapSource ExitSnapshot
        {
            get => _exitSnapshot;
            set { _exitSnapshot = value; OnPropertyChanged(nameof(ExitSnapshot)); }
        }

        // Ảnh VÀO dùng để đối chiếu bên khu vực LỐI RA (có thể trống)
        public BitmapSource ExitEntrySnapshot
        {
            get => _exitEntrySnapshot;
            set { _exitEntrySnapshot = value; OnPropertyChanged(nameof(ExitEntrySnapshot)); }
        }

        // (Giữ lại các snapshot khuôn mặt để không phá logic hiện tại của thẻ tháng)
        public BitmapSource EntryFaceSnapshot
        {
            get => _entryFaceSnapshot;
            set { _entryFaceSnapshot = value; OnPropertyChanged(nameof(EntryFaceSnapshot)); }
        }
        public BitmapSource ExitFaceSnapshot
        {
            get => _exitFaceSnapshot;
            set { _exitFaceSnapshot = value; OnPropertyChanged(nameof(ExitFaceSnapshot)); }
        }

        private BitmapSource _entrySnapshot, _exitSnapshot, _exitEntrySnapshot;
        private BitmapSource _entryFaceSnapshot, _exitFaceSnapshot;

        // ==============================
        // HEADER STATS
        // ==============================
        private int _totalEntryCountToday, _totalExitCountToday, _vehiclesInParking, _revenueToday;
        public int TotalEntryCountToday { get => _totalEntryCountToday; set { _totalEntryCountToday = value; OnPropertyChanged(nameof(TotalEntryCountToday)); } }
        public int TotalExitCountToday { get => _totalExitCountToday; set { _totalExitCountToday = value; OnPropertyChanged(nameof(TotalExitCountToday)); } }
        public int VehiclesInParking { get => _vehiclesInParking; set { _vehiclesInParking = value; OnPropertyChanged(nameof(VehiclesInParking)); } }
        public int RevenueToday { get => _revenueToday; set { _revenueToday = value; OnPropertyChanged(nameof(RevenueToday)); } }

        private string _statusMessage;
        public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(nameof(StatusMessage)); } }

        // ==============================
        // CAMERA LIVE
        // ==============================
        public ObservableCollection<string> CameraDevices { get; set; }
        private string _selectedEntryCamera, _selectedExitCamera;
        public string SelectedEntryCamera { get => _selectedEntryCamera; set { _selectedEntryCamera = value; OnPropertyChanged(nameof(SelectedEntryCamera)); RestartCamera(); } }
        public string SelectedExitCamera { get => _selectedExitCamera; set { _selectedExitCamera = value; OnPropertyChanged(nameof(SelectedExitCamera)); RestartCamera(); } }

        private BitmapSource _entryCameraFrame;
        public BitmapSource EntryCameraFrame { get => _entryCameraFrame; set { _entryCameraFrame = value; OnPropertyChanged(nameof(EntryCameraFrame)); } }

        private BitmapSource _exitCameraFrame;
        public BitmapSource ExitCameraFrame { get => _exitCameraFrame; set { _exitCameraFrame = value; OnPropertyChanged(nameof(ExitCameraFrame)); } }

        // ==============================
        // TRANSACTION DATA
        // ==============================
        public ObservableCollection<TransactionItem> RecentTransactions { get; set; } = new ObservableCollection<TransactionItem>();
        private string _searchText = "";
        public string SearchText { get => _searchText; set { _searchText = value; OnPropertyChanged(nameof(SearchText)); } }

        // ==============================
        // THÔNG TIN XE/THẺ (UI)
        // ==============================
        private string _ownerName, _ownerStatus, _monthlyLicensePlate, _entryTimeDisplay, _exitTimeDisplay, _entryPlateDisplay, _exitPlateDisplay, _feeDisplay, _faceCompareResult;
        public string OwnerName { get => _ownerName; set { _ownerName = value; OnPropertyChanged(nameof(OwnerName)); } }
        public string OwnerStatus { get => _ownerStatus; set { _ownerStatus = value; OnPropertyChanged(nameof(OwnerStatus)); } }
        public string MonthlyLicensePlate { get => _monthlyLicensePlate; set { _monthlyLicensePlate = value; OnPropertyChanged(nameof(MonthlyLicensePlate)); } }
        public string EntryTimeDisplay { get => _entryTimeDisplay; set { _entryTimeDisplay = value; OnPropertyChanged(nameof(EntryTimeDisplay)); } }
        public string ExitTimeDisplay { get => _exitTimeDisplay; set { _exitTimeDisplay = value; OnPropertyChanged(nameof(ExitTimeDisplay)); } }
        public string EntryPlateDisplay { get => _entryPlateDisplay; set { _entryPlateDisplay = value; OnPropertyChanged(nameof(EntryPlateDisplay)); } }
        public string ExitPlateDisplay { get => _exitPlateDisplay; set { _exitPlateDisplay = value; OnPropertyChanged(nameof(ExitPlateDisplay)); } }
        public string FeeDisplay { get => _feeDisplay; set { _feeDisplay = value; OnPropertyChanged(nameof(FeeDisplay)); } }
        public string FaceCompareResult { get => _faceCompareResult; set { _faceCompareResult = value; OnPropertyChanged(nameof(FaceCompareResult)); } }
        public Brush FaceCompareBrush { get => _faceCompareBrush; set { _faceCompareBrush = value; OnPropertyChanged(nameof(FaceCompareBrush)); } }
        private Brush _faceCompareBrush = Brushes.Gray;

        private readonly ParkingFeeRepository _feeRepo = new ParkingFeeRepository();

        // ==============================
        // ẢNH: đăng ký, snapshot, crop
        // ==============================
        public BitmapSource RegisteredFaceImage { get => _registeredFaceImage; set { _registeredFaceImage = value; OnPropertyChanged(nameof(RegisteredFaceImage)); } }
        public BitmapSource SnapshotFaceImage { get => _snapshotFaceImage; set { _snapshotFaceImage = value; OnPropertyChanged(nameof(SnapshotFaceImage)); } }
        public BitmapSource EntryPlateCropImage { get => _entryPlateCropImage; set { _entryPlateCropImage = value; OnPropertyChanged(nameof(EntryPlateCropImage)); } }
        public BitmapSource ExitPlateCropImage { get => _exitPlateCropImage; set { _exitPlateCropImage = value; OnPropertyChanged(nameof(ExitPlateCropImage)); } }
        private BitmapSource _registeredFaceImage, _snapshotFaceImage, _entryPlateCropImage, _exitPlateCropImage;

        public BitmapSource PlateCropImage
        {
            get { return ExitPlateCropImage ?? EntryPlateCropImage; }
        }

        // ==============================
        // COMMAND
        // ==============================
        public ICommand FilterCommand { get; }
        public ICommand OpenCameraSettingDialogCommand { get; }
        public ICommand OpenOtherFunctionDialogCommand { get; }
        public ICommand ManualScanCardCommand { get; }
        public ICommand LostDailyCardCommand { get; }

        // ==============================
        // REPOS
        // ==============================
        private readonly RFIDCardRepository _cardRepo = new RFIDCardRepository();
        private readonly VehicleRepository _vehicleRepo = new VehicleRepository();
        private readonly EntryExitLogRepository _logRepo = new EntryExitLogRepository();

        // ==============================
        // STATE
        // ==============================
        private VehicleModel _currentVehicle;
        private RFIDCardModel _currentCard;
        private EntryExitLogModel _currentLog;
        private bool _lastFaceMatch;

        // ==============================
        // CAMERA CAPTURE
        // ==============================
        private VideoCapture _entryCapture, _exitCapture;
        private bool _running = false;

        // đổi màu plate khi vào/ra
        private Brush _entryPlateColor = Brushes.Gray;
        private Brush _exitPlateColor = Brushes.Gray;
        public Brush EntryPlateColor { get => _entryPlateColor; set { _entryPlateColor = value; OnPropertyChanged(nameof(EntryPlateColor)); } }
        public Brush ExitPlateColor { get => _exitPlateColor; set { _exitPlateColor = value; OnPropertyChanged(nameof(ExitPlateColor)); } }

        private void UpdatePlateColors(string cardType)
        {
            if (cardType == "Daily")
            {
                if (EntryPlateDisplay == ExitPlateDisplay && !string.IsNullOrWhiteSpace(EntryPlateDisplay))
                {
                    EntryPlateColor = ExitPlateColor = Brushes.Green;
                }
                else if (!string.IsNullOrWhiteSpace(EntryPlateDisplay) && !string.IsNullOrWhiteSpace(ExitPlateDisplay))
                {
                    EntryPlateColor = ExitPlateColor = Brushes.Red;
                }
                else
                {
                    EntryPlateColor = ExitPlateColor = Brushes.Gray;
                }
            }
            else if (cardType == "Monthly")
            {
                EntryPlateColor = (EntryPlateDisplay == MonthlyLicensePlate && !string.IsNullOrWhiteSpace(EntryPlateDisplay)) ? Brushes.Green : Brushes.Red;
                ExitPlateColor = (ExitPlateDisplay == MonthlyLicensePlate && !string.IsNullOrWhiteSpace(ExitPlateDisplay)) ? Brushes.Green : Brushes.Red;
            }
        }

        public EntryExitViewModel()
        {
            var (entryIdx, exitIdx) = CameraSettingDialog.LoadCameraConfig();

            CameraDevices = new ObservableCollection<string>(GetAllCameraDevices());

            SelectedEntryCamera = CameraDevices.ElementAtOrDefault(entryIdx) ?? "0";
            SelectedExitCamera = CameraDevices.ElementAtOrDefault(exitIdx) ?? (CameraDevices.ElementAtOrDefault(1) ?? "0");

            StartCamera();

            FilterCommand = new RelayCommand(_ => FilterTransaction());
            ManualScanCardCommand = new RelayCommand(async _ => await ManualScanCard());

            OpenCameraSettingDialogCommand = new RelayCommand(_ =>
            {
                int entryCamIdx = CameraDevices.IndexOf(SelectedEntryCamera);
                int exitCamIdx = CameraDevices.IndexOf(SelectedExitCamera);

                var dlg = new CameraSettingDialog(entryCamIdx, exitCamIdx);
                if (dlg.ShowDialog() == true)
                {
                    SelectedEntryCamera = CameraDevices.ElementAtOrDefault(dlg.EntryCameraIndex) ?? "0";
                    SelectedExitCamera = CameraDevices.ElementAtOrDefault(dlg.ExitCameraIndex) ?? "1";
                    RestartCamera();
                }
            });

            LostDailyCardCommand = new RelayCommand(async _ => await HandleLostDailyCard());
            OpenOtherFunctionDialogCommand = new RelayCommand(_ => MessageBox.Show("Mở các chức năng khác!"));

            _ = RefreshStatistics();
            _ = LoadRecentTransactions();
        }

        // ==============================
        // CAMERA
        // ==============================
        private string[] GetAllCameraDevices()
        {
            // Giữ như code gốc của bạn
            return new[] { "0", "1" };
        }

        private void StartCamera()
        {
            _running = true;

            if (int.TryParse(SelectedEntryCamera, out int entryIndex))
            {
                _entryCapture?.Release();
                _entryCapture = new VideoCapture(entryIndex);
                Task.Run(() => CameraLoop(_entryCapture, f => EntryCameraFrame = f));
            }

            if (int.TryParse(SelectedExitCamera, out int exitIndex))
            {
                _exitCapture?.Release();
                _exitCapture = new VideoCapture(exitIndex);
                Task.Run(() => CameraLoop(_exitCapture, f => ExitCameraFrame = f));
            }
        }

        public void RestartCamera()
        {
            _running = false;
            StartCamera();
        }

        private void CameraLoop(VideoCapture capture, Action<BitmapSource> setFrame)
        {
            using var mat = new Mat();
            while (_running && capture.IsOpened())
            {
                if (DemoMode)
                {
                    System.Threading.Thread.Sleep(200);
                    continue;
                }

                capture.Read(mat);
                if (!mat.Empty())
                {
                    var frame = mat.ToBitmapSource();
                    frame.Freeze();
                    App.Current.Dispatcher.Invoke(() => setFrame(frame));
                }
                System.Threading.Thread.Sleep(33);
            }
        }

        // ==============================
        // Helper: log mismatch daily
        // ==============================
        private async Task LogDailyMismatchAsync(string action, RFIDCardModel card, EntryExitLogModel log, DateTime now,
            string entryPlateNorm, string exitPlateNorm, string entrySnapPath, string exitSnapPath)
        {
            await SystemLogger.LogAsync(
                action,
                $"Xe vãng lai | CardId={card.Id} | " +
                $"EntryTime={log.EntryTime} | AttemptExit={now:yyyy-MM-dd HH:mm:ss} | " +
                $"EntryPlate={entryPlateNorm} | ExitPlate={exitPlateNorm} | " +
                $"EntrySnapshot={entrySnapPath} | ExitSnapshot={exitSnapPath}"
            );
        }

        // ==============================
        // MAIN: Scan RFID
        // ==============================
        public async Task ScanCardAsync(string cardCode)
        {
            try
            {
                ResetAllDisplay();
                StatusMessage = "";

                var card = await _cardRepo.GetByCardCodeAsync(cardCode);
                if (card == null) { StatusMessage = "Thẻ không tồn tại!"; return; }
                _currentCard = card;

                // ===== DAILY =====
                if (card.CardType == "Daily")
                {
                    var allLogs = await _logRepo.GetAllAsync();
                    var lastLog = allLogs
                        .Where(l => l.CardId == card.Id && string.IsNullOrEmpty(l.ExitTime))
                        .OrderByDescending(l => l.EntryTime)
                        .FirstOrDefault();

                    bool isEntry = lastLog == null;

                    if (isEntry)
                        await HandleDailyEntry(card);
                    else
                        await HandleDailyExit(card, lastLog);

                    await RefreshStatistics();
                    await LoadRecentTransactions();
                    return;
                }

                // ===== MONTHLY =====
                if (card.AssignedToVehicleId == null)
                {
                    StatusMessage = "Thẻ chưa gán xe!";
                    return;
                }

                var vehicle = await _vehicleRepo.GetByIdAsync(card.AssignedToVehicleId.Value);
                if (vehicle == null) { StatusMessage = "Không tìm thấy xe!"; return; }

                _currentVehicle = vehicle;
                OwnerName = vehicle.OwnerName;

                MonthlyLicensePlate = vehicle.LicensePlate;
                OwnerStatus = (card.IsExpired) ? "Thẻ hết hạn" : "";
                if (!card.IsActive) OwnerStatus = "Thẻ bị khóa";

                var allLogs2 = await _logRepo.GetAllAsync();
                var lastLog2 = allLogs2
                    .Where(l => l.CardId == card.Id && l.VehicleId == vehicle.Id)
                    .OrderByDescending(l => l.EntryTime)
                    .FirstOrDefault();

                bool isEntry2 = lastLog2 == null || !string.IsNullOrWhiteSpace(lastLog2.ExitTime);

                if (!string.IsNullOrEmpty(vehicle.RegisterPath) && File.Exists(vehicle.RegisterPath))
                    RegisteredFaceImage = new BitmapImage(new Uri(vehicle.RegisterPath));

                if (isEntry2)
                    await HandleEntry(card, vehicle);
                else
                    await HandleExit(card, vehicle, lastLog2);

                await RefreshStatistics();
                await LoadRecentTransactions();
            }
            catch (Exception ex)
            {
                StatusMessage = "Lỗi xử lý: " + ex.Message;
            }
        }

        // ==============================
        // DAILY ENTRY
        // ==============================
        private async Task HandleDailyEntry(RFIDCardModel card)
        {
            var now = DateTime.Now;

            if (EntryCameraFrame == null)
            {
                StatusMessage = "Chưa có hình từ camera LỐI VÀO!";
                return;
            }

            var entryDir = $@"D:\DATN\ParkingSystem\Assets\Snapshots\EntryExit_{now:yyyyMMdd_HHmmss}";
            Directory.CreateDirectory(entryDir);

            var plateSnapshot = EntryCameraFrame;
            var plateImgPath = Path.Combine(entryDir, "EntryPlate.jpg");
            SaveBitmapSourceToFile(plateSnapshot, plateImgPath);

            EntrySnapshot = plateSnapshot;
            ExitSnapshot = null;
            ExitEntrySnapshot = null;

            string entryPlate = "";
            int[] entryPlateBox = null;
            (entryPlate, entryPlateBox) = await CallPlateAPIWithBBox(plateSnapshot);
            EntryPlateDisplay = NormalizePlate(entryPlate);

            if (entryPlateBox != null)
            {
                EntryPlateCropImage = CropBitmap(plateSnapshot, entryPlateBox);
                OnPropertyChanged(nameof(PlateCropImage));
            }

            var log = new EntryExitLogModel
            {
                CardId = card.Id,
                VehicleId = null,
                EntryTime = now.ToString("yyyy-MM-dd HH:mm:ss"),
                FeeCharged = 0,
                HandledByUserId = CurrentUser.UserId,
                CameraSnapshotPath = plateImgPath,
                IsOvernight = false,
                EntryPlate = EntryPlateDisplay
            };
            await _logRepo.InsertAsync(log);

            EntryTimeDisplay = now.ToString("dd/MM/yyyy HH:mm:ss");
            FeeDisplay = "0";
            StatusMessage = "Xe vãng lai VÀO! Biển số: " + EntryPlateDisplay;
        }

        // ==============================
        // DAILY EXIT (with confirm if mismatch)
        // ==============================
        private async Task HandleDailyExit(RFIDCardModel card, EntryExitLogModel log)
        {
            var now = DateTime.Now;

            if (ExitCameraFrame == null)
            {
                StatusMessage = "Chưa có hình từ camera LỐI RA!";
                return;
            }

            var exitDir = Path.GetDirectoryName(log.CameraSnapshotPath) ?? $@"D:\DATN\ParkingSystem\Assets\Snapshots\EntryExit_{now:yyyyMMdd_HHmmss}";
            Directory.CreateDirectory(exitDir);

            // 1) Snapshot lúc RA
            var plateSnapshot = ExitCameraFrame;
            var plateImgPath = Path.Combine(exitDir, "ExitPlate.jpg");
            SaveBitmapSourceToFile(plateSnapshot, plateImgPath);

            // 2) Load ảnh lúc VÀO (OnLoad + Freeze)
            BitmapSource entrySnapshot = null;
            if (!string.IsNullOrEmpty(log.CameraSnapshotPath) && File.Exists(log.CameraSnapshotPath))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(log.CameraSnapshotPath);
                bitmap.EndInit();
                bitmap.Freeze();
                entrySnapshot = bitmap;
            }

            // UI: cột lối vào + cột đối chiếu bên lối ra
            EntrySnapshot = entrySnapshot;
            ExitEntrySnapshot = entrySnapshot; // NEW: đối chiếu
            ExitSnapshot = plateSnapshot;

            // 3) OCR biển số RA
            string exitPlate = "";
            int[] exitPlateBox = null;
            (exitPlate, exitPlateBox) = await CallPlateAPIWithBBox(plateSnapshot);
            ExitPlateDisplay = NormalizePlate(exitPlate);

            if (exitPlateBox != null)
            {
                ExitPlateCropImage = CropBitmap(plateSnapshot, exitPlateBox);
                OnPropertyChanged(nameof(PlateCropImage));
            }

            // 4) Biển số VÀO từ DB (so sánh)
            EntryPlateDisplay = log.EntryPlate ?? "";

            string entryNorm = NormalizePlate(EntryPlateDisplay);
            string exitNorm = NormalizePlate(ExitPlateDisplay);

            // 5) Nếu mismatch => confirm
            if (!string.IsNullOrWhiteSpace(entryNorm) &&
                !string.IsNullOrWhiteSpace(exitNorm) &&
                entryNorm != exitNorm)
            {
                string confirmMsg =
                    "Khác biển số, yêu cầu xác nhận quản lý/nhân viên.\n\n" +
                    $"Biển số vào: {entryNorm}\n" +
                    $"Biển số ra: {exitNorm}\n" +
                    $"Thời gian vào: {log.EntryTime}\n" +
                    $"Thời gian ra (dự kiến): {now:yyyy-MM-dd HH:mm:ss}\n\n" +
                    "Bạn có xác nhận cho xe ra không?";

                var result = MessageBox.Show(
                    confirmMsg,
                    "Xác nhận Khác biển số",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning
                );

                if (result != MessageBoxResult.Yes)
                {
                    StatusMessage = "Đã CHẶN xe ra do Khác biển số.";
                    UpdatePlateColors("Daily");

                    await LogDailyMismatchAsync(
                        "Khác biển số - CHẶN RA",
                        card, log, now,
                        entryNorm, exitNorm,
                        log.CameraSnapshotPath,
                        plateImgPath
                    );
                    return;
                }

                await LogDailyMismatchAsync(
                    "Khác biển số - XÁC NHẬN CHO RA",
                    card, log, now,
                    entryNorm, exitNorm,
                    log.CameraSnapshotPath,
                    plateImgPath
                );
            }

            // 6) Tính phí
            var feeModel = await _feeRepo.GetLatestByVehicleTypeIdAsync(1);
            int dailyFee = feeModel?.DailyFee ?? 0;
            int overnightFee = feeModel?.OvernightFee ?? 0;

            int fee = dailyFee;

            if (DateTime.TryParse(log.EntryTime, out var entryTime))
            {
                int overnightNights = (now.Date - entryTime.Date).Days;
                if (overnightNights > 0)
                    fee += overnightNights * overnightFee;
            }

            // 7) Update DB
            log.ExitTime = now.ToString("yyyy-MM-dd HH:mm:ss");
            log.FeeCharged = fee;
            log.ExitPlate = ExitPlateDisplay;
            await _logRepo.UpdateAsync(log);

            // 8) Binding UI
            EntryTimeDisplay = log.EntryTime != null ? DateTime.Parse(log.EntryTime).ToString("dd/MM/yyyy HH:mm:ss") : "";
            EntryPlateDisplay = log.EntryPlate ?? "";
            ExitTimeDisplay = now.ToString("dd/MM/yyyy HH:mm:ss");
            FeeDisplay = fee.ToString("N0") + " VNĐ";
            StatusMessage = "Xe vãng lai RA! Biển số: " + ExitPlateDisplay;

            UpdatePlateColors("Daily");
        }

        private void ResetAllDisplay()
        {
            OwnerName = OwnerStatus = MonthlyLicensePlate =
            EntryTimeDisplay = ExitTimeDisplay =
            EntryPlateDisplay = ExitPlateDisplay =
            FeeDisplay = FaceCompareResult = "";

            EntrySnapshot = null;
            ExitSnapshot = null;
            ExitEntrySnapshot = null;

            // giữ nguyên phần face để tránh phá logic monthly
            RegisteredFaceImage = null;
            SnapshotFaceImage = null;
            EntryPlateCropImage = null;
            ExitPlateCropImage = null;

            FaceCompareBrush = Brushes.Gray;

            // đảm bảo PlateCropImage refresh
            OnPropertyChanged(nameof(PlateCropImage));
        }

        // ==============================
        // MONTHLY ENTRY
        // ==============================
        private async Task HandleEntry(RFIDCardModel card, VehicleModel vehicle)
        {
            var now = DateTime.Now;

            if (EntryCameraFrame == null)
            {
                StatusMessage = "Chưa có hình từ camera LỐI VÀO!";
                return;
            }
            if (ExitCameraFrame == null)
            {
                // code gốc của bạn dùng ExitCameraFrame làm ảnh faceSnapshot
                // nên nếu thiếu, báo rõ để tránh crash.
                StatusMessage = "Chưa có hình từ camera LỐI RA (ảnh khuôn mặt)!";
                return;
            }

            var entryDir = $@"D:\DATN\ParkingSystem\Assets\Snapshots\EntryExit_{now:yyyyMMdd_HHmmss}";
            Directory.CreateDirectory(entryDir);

            var plateSnapshot = EntryCameraFrame;
            var faceSnapshot = ExitCameraFrame;

            EntrySnapshot = plateSnapshot;
            ExitSnapshot = null;
            ExitEntrySnapshot = null;

            EntryFaceSnapshot = faceSnapshot;
            ExitFaceSnapshot = null;

            var plateImgPath = Path.Combine(entryDir, "EntryPlate.jpg");
            var faceImgPath = Path.Combine(entryDir, "EntryFace.jpg");
            SaveBitmapSourceToFile(plateSnapshot, plateImgPath);
            SaveBitmapSourceToFile(faceSnapshot, faceImgPath);

            string entryPlate = "";
            int[] entryPlateBox = null;
            bool faceOK = true;
            int[] faceBox = null;

            Task<(string, int[])> plateTask = CallPlateAPIWithBBox(plateSnapshot);
            Task<(bool, int[])> faceTask = Task.FromResult((true, (int[])null));
            if (card.CardType == "Monthly" && !string.IsNullOrEmpty(vehicle.IdentityNumber))
            {
                faceTask = CallFaceAPIWithBBox(faceSnapshot, vehicle.IdentityNumber);
            }

            await Task.WhenAll(plateTask, faceTask);

            (entryPlate, entryPlateBox) = plateTask.Result;
            (faceOK, faceBox) = faceTask.Result;

            EntryPlateDisplay = NormalizePlate(entryPlate);

            if (entryPlateBox != null)
            {
                EntryPlateCropImage = CropBitmap(plateSnapshot, entryPlateBox);
                OnPropertyChanged(nameof(PlateCropImage));
            }
            if (faceBox != null)
                SnapshotFaceImage = CropBitmap(faceSnapshot, faceBox);

            if (card.CardType == "Monthly" && !string.IsNullOrEmpty(vehicle.IdentityNumber))
            {
                FaceCompareResult = faceOK ? "Khớp khuôn mặt" : "Không khớp!";
                FaceCompareBrush = faceOK ? Brushes.Green : Brushes.Red;
            }
            else
            {
                FaceCompareResult = "Không yêu cầu";
                FaceCompareBrush = Brushes.Gray;
            }

            var log = new EntryExitLogModel
            {
                CardId = card.Id,
                VehicleId = vehicle.Id,
                EntryTime = now.ToString("yyyy-MM-dd HH:mm:ss"),
                FeeCharged = 0,
                HandledByUserId = CurrentUser.UserId,
                CameraSnapshotPath = plateImgPath,
                IsOvernight = false,
                EntryPlate = EntryPlateDisplay
            };
            await _logRepo.InsertAsync(log);

            EntryTimeDisplay = now.ToString("dd/MM/yyyy HH:mm:ss");
            FeeDisplay = "0";
            StatusMessage = faceOK ? "Đã ghi nhận xe VÀO!" : "CẢNH BÁO: Khuôn mặt không khớp!";
            UpdatePlateColors("Monthly");
        }

        // ==============================
        // MONTHLY EXIT
        // ==============================
        private async Task HandleExit(RFIDCardModel card, VehicleModel vehicle, EntryExitLogModel log)
        {
            var now = DateTime.Now;

            if (ExitCameraFrame == null)
            {
                StatusMessage = "Chưa có hình từ camera LỐI RA!";
                return;
            }
            if (ExitCameraFrame == null)
            {
                StatusMessage = "Chưa có hình từ camera LỐI RA!";
                return;
            }

            var exitDir = Path.GetDirectoryName(log.CameraSnapshotPath) ?? $@"D:\DATN\ParkingSystem\Assets\Snapshots\EntryExit_{now:yyyyMMdd_HHmmss}";
            Directory.CreateDirectory(exitDir);

            // Load ảnh lúc VÀO để hiển thị + đối chiếu
            BitmapSource entrySnapshot = null;
            if (!string.IsNullOrEmpty(log.CameraSnapshotPath) && File.Exists(log.CameraSnapshotPath))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(log.CameraSnapshotPath);
                bitmap.EndInit();
                bitmap.Freeze();
                entrySnapshot = bitmap;
            }
            EntrySnapshot = entrySnapshot;
            ExitEntrySnapshot = entrySnapshot; // NEW: đối chiếu bên lối ra

            // ====== FIX QUAN TRỌNG ======
            // Ảnh biển số lúc RA phải lấy từ ExitCameraFrame (trước bạn dùng nhầm EntryCameraFrame)
            var plateSnapshot = ExitCameraFrame;
            var faceSnapshot = ExitCameraFrame;

            ExitSnapshot = plateSnapshot;
            ExitFaceSnapshot = faceSnapshot;

            var plateImgPath = Path.Combine(exitDir, "ExitPlate.jpg");
            var faceImgPath = Path.Combine(exitDir, "ExitFace.jpg");
            SaveBitmapSourceToFile(plateSnapshot, plateImgPath);
            SaveBitmapSourceToFile(faceSnapshot, faceImgPath);

            string exitPlate = "";
            int[] exitPlateBox = null;
            bool faceOK = true;
            int[] faceBox = null;

            Task<(string, int[])> plateTask = CallPlateAPIWithBBox(plateSnapshot);
            Task<(bool, int[])> faceTask = Task.FromResult((true, (int[])null));
            if (card.CardType == "Monthly" && !string.IsNullOrEmpty(vehicle.IdentityNumber))
            {
                faceTask = CallFaceAPIWithBBox(faceSnapshot, vehicle.IdentityNumber);
            }

            await Task.WhenAll(plateTask, faceTask);

            (exitPlate, exitPlateBox) = plateTask.Result;
            (faceOK, faceBox) = faceTask.Result;

            ExitPlateDisplay = NormalizePlate(exitPlate);
            if (exitPlateBox != null)
            {
                ExitPlateCropImage = CropBitmap(plateSnapshot, exitPlateBox);
                OnPropertyChanged(nameof(PlateCropImage));
            }
            if (faceBox != null)
                SnapshotFaceImage = CropBitmap(faceSnapshot, faceBox);

            if (card.CardType == "Monthly" && !string.IsNullOrEmpty(vehicle.IdentityNumber))
            {
                FaceCompareResult = faceOK ? "Khớp khuôn mặt" : "Không khớp!";
                FaceCompareBrush = faceOK ? Brushes.Green : Brushes.Red;
            }
            else
            {
                FaceCompareResult = "Không yêu cầu";
                FaceCompareBrush = Brushes.Gray;
            }

            int fee = 0;
            string expireMsg = "";
            DateTime today = DateTime.Today;

            if (card.CardType == "Monthly")
            {
                if (card.IsExpired)
                {
                    var feeModel = await _feeRepo.GetLatestByVehicleTypeIdAsync(1);
                    int dailyFee = feeModel?.DailyFee ?? 0;
                    int overnightFee = feeModel?.OvernightFee ?? 0;

                    fee = dailyFee;
                    if (DateTime.TryParse(log.EntryTime, out var entryTime))
                    {
                        int overnightNights = (now.Date - entryTime.Date).Days;
                        if (overnightNights > 0)
                            fee += overnightNights * overnightFee;
                    }
                    expireMsg = "Thẻ tháng đã hết hạn!";
                }
                else
                {
                    if (!string.IsNullOrWhiteSpace(card.ExpiryDate) && DateTime.TryParse(card.ExpiryDate, out var expiryDate))
                    {
                        int daysLeft = (expiryDate - today).Days;
                        if (daysLeft <= 5)
                            expireMsg = $"Cảnh báo: Thẻ tháng sắp hết hạn ({daysLeft} ngày)!";
                    }
                }
            }

            log.ExitTime = now.ToString("yyyy-MM-dd HH:mm:ss");
            log.FeeCharged = fee;
            log.ExitPlate = ExitPlateDisplay;
            await _logRepo.UpdateAsync(log);

            EntryTimeDisplay = log.EntryTime != null ? DateTime.Parse(log.EntryTime).ToString("dd/MM/yyyy HH:mm:ss") : "";
            EntryPlateDisplay = log.EntryPlate ?? "";
            ExitTimeDisplay = now.ToString("dd/MM/yyyy HH:mm:ss");
            FeeDisplay = fee.ToString("N0") + " VNĐ";

            if (!string.IsNullOrEmpty(expireMsg))
                StatusMessage = expireMsg + (faceOK ? "" : " | CẢNH BÁO: Khuôn mặt không khớp!");
            else
                StatusMessage = faceOK ? "Đã ghi nhận xe RA!" : "CẢNH BÁO: Khuôn mặt không khớp!";

            UpdatePlateColors("Monthly");
        }

        // ==============================
        // API HELPERS
        // ==============================
        private string NormalizePlate(string plate)
        {
            return plate?.Replace("-", "").Replace(" ", "").Replace(".", "").ToUpperInvariant() ?? "";
        }

        private async Task<(string, int[])> CallPlateAPIWithBBox(BitmapSource bitmap)
        {
            if (bitmap == null) return ("ERR", null);

            using var client = new System.Net.Http.HttpClient();
            using var form = new System.Net.Http.MultipartFormDataContent();

            var bytes = BitmapSourceToJpegBytes(bitmap);
            form.Add(new System.Net.Http.ByteArrayContent(bytes), "image_license", "Entry.jpg");

            var res = await client.PostAsync("http://localhost:5000/detect_license_plate", form);
            var content = await res.Content.ReadAsStringAsync();

            System.Diagnostics.Debug.WriteLine("CLIENT DEBUG: API trả về: " + content);

            if (!res.IsSuccessStatusCode) return ("ERR", null);

            JsonNode? obj = JsonNode.Parse(content);
            string plate = obj?["license_plate"]?.ToString() ?? "ERR";

            var bboxNode = obj?["bbox"];
            int[] bbox = (bboxNode != null && bboxNode is JsonArray arr && arr.Count == 4)
                ? arr.Select(x => x.GetValue<int>()).ToArray()
                : null;

            return (plate, bbox);
        }

        private async Task<(bool, int[])> CallFaceAPIWithBBox(BitmapSource bitmap, string identityNumber)
        {
            if (bitmap == null) return (false, null);

            using var client = new System.Net.Http.HttpClient();
            using var form = new System.Net.Http.MultipartFormDataContent();

            var bytes = BitmapSourceToJpegBytes(bitmap);
            form.Add(new System.Net.Http.ByteArrayContent(bytes), "image_face", "Entry.jpg");
            form.Add(new System.Net.Http.StringContent(identityNumber), "user_id");

            var res = await client.PostAsync("http://localhost:5000/verify_face", form);
            var content = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode) return (false, null);

            JsonNode? obj = JsonNode.Parse(content);
            bool faceMatch = obj?["face_match"]?.GetValue<bool>() ?? false;

            var bboxNode = obj?["bbox"];
            int[] bbox = (bboxNode != null && bboxNode is JsonArray arr && arr.Count == 4)
                ? arr.Select(x => x.GetValue<int>()).ToArray()
                : null;

            return (faceMatch, bbox);
        }

        public BitmapSource CropBitmap(BitmapSource source, int[] bbox)
        {
            if (source == null || bbox == null || bbox.Length != 4) return null;

            int x = bbox[0], y = bbox[1], w = bbox[2], h = bbox[3];

            if (w <= 0 || h <= 0) return null;
            if (x < 0) { w += x; x = 0; }
            if (y < 0) { h += y; y = 0; }
            if (x + w > source.PixelWidth) w = source.PixelWidth - x;
            if (y + h > source.PixelHeight) h = source.PixelHeight - y;
            if (w <= 0 || h <= 0) return null;

            try
            {
                var rect = new Int32Rect(x, y, w, h);
                var cb = new CroppedBitmap(source, rect);
                cb.Freeze();
                return cb;
            }
            catch
            {
                return null;
            }
        }

        private void SaveBitmapSourceToFile(BitmapSource bitmap, string filePath)
        {
            if (bitmap == null) return;
            using FileStream stream = new FileStream(filePath, FileMode.Create);
            BitmapEncoder encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            encoder.Save(stream);
        }

        private async Task LoadRecentTransactions()
        {
            RecentTransactions.Clear();
            var logs = await _logRepo.GetAllAsync();

            foreach (var log in logs.OrderByDescending(x => x.EntryTime).Take(30))
            {
                RecentTransactions.Add(new TransactionItem
                {
                    LicensePlate = log.EntryPlate ?? log.ExitPlate ?? "",
                    EntryTime = log.EntryTime,
                    ExitTime = log.ExitTime,
                    FeeCharged = log.FeeCharged,
                    StatusText = (log.ExitTime == null) ? "Đang gửi" : (log.FeeCharged == 0 ? "Chưa thu phí" : "Đã thanh toán")
                });
            }
        }

        private void FilterTransaction()
        {
            _ = LoadRecentTransactions();
        }

        private async Task RefreshStatistics()
        {
            TotalEntryCountToday = await _logRepo.GetEntryCountTodayAsync();
            TotalExitCountToday = await _logRepo.GetExitCountTodayAsync();
            VehiclesInParking = await _logRepo.GetVehiclesInParkingAsync();
            RevenueToday = await _logRepo.GetRevenueTodayAsync();
        }

        private async Task ManualScanCard()
        {
            var cardCode = Microsoft.VisualBasic.Interaction.InputBox("Nhập mã thẻ RFID (10 số):", "Quét thẻ thủ công");
            if (!string.IsNullOrWhiteSpace(cardCode) && cardCode.Length == 10)
                await ScanCardAsync(cardCode);
            else
                StatusMessage = "Mã thẻ phải đúng 10 số!";
        }

        public async Task StopCameraAsync()
        {
            _running = false;
            await Task.Delay(100);
        }

        private async Task HandleLostDailyCard()
        {
            var allLogs = await _logRepo.GetAllAsync();
            var lostLogs = allLogs
                .Where(l => l.CardId != null
                            && string.IsNullOrEmpty(l.ExitTime)
                            && l.VehicleId == null
                            && !string.IsNullOrEmpty(l.EntryPlate))
                .OrderByDescending(l => l.EntryTime)
                .ToList();

            if (lostLogs.Count == 0)
            {
                StatusMessage = "Không có xe vãng lai đang gửi nào!";
                MessageBox.Show(StatusMessage, "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var vm = new LostDailyCardDialogViewModel();
            vm.LoadLogs(lostLogs);

            var dlg = new LostDailyCardDialog(vm);
            if (dlg.ShowDialog() == true)
            {
                var log = vm.SelectedLog;
                if (log == null)
                {
                    MessageBox.Show("Bạn chưa chọn xe!", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var msg = $"Xác nhận ra xe: {log.EntryPlate}\nThời gian vào: {log.EntryTime}\nBạn chắc chắn thu phí ra + phí mất thẻ?";
                if (MessageBox.Show(msg, "Xác nhận mất thẻ", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;

                var now = DateTime.Now;
                var feeModel = await _feeRepo.GetLatestByVehicleTypeIdAsync(1);
                int dailyFee = feeModel?.DailyFee ?? 0;
                int overnightFee = feeModel?.OvernightFee ?? 0;

                int fee = dailyFee;
                if (DateTime.TryParse(log.EntryTime, out var entryTime))
                {
                    int overnightNights = (now.Date - entryTime.Date).Days;
                    if (overnightNights > 0)
                        fee += overnightNights * overnightFee;
                }

                log.ExitTime = now.ToString("yyyy-MM-dd HH:mm:ss");
                log.FeeCharged = fee;
                await _logRepo.UpdateAsync(log);

                int lostFee = feeModel?.LostCardFee ?? 0;
                var paymentRepo = new PaymentLogRepository();
                await paymentRepo.InsertAsync(new PaymentLogModel
                {
                    LogTime = now.ToString("yyyy-MM-dd HH:mm:ss"),
                    Username = CurrentUser.Username,
                    CardId = log.CardId,
                    VehicleId = log.VehicleId,
                    FeeType = "Mất thẻ",
                    Amount = lostFee,
                    Note = $"Xe: {log.EntryPlate}, vào lúc {log.EntryTime}"
                });

                await SystemLogger.LogAsync("Mất thẻ", $"Xe: {log.EntryPlate}, vào lúc {log.EntryTime}, xác nhận bởi: {CurrentUser.Username}");

                StatusMessage = $"Xử lý mất thẻ thành công! Đã thu phí ra: {fee:N0}đ + phí mất thẻ: {lostFee:N0}đ";
                MessageBox.Show(StatusMessage, "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);

                await RefreshStatistics();
                await LoadRecentTransactions();
            }
        }

        private byte[] BitmapSourceToJpegBytes(BitmapSource bitmap)
        {
            using (var stream = new MemoryStream())
            {
                BitmapEncoder encoder = new JpegBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(bitmap));
                encoder.Save(stream);
                return stream.ToArray();
            }
        }

        public void RaiseAllImagesChanged()
        {
            OnPropertyChanged(nameof(EntryCameraFrame));
            OnPropertyChanged(nameof(ExitCameraFrame));
            OnPropertyChanged(nameof(EntrySnapshot));
            OnPropertyChanged(nameof(ExitSnapshot));
            OnPropertyChanged(nameof(ExitEntrySnapshot));
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged(string prop) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));
    }
}
