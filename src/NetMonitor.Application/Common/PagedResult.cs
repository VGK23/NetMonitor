namespace NetMonitor.Application.Common;

// DÙNG CHUNG CHO MỌI DANH SÁCH CÓ PHÂN TRANG
public class PagedResult<T> // <T>: Generic - Kiểu tổng quát
{
    // init - Chỉ được gán lúc được tạo, không sửa được
    public List<T> Items {get; init;} = new();
    public int Page {get; init;}
    public int PageSize {get; init;}
    public int TotalCount {get; init;}
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}