namespace NetMonitor.Application.Monitoring;

public class MonitoringOptions
{
    // Tắt giám sát mà ko cần xóa code 
    // (ví dụ khi chỉ muốn thử API)
    public bool Enabled {get; set;} = true;

    // Chu kỳ giữa 2 vòng kiểm tra
    // (tối thiểu 5s, được áp trong worker)
    public int IntervalSeconds {get; set;} = 60;

    // Thời gian tối đa chờ một lần ping hoặc một lần kết nối TCP
    public int TimeoutMs {get; set;} = 2000;

    // Số lần thử tối đa cho mỗi thiết bị trong 1 vòng,
    // lần nào thành công thì dừng 
    public int Attempts {get; set;} = 2;

    // Số thiết bị được kiểm tra cùng lúc
    public int MaxParallelChecks {get; set;} = 10;

    // Giữ CheckLog bao nhiêu ngày, 
    // cũ hơn thì bị xóa (0 = ko bao giờ xóa)
    public int RetentionDays {get; set;} = 30;

    // Cứ bao nhiêu giờ thì dọn một lần (tối thiểu 1)
    public int CleanupIntervalHours {get; set;} = 6;

    // Số vòng kiểm tra thất bại liên tiếp 
    // trước khi chuyển thiết bị sang Offline 
    // (tối thiểu 1)
    public int FailureThreshold {get; set;} = 3;
}